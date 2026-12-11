using Microsoft.Extensions.FileProviders;
using OrchardCore.Scripting.Files;

namespace OrchardCore.Tests.Scripting;

public class FilesScriptEngineTests
{
    [Fact]
    public void Evaluate_Base64WithNonEmptyFile_ReturnsEncodedFileContents()
    {
        var directory = Directory.CreateTempSubdirectory();

        try
        {
            byte[] contents = [0, 1, 2, 127, 128, 255];
            var filePath = Path.Combine(directory.FullName, "file.bin");
            File.WriteAllBytes(filePath, contents);

            using var fileProvider = new PhysicalFileProvider(directory.FullName);
            var engine = new FilesScriptEngine();
            var scope = engine.CreateScope([], null, fileProvider, string.Empty);

            var result = engine.Evaluate(scope, "base64('file.bin')");

            Assert.Equal("AAECf4D/", result);
            Assert.Equal(contents, File.ReadAllBytes(filePath));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
