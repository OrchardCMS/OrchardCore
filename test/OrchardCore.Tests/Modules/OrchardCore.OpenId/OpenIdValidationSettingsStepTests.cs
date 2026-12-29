using System.Text.Json.Nodes;
using OrchardCore.Deployment;
using OrchardCore.OpenId.Deployment;
using OrchardCore.OpenId.Recipes;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Recipes.Models;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public class OpenIdValidationSettingsStepTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_FlatOrNestedSettings_UpdatesSettings(bool nested)
    {
        // Arrange
        var values = new JsonObject
        {
            ["Audience"] = "my_recipient",
            ["Authority"] = "https://idp.domain.com",
            ["DisableTokenTypeValidation"] = true,
        };

        var step = nested ? new JsonObject { [nameof(OpenIdValidationSettings)] = values } : values;
        step["name"] = nameof(OpenIdValidationSettings);

        // Act
        var settings = await ExecuteStepAsync(step);

        // Assert
        Assert.Equal("my_recipient", settings.Audience);
        Assert.Equal(new Uri("https://idp.domain.com"), settings.Authority);
        Assert.True(settings.DisableTokenTypeValidation);
    }

    [Fact]
    public async Task ExecuteAsync_ExportedDeploymentStep_RestoresSettings()
    {
        // Arrange
        var settings = new OpenIdValidationSettings
        {
            Audience = "my_recipient",
            Authority = new Uri("https://idp.domain.com"),
            DisableTokenTypeValidation = true,
            MetadataAddress = new Uri("https://idp.domain.com/metadata"),
            Tenant = "Default",
        };

        var validationService = new Mock<IOpenIdValidationService>();
        validationService
            .Setup(m => m.GetSettingsAsync())
            .ReturnsAsync(settings);

        var fileBuilder = new MemoryFileBuilder();
        var result = new DeploymentPlanResult(fileBuilder, new RecipeDescriptor());

        await new OpenIdValidationDeploymentSource(validationService.Object)
            .ProcessDeploymentStepAsync(new OpenIdValidationDeploymentStep(), result);
        await result.FinalizeAsync();

        var recipe = JsonNode.Parse(fileBuilder.GetFileContents("Recipe.json", Encoding.UTF8));

        // Act
        var updatedSettings = await ExecuteStepAsync((JsonObject)recipe["steps"][0]);

        // Assert
        Assert.Equal(JObject.FromObject(settings).ToJsonString(), JObject.FromObject(updatedSettings).ToJsonString());
    }

    private static async Task<OpenIdValidationSettings> ExecuteStepAsync(JsonObject step)
    {
        var settings = new OpenIdValidationSettings();

        var validationService = new Mock<IOpenIdValidationService>();
        validationService
            .Setup(m => m.LoadSettingsAsync())
            .ReturnsAsync(settings);

        await new OpenIdValidationSettingsStep(validationService.Object).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = step["name"].GetValue<string>(),
            Step = step,
        });

        validationService.Verify(m => m.UpdateSettingsAsync(settings), Times.Once);

        return settings;
    }
}
