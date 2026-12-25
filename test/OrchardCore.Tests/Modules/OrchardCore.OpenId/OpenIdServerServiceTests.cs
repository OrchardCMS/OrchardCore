using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId.Services;
using OrchardCore.Settings;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public sealed class OpenIdServerServiceTests : IDisposable
{
    private const string EncryptionFolder = "IdentityModel-Encryption-Certificates";
    private const string SigningFolder = "IdentityModel-Signing-Certificates";

    private readonly string _applicationDataPath = Directory.CreateTempSubdirectory("openid-server-service-").FullName;
    private readonly EphemeralDataProtectionProvider _dataProtectionProvider = new();
    private readonly MemoryCache _memoryCache = new(new MemoryCacheOptions());
    private readonly OpenIdServerService _service;

    public OpenIdServerServiceTests()
    {
        var siteService = new Mock<ISiteService>();
        siteService.Setup(service => service.GetSiteSettingsAsync()).ReturnsAsync(new SiteSettings());

        _service = new OpenIdServerService(
            _dataProtectionProvider,
            NullLogger<OpenIdServerService>.Instance,
            _memoryCache,
            Mock.Of<IOptionsMonitor<ShellOptions>>(options => options.CurrentValue == new ShellOptions
            {
                ShellsApplicationDataPath = _applicationDataPath,
                ShellsContainerName = "Sites",
            }),
            new ShellSettings { Name = "Default" },
            siteService.Object,
            Mock.Of<IStringLocalizer<OpenIdServerService>>());
    }

    [Theory]
    [InlineData(-8, false)]
    [InlineData(-6, true)]
    [InlineData(90, true)]
    public async Task PruneManagedCertificatesAsync_ManagedCertificate_DeletedOnlySevenDaysAfterExpiration(int expiresInDays, bool isKept)
    {
        // Arrange
        var encryptionCertificate = await WriteManagedCertificateAsync(EncryptionFolder, expiresInDays);
        var signingCertificate = await WriteManagedCertificateAsync(SigningFolder, expiresInDays);

        // Act
        await _service.PruneManagedCertificatesAsync();

        // Assert
        Assert.Equal(isKept, File.Exists(encryptionCertificate.Path));
        Assert.Equal(isKept, File.Exists(Path.ChangeExtension(encryptionCertificate.Path, ".pwd")));
        Assert.Equal(isKept, File.Exists(signingCertificate.Path));
        Assert.Equal(isKept, File.Exists(Path.ChangeExtension(signingCertificate.Path, ".pwd")));
    }

    [Fact]
    public async Task GetEncryptionKeysAsync_ExpiredManagedCertificate_IsExcluded()
    {
        // Arrange
        await WriteManagedCertificateAsync(EncryptionFolder, expiresInDays: -1);
        var validCertificate = await WriteManagedCertificateAsync(EncryptionFolder, expiresInDays: 90);

        // Act
        var keys = await _service.GetEncryptionKeysAsync();

        // Assert
        var key = Assert.IsType<X509SecurityKey>(Assert.Single(keys));
        Assert.Equal(validCertificate.Thumbprint, key.Certificate.Thumbprint);
    }

    [Fact]
    public async Task GetSigningKeysAsync_ExpiredManagedCertificate_IsExcluded()
    {
        // Arrange
        await WriteManagedCertificateAsync(SigningFolder, expiresInDays: -1);
        var validCertificate = await WriteManagedCertificateAsync(SigningFolder, expiresInDays: 90);

        // Act
        var keys = await _service.GetSigningKeysAsync();

        // Assert
        var key = Assert.IsType<X509SecurityKey>(Assert.Single(keys));
        Assert.Equal(validCertificate.Thumbprint, key.Certificate.Thumbprint);
    }

    public void Dispose()
    {
        _memoryCache.Dispose();
        Directory.Delete(_applicationDataPath, recursive: true);
    }

    private async Task<(string Path, string Thumbprint)> WriteManagedCertificateAsync(string folder, int expiresInDays)
    {
        const string password = "certificate-password";

        using var algorithm = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", algorithm, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-100), DateTimeOffset.UtcNow.AddDays(expiresInDays));

        var directory = Directory.CreateDirectory(Path.Combine(_applicationDataPath, "Sites", "Default", folder));
        var path = Path.Combine(directory.FullName, $"{Guid.NewGuid()}.pfx");

        // The service reads the password from a .pwd file protected with its own data protector.
        var dataProtector = _dataProtectionProvider.CreateProtector(nameof(OpenIdServerService));

        await File.WriteAllBytesAsync(path, certificate.Export(X509ContentType.Pfx, password));
        await File.WriteAllTextAsync(Path.ChangeExtension(path, ".pwd"), dataProtector.Protect(password));

        return (path, certificate.Thumbprint);
    }
}
