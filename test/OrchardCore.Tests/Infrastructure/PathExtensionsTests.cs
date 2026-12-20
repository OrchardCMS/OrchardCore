namespace OrchardCore.Infrastructure.Tests;

public class PathExtensionsTests
{
    [Fact]
    public void ResolvePath_EmptyPath_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, PathExtensions.ResolvePath(string.Empty));
    }

    [Fact]
    public void IsOutsideOfBasePath_EmptyPaths_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => PathExtensions.IsOutsideOfBasePath(string.Empty, string.Empty));
    }

    [Fact]
    public void IsOutsideOfBasePath_EmptyPath_ReturnsFalse()
    {
        Assert.False(PathExtensions.IsOutsideOfBasePath(Path.GetTempPath(), string.Empty));
    }

    [Theory]
    [InlineData("safe-location")]
    [InlineData("safe/location/")]
    [InlineData("safe/location/with/../navigation/for/some/reason/..")]
    public void IsOutsideOfBasePath_ValidateSafePath(string path)
    {
        // This test should work on all operating systems, that use Windows or Linux style paths.
        
        // Arrange
        var basePath = PathExtensions.GetTempFileName();
        
        // Act
        var absolutePath = PathExtensions.ResolvePath(PathExtensions.Combine(basePath, path));
        var windowsAbsolutePath = OperatingSystem.IsWindows()
            ? PathExtensions.ResolvePath(PathExtensions.Combine(basePath, path.Replace('/', '\\')))
            : path;
        var isOutside = PathExtensions.IsOutsideOfBasePath(basePath, absolutePath);
        var windowsIsOutside = PathExtensions.IsOutsideOfBasePath(basePath, windowsAbsolutePath);

        // Assert
        Assert.False(isOutside, absolutePath);
        Assert.False(windowsIsOutside, absolutePath);
    }
    
    [Theory]
    [InlineData("/root/.config/my-secret")]
    [InlineData("../naive/path/traversal")]
    [InlineData("more/elaborate/../../../path/traversal")]
    public void IsOutsideOfBasePath_Linux_ShouldDetectPathTraversal(string path)
    {
        // This test is only for Linux.
        if (!OperatingSystem.IsLinux())
        {
            return;
        }
        
        // Arrange
        var basePath = PathExtensions.GetTempFileName();
        
        // Act
        var absolutePath = PathExtensions.ResolvePath(PathExtensions.Combine(basePath, path));
        var isOutside = PathExtensions.IsOutsideOfBasePath(basePath, absolutePath);

        // Assert
        Assert.True(isOutside, absolutePath);
    }
    
    [Theory]
    [InlineData("C:\\windows\\system32\\drivers\\etc\\hosts")]
    [InlineData("..\\naive\\path\\traversal")]
    [InlineData("more\\elaborate\\..\\..\\..\\path\\traversal")]
    public void IsOutsideOfBasePath_Windows_ShouldDetectPathTraversal(string path)
    {
        // This test is only for Windows paths.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        
        // Arrange
        var basePath = PathExtensions.GetTempFileName();
        
        // Act
        var absolutePath = PathExtensions.ResolvePath(PathExtensions.Combine(basePath, path));
        var isOutside = PathExtensions.IsOutsideOfBasePath(basePath, absolutePath);

        // Assert
        Assert.True(
            isOutside,
            $"basePath: {basePath}\n" +
            $"combined: {PathExtensions.Combine(basePath, path)}\n" +
            $"absolutePath: {absolutePath}");
    }

    [Theory]
    [InlineData("..hidden.jpg")]
    [InlineData("...txt")]
    [InlineData("..folder/file.txt")]
    [InlineData("folder/..hidden.jpg")]
    public void IsOutsideOfBasePath_NameStartingWithTwoDots_ReturnsFalse(string path)
    {
        var basePath = PathExtensions.GetTempFileName();

        Assert.False(PathExtensions.IsOutsideOfBasePath(basePath, path));
        Assert.False(PathExtensions.IsOutsideOfBasePath(basePath, PathExtensions.ResolvePath(PathExtensions.Combine(basePath, path))));
    }

    [Theory]
    [InlineData("..")]
    [InlineData("../")]
    [InlineData("../file.txt")]
    [InlineData("folder/../../file.txt")]
    public void IsOutsideOfBasePath_ParentSegment_ReturnsTrue(string path)
    {
        var basePath = PathExtensions.GetTempFileName();

        Assert.True(PathExtensions.IsOutsideOfBasePath(basePath, path));
    }

    [Theory]
    [InlineData("foo/D:/inetpub/wwwroot/web.config")]
    [InlineData("foo\\D:\\x")]
    [InlineData("D:/x")]
    [InlineData("C:x")]
    [InlineData("foo/file.txt:stream")]
    public void IsOutsideOfBasePath_WindowsSegmentWithColon_ReturnsTrue(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var basePath = Path.Combine("C:\\", "temp", Path.GetRandomFileName());

        Assert.True(PathExtensions.IsOutsideOfBasePath(basePath, path));
        Assert.True(PathExtensions.IsOutsideOfBasePath(basePath, PathExtensions.ResolvePath(PathExtensions.Combine(basePath, path))));
    }

    [Fact]
    public void IsOutsideOfBasePath_WindowsPathOnAnotherDrive_ReturnsTrue()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Assert.True(PathExtensions.IsOutsideOfBasePath("C:\\temp\\export", "D:\\temp\\export\\file.txt"));
    }

    [Fact]
    public void ResolvePath_WindowsSegmentWithColon_DoesNotChangeDrive()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Assert.Equal("C:\\temp\\foo\\D:\\x", PathExtensions.ResolvePath("C:\\temp\\foo/D:/x"));
        Assert.Equal("C:\\temp\\x", PathExtensions.ResolvePath("C:/temp/./x"));
    }

    [Fact]
    public void IsOutsideOfBasePath_LinuxSegmentWithColon_ReturnsFalse()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        Assert.False(PathExtensions.IsOutsideOfBasePath("/tmp/export", "foo/D:/x"));
    }
}
