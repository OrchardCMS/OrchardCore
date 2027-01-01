using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Settings.Deployment;
using OrchardCore.Users.Drivers;
using OrchardCore.Users.Models;

namespace OrchardCore.Users;

[Feature(UserConstants.Features.Phone)]
public sealed class PhoneStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<User, UserPhoneNumberDisplayDriver>();
        services.AddSiteDisplayDriver<PhoneLoginSettingsDisplayDriver>();
    }
}

[Feature(UserConstants.Features.Phone)]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class PhoneDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<PhoneLoginSettings, PhoneDeploymentStartup>(S => S["Phone login settings"], S => S["Exports the phone login settings."]);
    }
}
