using System.Runtime.CompilerServices;
using OrchardCore.Templates;
using OrchardCore.Templates.Models;
using OrchardCore.Templates.Services;
using OrchardCore.Templates.ViewModels;

// These types moved to OrchardCore.Templates.Core so that modules can manage the templates without the admin pages.
// Their namespaces are unchanged, so source consumers are unaffected; these forwarders preserve binary compatibility
// for code compiled against OrchardCore.Templates.
[assembly: TypeForwardedTo(typeof(AdminTemplatesPermissions))]
[assembly: TypeForwardedTo(typeof(Permissions))]
[assembly: TypeForwardedTo(typeof(AdminTemplateOverridesDocument))]
[assembly: TypeForwardedTo(typeof(AdminTemplatesDocument))]
[assembly: TypeForwardedTo(typeof(InspectedSourceTemplate))]
[assembly: TypeForwardedTo(typeof(SourceTemplate))]
[assembly: TypeForwardedTo(typeof(SourceTemplateEntry))]
[assembly: TypeForwardedTo(typeof(Template))]
[assembly: TypeForwardedTo(typeof(TemplateOverride))]
[assembly: TypeForwardedTo(typeof(TemplateOverridesDocument))]
[assembly: TypeForwardedTo(typeof(TemplateSourceScope))]
[assembly: TypeForwardedTo(typeof(TemplatesDocument))]
[assembly: TypeForwardedTo(typeof(ActiveThemes))]
[assembly: TypeForwardedTo(typeof(AdminPreviewTemplatesProvider))]
[assembly: TypeForwardedTo(typeof(AdminTemplatesManager))]
[assembly: TypeForwardedTo(typeof(AdminTemplatesShapeBindingResolver))]
[assembly: TypeForwardedTo(typeof(FeatureTemplateSource))]
[assembly: TypeForwardedTo(typeof(ITemplateSource))]
[assembly: TypeForwardedTo(typeof(PreviewTemplatesProvider))]
[assembly: TypeForwardedTo(typeof(ShapeTemplateFiles))]
[assembly: TypeForwardedTo(typeof(SourceTemplateNames))]
[assembly: TypeForwardedTo(typeof(SourceTemplatesService))]
[assembly: TypeForwardedTo(typeof(TemplateOverridesManager))]
[assembly: TypeForwardedTo(typeof(TemplatesManager))]
[assembly: TypeForwardedTo(typeof(TemplatesShapeBindingResolver))]
[assembly: TypeForwardedTo(typeof(ThemeTemplateSource))]
[assembly: TypeForwardedTo(typeof(TemplateViewModel))]
