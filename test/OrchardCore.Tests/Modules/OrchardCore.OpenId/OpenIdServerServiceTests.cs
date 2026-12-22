using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId.Services;
using OrchardCore.Settings;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public sealed class OpenIdServerServiceTests : IDisposable
{
    private const string Password = "certificate-password";
    private const string TenantName = "Default";

    private readonly string _applicationDataPath;
    private readonly EphemeralDataProtectionProvider _dataProtectionProvider;
    private readonly IDataProtector _dataProtector;
    private readonly MemoryCache _memoryCache;
    private readonly OpenIdServerService _service;

    public OpenIdServerServiceTests()
    {
        _applicationDataPath = Path.Combine(Path.GetTempPath(), "openid-server-service-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_applicationDataPath);

        _dataProtectionProvider = new EphemeralDataProtectionProvider();
        _dataProtector = _dataProtectionProvider.CreateProtector(nameof(OpenIdServerService));
        _memoryCache = new MemoryCache(new MemoryCacheOptions());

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
            new ShellSettings { Name = TenantName },
            siteService.Object,
            Mock.Of<IStringLocalizer<OpenIdServerService>>());
    }

    [Fact]
    public async Task PruneManagedCertificatesAsync_CertificateExpiredMoreThanSevenDaysAgo_DeletesCertificateAndPasswordFiles()
    {
        // Arrange
        var encryptionCertificate = await WriteManagedCertificateAsync(
            GetEncryptionCertificateDirectory(),
            DateTime.Now.AddMonths(-4),
            DateTime.Now.AddDays(-8));
        var signingCertificate = await WriteManagedCertificateAsync(
            GetSigningCertificateDirectory(),
            DateTime.Now.AddMonths(-4),
            DateTime.Now.AddDays(-8));

        // Act
        await _service.PruneManagedCertificatesAsync();

        // Assert
        Assert.False(File.Exists(encryptionCertificate.CertificatePath));
        Assert.False(File.Exists(encryptionCertificate.PasswordPath));
        Assert.False(File.Exists(signingCertificate.CertificatePath));
        Assert.False(File.Exists(signingCertificate.PasswordPath));
    }

    [Fact]
    public async Task PruneManagedCertificatesAsync_CertificateExpiredLessThanSevenDaysAgo_KeepsCertificateAndPasswordFiles()
    {
        // Arrange
        var encryptionCertificate = await WriteManagedCertificateAsync(
            GetEncryptionCertificateDirectory(),
            DateTime.Now.AddMonths(-3),
            DateTime.Now.AddDays(-2));
        var signingCertificate = await WriteManagedCertificateAsync(
            GetSigningCertificateDirectory(),
            DateTime.Now.AddMonths(-3),
            DateTime.Now.AddDays(-2));

        // Act
        await _service.PruneManagedCertificatesAsync();

        // Assert
        Assert.True(File.Exists(encryptionCertificate.CertificatePath));
        Assert.True(File.Exists(encryptionCertificate.PasswordPath));
        Assert.True(File.Exists(signingCertificate.CertificatePath));
        Assert.True(File.Exists(signingCertificate.PasswordPath));
    }

    [Fact]
    public async Task PruneManagedCertificatesAsync_CurrentlyValidCertificate_KeepsCertificateAndPasswordFiles()
    {
        // Arrange
        var encryptionCertificate = await WriteManagedCertificateAsync(
            GetEncryptionCertificateDirectory(),
            DateTime.Now.AddDays(-1),
            DateTime.Now.AddMonths(3));
        var signingCertificate = await WriteManagedCertificateAsync(
            GetSigningCertificateDirectory(),
            DateTime.Now.AddDays(-1),
            DateTime.Now.AddMonths(3));

        // Act
        await _service.PruneManagedCertificatesAsync();

        // Assert
        Assert.True(File.Exists(encryptionCertificate.CertificatePath));
        Assert.True(File.Exists(encryptionCertificate.PasswordPath));
        Assert.True(File.Exists(signingCertificate.CertificatePath));
        Assert.True(File.Exists(signingCertificate.PasswordPath));
    }

    [Fact]
    public async Task GetSigningKeysAsync_ExpiredManagedCertificate_IsExcluded()
    {
        // Arrange
        var validCertificate = await WriteManagedCertificateAsync(
            GetSigningCertificateDirectory(),
            DateTime.Now.AddDays(-1),
            DateTime.Now.AddMonths(3));
        var expiredCertificate = await WriteManagedCertificateAsync(
            GetSigningCertificateDirectory(),
            DateTime.Now.AddMonths(-4),
            DateTime.Now.AddDays(-8));

        // Act
        var keys = await _service.GetSigningKeysAsync();

        // Assert
        var thumbprints = keys.OfType<X509SecurityKey>().Select(key => key.Certificate.Thumbprint).ToArray();

        Assert.Contains(validCertificate.Thumbprint, thumbprints);
        Assert.DoesNotContain(expiredCertificate.Thumbprint, thumbprints);
        Assert.Single(thumbprints);
    }

    [Fact]
    public async Task GetEncryptionKeysAsync_ExpiredManagedCertificate_IsExcluded()
    {
        // Arrange
        var validCertificate = await WriteManagedCertificateAsync(
            GetEncryptionCertificateDirectory(),
            DateTime.Now.AddDays(-1),
            DateTime.Now.AddMonths(3));
        var expiredCertificate = await WriteManagedCertificateAsync(
            GetEncryptionCertificateDirectory(),
            DateTime.Now.AddMonths(-4),
            DateTime.Now.AddDays(-8));

        // Act
        var keys = await _service.GetEncryptionKeysAsync();

        // Assert
        var thumbprints = keys.OfType<X509SecurityKey>().Select(key => key.Certificate.Thumbprint).ToArray();

        Assert.Contains(validCertificate.Thumbprint, thumbprints);
        Assert.DoesNotContain(expiredCertificate.Thumbprint, thumbprints);
        Assert.Single(thumbprints);
    }

    public void Dispose()
    {
        _memoryCache.Dispose();

        if (Directory.Exists(_applicationDataPath))
        {
            Directory.Delete(_applicationDataPath, recursive: true);
        }
    }

    private string GetEncryptionCertificateDirectory()
        => Path.Combine(_applicationDataPath, "Sites", TenantName, "IdentityModel-Encryption-Certificates");

    private string GetSigningCertificateDirectory()
        => Path.Combine(_applicationDataPath, "Sites", TenantName, "IdentityModel-Signing-Certificates");

    private async Task<ManagedCertificateFiles> WriteManagedCertificateAsync(string directory, DateTime notBefore, DateTime notAfter)
    {
        Directory.CreateDirectory(directory);

        using var algorithm = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", algorithm, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(notBefore, notAfter);

        var path = Path.Combine(directory, Guid.NewGuid().ToString());
        var certificatePath = Path.ChangeExtension(path, ".pfx");
        var passwordPath = Path.ChangeExtension(path, ".pwd");

        await File.WriteAllBytesAsync(certificatePath, certificate.Export(X509ContentType.Pfx, Password));
        await File.WriteAllTextAsync(passwordPath, _dataProtector.Protect(Password));

        return new ManagedCertificateFiles(certificatePath, passwordPath, certificate.Thumbprint);
    }

    private sealed record ManagedCertificateFiles(string CertificatePath, string PasswordPath, string Thumbprint);
}
