using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Seo.ViewModels;
using OrchardCore.Settings;
using OrchardCore.Seo.Services;

namespace OrchardCore.Seo.Drivers;

public sealed class RobotsSettingsDisplayDriver : SiteDisplayDriver<RobotsSettings>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;
    private readonly IRobotsFileService _robotsFileService;

    protected override string SettingsGroupId
        => SeoConstants.RobotsSettingsGroupId;

    public RobotsSettingsDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IRobotsFileService robotsFileService)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _robotsFileService = robotsFileService;
    }

    public override async Task<IDisplayResult> EditAsync(ISite site, RobotsSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, SeoConstants.ManageSeoSettings))
        {
            return null;
        }

        return Combine(
            Initialize<RobotsSettings>("RobotsSettings_Edit", model =>
            {
                model.AllowAllAgents = settings.AllowAllAgents;
                model.DisallowAdmin = settings.DisallowAdmin;
                model.AdditionalRules = settings.AdditionalRules;
            }).Location(l => l.Zone("Content", "5").Card(SeoLocalizationSources.Rules, "10"))
            .OnGroup(SettingsGroupId),
            Initialize<RobotsFilePreviewViewModel>("RobotsFilePreview_Edit", async model =>
            {
                var robotsFile = await _robotsFileService.GetAsync();

                model.IsStaticFile = robotsFile.IsStaticFile;
                model.Content = await robotsFile.ReadContentAsync(_httpContextAccessor.HttpContext?.RequestAborted ?? default);
            }).Location(l => l.Zone("Content", "10").Card(SeoLocalizationSources.Preview, "100"))
            .OnGroup(SettingsGroupId));
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, RobotsSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!context.GroupId.Equals(SeoConstants.RobotsSettingsGroupId, StringComparison.OrdinalIgnoreCase)
            || !await _authorizationService.AuthorizeAsync(user, SeoConstants.ManageSeoSettings))
        {
            return null;
        }

        var model = new RobotsSettings { AllowAllAgents = settings.AllowAllAgents, DisallowAdmin = settings.DisallowAdmin, AdditionalRules = settings.AdditionalRules };
        await context.Updater.TryUpdateModelAsync(model, Prefix);
        RobotsSettingsEditor.Apply(settings, model.AllowAllAgents, model.DisallowAdmin, model.AdditionalRules);

        return await EditAsync(site, settings, context);
    }
}
