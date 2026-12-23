using System.Text.Json;
using System.Text.Json.Serialization;
using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Tests.Modules.OrchardCore.Deployment;

public class DeploymentStepSerializationTests
{
    [Fact]
    public void DeploymentStep_WithStaticMembers_RoundTrips()
    {
        var step = new StubDeploymentStep { Id = "1", Value = "Data" };

        var json = JsonSerializer.Serialize(step, JOptions.Base);

        var deserialized = JsonSerializer.Deserialize<StubDeploymentStep>(json, JOptions.Base);

        Assert.Equal("1", deserialized.Id);
        Assert.Equal("Data", deserialized.Value);
    }

    [Fact]
    public void DeploymentStep_StaticName_IsDeclaredByTheStepType()
    {
        Assert.Equal("Stub", GetName<StubDeploymentStep>());
    }

    [Theory]
    [InlineData("Stub")]
    [InlineData("Renamed")]
    public void DeploymentStep_StoredStep_IgnoresItsStoredName(string storedName)
    {
        // Arrange
        var json = $$"""{"Id":"1","Name":"{{storedName}}","Value":"Data"}""";

        // Act
        var deserialized = JsonSerializer.Deserialize<StubDeploymentStep>(json, JOptions.Default);

        // Assert
        Assert.Equal("Stub", GetName<StubDeploymentStep>());
        Assert.Equal("1", deserialized.Id);
        Assert.Equal("Data", deserialized.Value);
    }

    [Fact]
    public void UnknownDeploymentStep_StoredStep_KeepsItsStoredName()
    {
        // Arrange
        var json = """{"Id":"1","Name":"MissingStep"}""";

        // Act
        var deserialized = JsonSerializer.Deserialize<UnknownDeploymentStep>(json, JOptions.Default);

        // Assert
        Assert.Equal("MissingStep", deserialized.Name);
    }

    [Fact]
    public void DeploymentStep_DoesNotPersistItsStaticMembers()
    {
        // They are static members of the step's type, never from the stored plan, so writing them
        // would only be dead data.
        var step = new StubDeploymentStep();

        var json = JsonSerializer.Serialize(step, JOptions.Base);

        Assert.DoesNotContain("Name", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Category", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Title", json, StringComparison.Ordinal);
    }

    private static string GetName<TStep>() where TStep : DeploymentStep, IDeploymentStepDescriptor
    {
        return TStep.Name;
    }

    private sealed class StubDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
    {
        public static LocalizationSource Category => CommonLocalizationSources.Content;

        public static LocalizationSource Title => LocalizationSource.Create<StubDeploymentStep>("All content");

        public static string Name => "Stub";

        public string Value { get; set; }
    }
}
