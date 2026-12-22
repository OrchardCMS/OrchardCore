using Microsoft.Extensions.Localization;
using OrchardCore.Contents;
using OrchardCore.ContentTypes.Controllers;
using OrchardCore.Localization;
using OrchardCore.Mvc.Core.Utilities;
using OrchardCore.Navigation;

namespace OrchardCore.ContentTypes;

public sealed class AdminMenu : AdminNavigationProvider
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private static readonly string s_adminControllerName = typeof(AdminController).ControllerName();

    internal readonly IStringLocalizer S;

    public AdminMenu(IStringLocalizer<AdminMenu> stringLocalizer, IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        S = stringLocalizer;
    }

    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder
            .Add(S["Design"], content => content
                .Add(S["Content definition"], S["Content definition"].PrefixPosition(), contentDefinition => contentDefinition
                    .Add(_localizerFactory.Localize(CommonLocalizationSources.ContentTypes), _localizerFactory.Localize(CommonLocalizationSources.ContentTypes).PrefixPosition("1"), contentTypes => contentTypes
                        .Action(nameof(AdminController.List), s_adminControllerName, "OrchardCore.ContentTypes")
                        .Permission(ContentTypesPermissions.ViewContentTypes)
                        .LocalNav()
                    )
                    .Add(S["Content parts"], S["Content parts"].PrefixPosition("2"), contentParts => contentParts
                        .Action(nameof(AdminController.ListParts), s_adminControllerName, "OrchardCore.ContentTypes")
                        .Permission(ContentTypesPermissions.ViewContentTypes)
                        .LocalNav()
                    )
                )
            );

        return ValueTask.CompletedTask;
    }
}
