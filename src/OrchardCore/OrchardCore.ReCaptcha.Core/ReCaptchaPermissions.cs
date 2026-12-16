using OrchardCore.Localization;
using OrchardCore.Security.Permissions;

namespace OrchardCore.ReCaptcha;

public static class ReCaptchaPermissions
{
    [Obsolete("Google reCAPTCHA is configured as an integration from Tools > Integrations, with the 'ManageIntegrations' permission. This permission will be removed in a future version.")]
    public static readonly Permission ManageReCaptchaSettings = new("ManageReCaptchaSettings", LocalizationSource.Create("Manage ReCaptcha Settings", typeof(ReCaptchaPermissions)));
}
