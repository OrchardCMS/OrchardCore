namespace OrchardCore;

public static class OrchardCoreConstants
{
    public const char DataLocalizationSeparator = ':';

    public static class Shell
    {
        public const string TenantsFileName = "tenants.json";
    }

    public static class AuthenticationSchemes
    {
        public const string Api = "Api";
    }

    public static class TokenNames
    {
        public const string AccessToken = "access_token";
    }

    public static class Configuration
    {
        public const string ApplicationSettingsFileName = "appsettings.json";
    }

    public static class Roles
    {
        public const string Administrator = "Administrator";

        public const string Editor = "Editor";

        public const string Moderator = "Moderator";

        public const string Author = "Author";

        public const string Contributor = "Contributor";

        public const string Authenticated = "Authenticated";

        public const string Anonymous = "Anonymous";
    }

    public static class ConfigureOrder
    {
        public const int Default = 0;

        /// <summary>
        /// The configuration for authentication should be set up early, prior to any non-security modules.
        /// </summary>
        public const int Authentication = -150;

        /// <summary>
        /// The reverse proxy should always be configured before the 'Authentication' and security initialization logic.
        /// </summary>
        public const int ReverseProxy = Authentication * 2;

        /// <summary>
        /// The CORS module should be registered after the reverse proxy module to ensure that the correct host is used.
        /// </summary>
        public const int Cors = ReverseProxy + 10;

        /// <summary>
        /// The Security module should be registered after the reverse proxy module.
        /// </summary>
        public const int Security = ReverseProxy + 10;

        /// <summary>
        /// The Media module should use Default order to ensure other modules can correctly order by dependency.
        /// </summary>
        public const int Media = Default;

        public const int DataProtection = Default;

        /// <summary>
        /// Azure DataProtection will override default data-protection configurations. The order number should always be greater than data protection modules.
        /// </summary>
        public const int AzureDataProtection = DataProtection + 10;

        public const int Autoroute = -100;

        public const int HomeRoute = -150;

        public const int AdminPages = 1000;

        /// <summary>
        /// Services that should always be registered before everything else.
        /// </summary>
        public const int InfrastructureService = int.MinValue + 100;

        /// <summary>
        /// The UrlRewriting module should be registered before any other module that deals with URLs.
        /// </summary>
        public const int UrlRewriting = InfrastructureService + 100;

        /// <summary>
        /// The Workflows content handler should be registered before other content handlers to ensure it processes content events last.
        /// </summary>
        public const int WorkflowsContentHandlers = InfrastructureService + 100;
    }

    public static class DisplayType
    {
        public const string Detail = "Detail";

        public const string Summary = "Summary";

        public const string DetailAdmin = "DetailAdmin";

        public const string SummaryAdmin = "SummaryAdmin";

        /// <summary>
        /// The display type for admin rows rendered in columns, with shapes placed directly in column zones.
        /// </summary>
        public const string SummaryAdminGrid = "SummaryAdminGrid";

        public const string Thumbnail = "Thumbnail";
    }

    public static class Security
    {
        public const string ScriptingEncryptionPurpose = "oc-scripting";
    }
}
