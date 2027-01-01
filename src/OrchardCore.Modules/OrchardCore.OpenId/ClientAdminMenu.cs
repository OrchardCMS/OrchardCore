using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace OrchardCore.OpenId;

public sealed class ClientAdminMenu : AdminNavigationProvider
{
    internal readonly IStringLocalizer S;

    public ClientAdminMenu(IStringLocalizer<ClientAdminMenu> stringLocalizer)
    {
        S = stringLocalizer;
    }

    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder
            .Add(S["Access control"], accessControl => accessControl
                .Add(S["OpenID Connect"], S["OpenID Connect"].PrefixPosition(), openId => openId
                    .AddClass("openid")
                    .Id("openid")
                    .Add(S["Authentication clients"], S["Authentication clients"].PrefixPosition(), clients => clients
                        .Action("Index", "ClientRegistration", "OrchardCore.OpenId")
                        .Permission(OpenIdPermissions.ManageClientSettings)
                        .LocalNav()
                    )
                )
            );

        return ValueTask.CompletedTask;
    }
}
