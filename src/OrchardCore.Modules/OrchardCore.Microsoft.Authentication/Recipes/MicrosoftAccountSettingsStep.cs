using System.Text.Json.Nodes;
using OrchardCore.Microsoft.Authentication.Services;
using OrchardCore.Microsoft.Authentication.Settings;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;

namespace OrchardCore.Microsoft.Authentication.Recipes;

/// <summary>
/// This recipe step sets Microsoft Account settings.
/// </summary>
public sealed class MicrosoftAccountSettingsStep : NamedRecipeStepHandler
{
    private readonly IMicrosoftAccountService _microsoftAccountService;

    public MicrosoftAccountSettingsStep(IMicrosoftAccountService microsoftAccountService)
        : base(nameof(MicrosoftAccountSettings))
    {
        _microsoftAccountService = microsoftAccountService;
    }

    protected override async Task HandleAsync(RecipeExecutionContext context)
    {
        // Deployment plans export the settings in a nested object, while other recipes set them on the step itself.
        var step = context.Step[nameof(MicrosoftAccountSettings)] as JsonObject ?? context.Step;
        var model = step.ToObject<MicrosoftAccountSettingsStepModel>();
        var settings = await _microsoftAccountService.LoadSettingsAsync();

        settings.AppId = model.AppId;
        settings.AppSecret = model.AppSecret;
        settings.CallbackPath = model.CallbackPath;

        // Keep the current values when the recipe doesn't provide them.
        settings.AppSecretSecretName = model.AppSecretSecretName ?? settings.AppSecretSecretName;
        settings.SaveTokens = model.SaveTokens ?? settings.SaveTokens;

        await _microsoftAccountService.UpdateSettingsAsync(settings);
    }
}

public sealed class MicrosoftAccountSettingsStepModel
{
    public string AppId { get; set; }
    public string AppSecret { get; set; }
    public string AppSecretSecretName { get; set; }
    public string CallbackPath { get; set; }
    public bool? SaveTokens { get; set; }
}
