using System.Runtime.CompilerServices;
using OrchardCore.Themes.Services;

// This interface moved to OrchardCore.DisplayManagement so that libraries can get the active site theme without
// referencing the module. Its namespace is unchanged, so source consumers are unaffected; this forwarder preserves
// binary compatibility for code compiled against OrchardCore.Themes.
[assembly: TypeForwardedTo(typeof(ISiteThemeService))]
