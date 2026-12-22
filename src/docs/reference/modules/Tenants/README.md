# Tenants (`OrchardCore.Tenants`)

The `Tenants` module allows you to manage tenants from the admin.

## API reference

- [Tenant management API](../../api/tenants/README.md)

## Static File Provider Feature

This feature registers a file provider for each tenant in order to serve custom files per tenant, even if they have the same names.

Once enabled on a tenant, a folder `wwwroot` is created in the `App_Data\Sites\[Tenant]` folder. Any file that is placed in this folder will be served under the same domain and prefix as the tenant.

The default provider reads the local filesystem. It does not replicate files
across nodes, and tenant distribution does not synchronize this directory.
Provision these files through deployment. For assets uploaded at runtime,
use [Media management](../../api/media/README.md), which supports configurable
storage providers and the existing Media permissions.

Any static file that is placed in the content root folder of the website will be served
first.

## robots.txt for Tenants

Static File Provider allows you to setup `robots.txt` per tenant.
To create `robots.txt` for each tenant, Place `robots.txt` under `App_Data\Sites\[Tenant]\wwwroot` folder

E.g.

`App_Data\Sites\Tenant1\wwwroot\robots.txt`

`App_Data\Sites\Tenant2\wwwroot\robots.txt`

## Feature Profiles

This feature allows the `Default` tenant to create Feature Profiles which can restrict the features available to a tenant with Feature Rules.

### Creating a feature profile

1. Enable the _Tenant Feature Profiles_ feature on the `Default` tenant.
2. Go to the **Multi-Tenancy → Feature profiles** menu.
3. Select _Add Feature Profile_.
4. Add a _Name_ and a set of _Rules_.

#### Rule Configuration

Rules are a JSON array of Rule Expressions.

A rule consists of the Rule Name, and an Expression, which supports simple matching, i.e. characters, or the `*` or `?` modifier.

By default the available rules are `Exclude` and `Include`

Consider the following

``` json
[
  {
    "Rule": "Exclude",
    "Expression": "OrchardCore.AdminTemplates"
  },
  {
    "Rule": "Exclude",
    "Expression": "TheAgencyTheme"
  }
]
```

In this rule we exclude the `OrchardCore.AdminTemplates` and `TheAgencyTheme` features

or we can use wild card matching

``` json
[
  {
    "Rule": "Exclude",
    "Expression": "MyModules.Custom.*"
  },
  {
    "Rule": "Include",
    "Expression": "MyModules.Custom.IncludedModule"
  }
]
```

In this example we exclude all Features starting with `MyModules.Custom.`, and then specifically include `MyModules.Custom.IncludedModule`

Rules are processed in the order they are supplied, so reversing the order of the above will cause the last rule, i.e. the `Exclude` rule to be applied, negating the `Include` rule.

#### Defining Feature Profiles in Recipes

By using the `FeatureProfiles` recipe step, you can define profiles from recipes as well (don't forget to also enable the `OrchardCore.Tenants.FeatureProfiles` feature in the recipe too):

```json
{
  "name": "FeatureProfiles",
  "FeatureProfiles": {
    "my-profile": {
      "FeatureRules": [
        {
          "Rule": "Exclude",
          "Expression": "OrchardCore.Contents.FileContentDefinition"
        },
        {
          "Rule": "Exclude",
          "Expression": "OrchardCore.MiniProfiler"
        },
        {
          "Rule": "Exclude",
          "Expression": "OrchardCore.Placements.FileStorage"
        },
        {
          "Rule": "Exclude",
          "Expression": "OrchardCore.Tenants.FileProvider"
        },
        {
          "Rule": "Exclude",
          "Expression": "OrchardCore.Workflows.Session"
        }
      ]
    }
  }
}
```

Profile definitions can also be managed through `pomi tenants feature-profiles` or
the [feature-profile management API](../../api/tenants/README.md#feature-profile-definitions).
The API uses the same manager and validation as the admin editor and recipe step.

### Selecting a feature profile

1. Create a Feature Profile.
2. Go to the **Multi-Tenancy → Tenants** menu.
3. Edit the tenant.
4. Select a feature profile from the dropdown.

The _Feature Profile_ drop down will only be available if at least one Feature Profile has been configured.

A feature profile can also be set when creating a tenant via the web API.

If you're using [Auto Setup](../AutoSetup/README.md), you can specify the `FeatureProfile` property for tenants as well; see the Auto Setup documentation for more information.

## Tenant Removal

Allows removing a tenant if it is not yet set up or is in the disabled state. By default, this feature is not allowed.

Tenant Removal can be allowed from any configuration source (e.g. `appsettings.json`) under the `OrchardCore` section. See the [configuration documentation](../Configuration/README.md) for details.

```json
{
  "OrchardCore": {
    "Tenants": {
      "TenantRemovalAllowed": false // Whether tenant removal is allowed or not. Default is false.
    }
  }
}
```

## Table Prefix Requirement

When tenants share the same database, `TablePrefix` isolates each tenant's tables. The `Default:TablePrefix` setting only configures the Default tenant's own prefix; it does not force newly created tenants to provide one.

You can control tenant table prefixes and schemas from any configuration source (e.g. `appsettings.json`) under the `OrchardCore` section:

```json
{
  "OrchardCore": {
    "Tenants": {
      "RequireTablePrefix": true,
      "TablePrefixPattern": "{{ ShellSettings.Name }}",
      "SchemaPattern": "dbo"
    }
  }
}
```

When enabled, creating a tenant or editing an uninitialized tenant requires a non-empty `TablePrefix` for database providers that support table prefixes.

If `TablePrefixPattern` is configured, Orchard generates the tenant `TablePrefix` automatically from a Fluid template and no longer prompts for manual entry in the tenant UI for that field. `SchemaPattern` does the same for the tenant `Schema`.

These patterns render with `ShellSettings` in scope, so you can use values such as:

```text
{{ ShellSettings.Name }}
{{ ShellSettings.RequestUrlPrefix }}
```

Both generated and manually entered `TablePrefix` and `Schema` values must be valid SQL identifiers: use only letters, numbers, and underscores, and start with a letter or underscore.

This is intended for shared-database providers that support table prefixes. The built-in SQLite provider is not configured through this pattern to share a single database file across multiple tenants.

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/aQAjTG2ma64" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/2nKvyP6lRWM" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video compares the starter recipes you can choose from when you set up a site.

<!-- video:starter-recipes -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/VtnARneJ6GY" title="Starter Recipes: Choose How Your Site Starts" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video keeps the content definitions in the database or in a file.

<!-- video:content-definition-stores -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ybiJ2vcaFKc" title="Content Definition Stores: Keep Types in the Database or a File" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video changes the look of your site by choosing a theme.

<!-- video:themes-choose -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/gi1KWyaQ7mI" title="Themes: Change the Look of Your Site" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video customizes the screens of the admin with Liquid admin templates.

<!-- video:admin-templates -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/_HoBVym4lBo" title="Admin Templates: Customize Admin Screens With Liquid" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video commits, forks and joins the database session in a workflow.

<!-- video:workflows-session-activities -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/qGmjXRYENVI" title="Workflows and the Database Session: Commit, Fork and Join" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video runs many sites from one application with tenants.

<!-- video:tenants-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Bf5UuejN_4w" title="Tenants: Run Many Sites From One Application" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates a tenant and sets it up.

<!-- video:tenants-create-and-setup -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/jBlV1QTiOdQ" title="Tenants: Create a Tenant and Set It Up" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video edits, disables, reloads and removes tenants.

<!-- video:tenants-manage -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Vyo6Sw8toPM" title="Tenants: Edit, Disable, Reload and Remove" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video limits the features of each tenant with feature profiles.

<!-- video:tenants-feature-profiles -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/SeNaGbYA-Gc" title="Tenant Feature Profiles: Limit the Features of Each Tenant" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates and sets up tenants automatically with workflows.

<!-- video:tenants-workflow-tasks -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/TkNsVJq5Hh8" title="Workflows for Tenants: Create and Set Up Tenants Automatically" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video serves each tenant's own static files.

<!-- video:tenants-static-files -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ZmzkELDXgno" title="Static Files per Tenant: Serve Each Tenant's Own Files" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
