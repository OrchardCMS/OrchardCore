using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;
using OrchardCore.ReCaptcha;
using OrchardCore.Users;

[assembly: Module(
    Name = "ReCaptcha",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/security/",
    Version = ManifestConstants.OrchardCoreVersion)]

// The 'Captcha' integrations and the editor of the reCAPTCHA integration are available as soon as integrations can be
// configured, while the reCAPTCHA provider is only enabled once its integration is saved.
[assembly: Feature(
    Id = ReCaptchaIntegrationConstants.UIFeatureId,
    Name = "Google reCAPTCHA Integration UI",
    Description = "Lets you configure the Google reCAPTCHA integration from Tools > Integrations.",
    Category = "Security",
    EnabledWithDependencies = true,
    Dependencies =
    [
        IntegrationConstants.FeatureId,
    ])]

[assembly: IntegrationProvider(
    Id = ReCaptchaIntegrationConstants.ProviderName,
    Name = "Google reCAPTCHA",
    Description = "Protects the forms of the site against robots with Google reCAPTCHA.",
    IntegrationTypes = [ReCaptchaIntegrationConstants.CaptchaIntegrationType],
    Icon = "fa-brands fa-google",
    Category = "Security",
    Dependencies =
    [
        IntegrationConstants.FeatureId,
        ReCaptchaIntegrationConstants.UIFeatureId,
    ])]

[assembly: Feature(
    Id = "OrchardCore.ReCaptcha.Users",
    Name = "ReCaptcha Users",
    Description = "Provides ReCaptcha functionality to harness login, register, forgot password and forms against robots.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/users/login-and-registration/",
    Category = "Security",
    Dependencies =
    [
        ReCaptchaIntegrationConstants.ProviderName,
        UserConstants.Features.Users,
    ])]
