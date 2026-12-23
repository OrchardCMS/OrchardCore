using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using OrchardCore.ContentTypes.Services;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentTypes.Deployment;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.ContentTypes.RecipeSteps;
using OrchardCore.ContentTypes.Models;
using OrchardCore.ContentTypes.Drivers;
using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Deployment;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.Recipes.Events;
using OrchardCore.RemoteManagement;
using OrchardCore.Security.Permissions;

namespace OrchardCore.ContentTypes;

public sealed class Startup : StartupBase
{
    private readonly IShellConfiguration _shellConfiguration;

    public Startup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<ContentTypesOptions>(options =>
        {
            // The 'OrchardCore_ContentTypes' section is deprecated and will be removed in a future major version, use 'ContentTypes' instead.
            var configSection = _shellConfiguration.GetSectionCompat("ContentTypes", "OrchardCore_ContentTypes");

            var defaultThumbnailPath = configSection.GetValue<string>("DefaultThumbnailPath");
            if (!string.IsNullOrWhiteSpace(defaultThumbnailPath))
            {
                options.DefaultThumbnailPath = defaultThumbnailPath;
            }
            else
            {
                options.DefaultThumbnailPath = "~/OrchardCore.ContentTypes/placeholder.png";
            }

            options.DefaultCategory = configSection.GetValue<string>("DefaultCategory");
        });
        services.AddPermissionProvider<Permissions>();
        services.AddNavigationProvider<AdminMenu>();
        services.AddScoped<IContentDefinitionService, ContentDefinitionService>();
        services.AddScoped<ContentDefinitionApiService>();
        services.AddScoped<IStereotypeService, StereotypeService>();

        // Build the rows of the content types and content parts admin lists.
        services.AddDisplayDriver<ContentTypeEntry, ContentTypeEntryDisplayDriver>();
        services.AddDisplayDriver<ContentPartEntry, ContentPartEntryDisplayDriver>();
        services.AddScoped<IContentDefinitionDisplayHandler, ContentDefinitionDisplayCoordinator>();
        services.AddScoped<IContentDefinitionDisplayManager, DefaultContentDefinitionDisplayManager>();
        services.AddScoped<IContentPartDefinitionDisplayDriver, ContentPartSettingsDisplayDriver>();
        services.AddScoped<IContentTypeDefinitionDisplayDriver, ContentTypeSettingsDisplayDriver>();
        services.AddScoped<IContentTypeDefinitionDisplayDriver, DefaultContentTypeDisplayDriver>();
        services.AddScoped<IContentTypePartDefinitionDisplayDriver, ContentTypePartSettingsDisplayDriver>();

        // The common settings, fields and parts rendered by the content definition editors.
        services.AddScoped<IContentTypeDefinitionDisplayDriver, ContentTypeFieldsDisplayDriver>();
        services.AddScoped<IContentTypeDefinitionDisplayDriver, ContentTypePartsDisplayDriver>();
        services.AddScoped<IContentPartDefinitionDisplayDriver, ContentPartFieldsDisplayDriver>();
        services.AddScoped<IContentPartFieldDefinitionDisplayDriver, DefaultContentPartFieldDisplayDriver>();
        services.AddScoped<IContentTypePartDefinitionDisplayDriver, DefaultContentTypePartDisplayDriver>();

        // Build the editors of the pages creating content types and parts, and adding fields and parts to them.
        services.AddDisplayDriver<CreateTypeViewModel, CreateTypeDisplayDriver>();
        services.AddDisplayDriver<CreatePartViewModel, CreatePartDisplayDriver>();
        services.AddDisplayDriver<AddFieldViewModel, AddFieldDisplayDriver>();
        services.AddDisplayDriver<AddPartsViewModel, AddPartsDisplayDriver>();
        services.AddDisplayDriver<AddReusablePartViewModel, AddReusablePartDisplayDriver>();

        // TODO: Put in its own feature to be able to execute this recipe without having to enable
        // Content Types management UI
        services.AddRecipeExecutionStep<ContentDefinitionStep>();
        services.AddRecipeExecutionStep<ReplaceContentDefinitionStep>();
        services.AddRecipeExecutionStep<DeleteContentDefinitionStep>();

        services.AddTransient<IRecipeEventHandler, LuceneRecipeEventHandler>();
        services.AddSingleton<IRemoteManagementCapabilityProvider, ContentDefinitionRemoteManagementCapabilityProvider>();
    }

    public override void Configure(IApplicationBuilder builder, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.AddContentDefinitionApiEndpoints();
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class DeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<ContentDefinitionDeploymentSource, ContentDefinitionDeploymentStep, ContentDefinitionDeploymentStepDriver>();
        services.AddDeployment<ReplaceContentDefinitionDeploymentSource, ReplaceContentDefinitionDeploymentStep, ReplaceContentDefinitionDeploymentStepDriver>();
        services.AddDeployment<DeleteContentDefinitionDeploymentSource, DeleteContentDefinitionDeploymentStep, DeleteContentDefinitionDeploymentStepDriver>();
        foreach (var type in new[] { nameof(ContentDefinitionDeploymentStep), nameof(ReplaceContentDefinitionDeploymentStep), nameof(DeleteContentDefinitionDeploymentStep) })
        {
            services.AddScoped<IDeploymentStepDefinition>(provider => new ContentDefinitionStepDefinition(type, provider.GetRequiredService<IContentDefinitionManager>()));
        }
    }
}
