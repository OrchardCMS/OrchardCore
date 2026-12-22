# Auto Setup (`OrchardCore.AutoSetup`)

The auto-setup module allows to automatically install the application/tenants on the first request.

To create and initialize a local CMS without writing Auto Setup configuration
yourself, use [`pomi install`](../../../guides/remote-management/README.md#create-and-set-up-a-local-site).
It creates the application from its embedded CMS template and passes setup
credentials to a temporary local server through environment variables.

## JSON Configuration Parameters

Auto-Setup parameters are defined in `appsettings.json`. Example excerpt:

```json
{
  "OrchardCore": {
    "AutoSetup": {
      "AutoSetupPath": "",
      "Tenants": [
        {
          "ShellName": "Default",
          "SiteName": "AutoSetup Example",
          "SiteTimeZone": "Europe/Amsterdam",
          "AdminUsername": "admin",
          "AdminEmail": "info@orchardproject.net",
          "AdminPassword": "OrchardCoreRules1!",
          "DatabaseProvider": "Sqlite",
          "DatabaseConnectionString": "",
          "DatabaseTablePrefix": "",
          "RecipeName": "SaaS"
        },
        {
          "ShellName": "AutoSetupTenant",
          "SiteName": "AutoSetup Tenant",
          "SiteTimeZone": "Europe/Amsterdam",
          "AdminUsername": "tenantadmin",
          "AdminEmail": "tenant@orchardproject.net",
          "AdminPassword": "OrchardCoreRules1!",
          "DatabaseProvider": "Sqlite",
          "DatabaseConnectionString": "",
          "DatabaseTablePrefix": "tenant",
          "RecipeName": "Agency",
          "RequestUrlHost": "",
          "RequestUrlPrefix": "tenant",
          "FeatureProfile": "my-profile"
        }
      ]
    }
  }
}
```

| Parameter       | Description                                                                                                                         |
|-----------------|-------------------------------------------------------------------------------------------------------------------------------------|
| `AutoSetupPath` | The URL to trigger AutoSetup for each tenant. If empty, auto-setup will be triggered on the first tenant request, e.g. `/`, `/tenant-prefix` |
| `Tenants`       | The list of the tenants to install.                                                                                                 |

| Parameter                  | Description                                                                                                                                                                                                               |
|----------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ShellName`                | The technical shell / tenant name. It cannot be empty and must contain characters only. Use "Default" for the default tenant.                                                                                            |
| `SiteName`                 | The name of the site.                                                                                                                                                                                                     |
| `AdminUsername`            | The tenant username of the super user.                                                                                                                                                                                    |
| `AdminEmail`               | The email of the tenant super user.                                                                                                                                                                                       |
| `AdminPassword`            | The password of the tenant super user.                                                                                                                                                                                    |
| `DatabaseProvider`         | The database provider.                                                                                                                                                                                                    |
| `DatabaseConnectionString` | The connection string.                                                                                                                                                                                                    |
| `DatabaseTablePrefix`      | The database table prefix. Can be used to install a tenant on the same database.                                                                                                                                          |
| `RecipeName`               | The tenant installation Recipe name.                                                                                                                                                                                      |
| `RequestUrlHost`           | The tenant host URL.                                                                                                                                                                                                      |
| `RequestUrlPrefix`         | The tenant URL prefix.                                                                                                                                                                                                    |
| `FeatureProfile`           | Optionally, the name of the feature profile used by default. Only applicable if the "Feature Profiles" feature is used. See the [documentation of the Tenants module](../Tenants/README.md#feature-profiles) for details. |

!!! note
    Tenants array must contain the root tenant with `ShellName` equal to `Default`.
    Each tenant will be installed on demand (on the first tenant request).  
    If AutoSetupPath is provided, it must be used to trigger the installation for each tenant, e.g.:
    `/autosetup` - trigger installation of the Root tenant.
    `/mytenant/autosetup` - auto-install mytenant.

### User Secrets and Environment Variables

If your JSON configuration contains sensitive information, or you don't want to commit it to the repository (because e.g. Auto Setup is not utilized by the whole development team), it is recommended to use user secrets or environment variables instead.

[User secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets#secret-manager) are available during local development, and they are stored as JSON files. This means you can move the whole configuration from `appsettings.json` as-is. Alternatively, you can set each option directly from the command line (this will flatten any existing structures in the `secrets.json` file):

```shell
cd src/OrchardCore.Cms.Web
dotnet user-secrets init
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:ShellName" "Default"
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:SiteName" "AutoSetup Example"
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:SiteTimeZone" "Europe/Amsterdam"
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:AdminUsername" "admin"
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:AdminEmail" "info@orchardproject.net"
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:AdminPassword" "OrchardCoreRules1!"
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:RecipeName" "SaaS"
dotnet user-secrets set "OrchardCore:AutoSetup:Tenants:0:DatabaseProvider" "Sqlite"
```

If you use a setup like the above when working with the full source code of Orchard Core, then all copies of the source will use it, due to `OrchardCore.Cms.Web` having `UserSecretsId` pre-configured. This is really useful when contributing to Orchard Core. However, if you want to remove this functionality, just remove the `UserSecretsId` element from the given copy's `OrchardCore.Cms.Web.csproj`.

[Environment variables](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration#non-prefixed-environment-variables) are available on both server and local machine. But if you have multiple projects, you have to prefix them to avoid clashes.

```
"OrchardCore__AutoSetup__AutoSetupPath": ""

"OrchardCore__AutoSetup__Tenants__0__ShellName": "Default"
"OrchardCore__AutoSetup__Tenants__0__SiteName": "AutoSetup Example"
"OrchardCore__AutoSetup__Tenants__0__SiteTimeZone": "Europe/Amsterdam"
"OrchardCore__AutoSetup__Tenants__0__AdminUsername": "admin"
"OrchardCore__AutoSetup__Tenants__0__AdminEmail": "info@orchardproject.net"
"OrchardCore__AutoSetup__Tenants__0__AdminPassword": "OrchardCoreRules1!"
"OrchardCore__AutoSetup__Tenants__0__DatabaseProvider": "Sqlite"
"OrchardCore__AutoSetup__Tenants__0__DatabaseConnectionString": ""
"OrchardCore__AutoSetup__Tenants__0__DatabaseTablePrefix": ""
"OrchardCore__AutoSetup__Tenants__0__RecipeName": "SaaS"

"OrchardCore__AutoSetup__Tenants__1__ShellName": "AutoSetupTenant"
"OrchardCore__AutoSetup__Tenants__1__SiteName": "AutoSetup Tenant"
"OrchardCore__AutoSetup__Tenants__1__SiteTimeZone": "Europe/Amsterdam"
"OrchardCore__AutoSetup__Tenants__1__AdminUsername": "tenantadmin"
"OrchardCore__AutoSetup__Tenants__1__AdminEmail": "tenant@orchardproject.net"
"OrchardCore__AutoSetup__Tenants__1__AdminPassword": "OrchardCoreRules1!"
"OrchardCore__AutoSetup__Tenants__1__DatabaseProvider": "Sqlite"
"OrchardCore__AutoSetup__Tenants__1__DatabaseConnectionString": ""
"OrchardCore__AutoSetup__Tenants__1__DatabaseTablePrefix": ""
"OrchardCore__AutoSetup__Tenants__1__RecipeName": "Agency"
"OrchardCore__AutoSetup__Tenants__1__RequestUrlHost": ""
"OrchardCore__AutoSetup__Tenants__1__RequestUrlPrefix": "tenant"
```

For testing purposes, you may add the above environment variables into a "web" profile in the launchSettings.json file of the OrchardCore.Cms.Web project.  
Then, start the web app project with the following command:

```
dotnet run --launch-profile web
```

## Enabling Auto Setup Feature

To enable the Auto Setup feature, it is necessary to add it in the Web project's Startup file:

```csharp
    public void ConfigureServices(IServiceCollection services)
    {
        services
            .AddOrchardCms()
            .AddSetupFeatures("OrchardCore.AutoSetup");
    }
```

This feature is enabled by default in the default project included in the source code, but
is not with the application templates to prevent any unexpected behavior when a custom project
is created.

## Using Distributed Lock For Auto Setup

If multiple OrchardCore instances sharing the same database are launched, you might need a distributed lock for an atomic auto setup.
![Use case](./assets/lock-use-case.png)
You should enable the Redis Lock feature in the startup file.

```csharp
    public void ConfigureServices(IServiceCollection services)
    {
        services
            .AddOrchardCms()
            .AddSetupFeatures("OrchardCore.Redis.Lock", "OrchardCore.AutoSetup");
    }
```

Make sure you set the Redis configuration string via an environment variable or a configuration file.

```
"OrchardCore__Redis__Configuration": "192.168.99.100:6379,allowAdmin=true"
```

Optional Distributed Lock Parameters.

| Parameter | Description | Default Value |
| --- | --- |
| `LockTimeout` | The timeout in milliseconds to acquire a distributed auto setup lock. | 60 seconds |
| `LockExpiration` | The expiration in milliseconds of the distributed setup lock. | 60 seconds |

Lock configuration parameters are optional and can be set via environment variables or a configuration file.

```
"OrchardCore__AutoSetup__LockOptions__LockTimeout": "10000"
"OrchardCore__AutoSetup__LockOptions__LockExpiration": "10000"
```

## Additional information

Please refer to separate sections for additional information on setup:

- [OrchardCore.Setup - setting up an empty site](../Setup/README.md)

## Optional remote management application

Set both `RemoteManagementClientId` and `RemoteManagementClientSecret` in a tenant's
Auto Setup options to enable Remote Management CLI and its OpenID dependencies
after successful setup, and register a new confidential application with that
tenant's administrator role. Supply a unique identifier and a cryptographically
random secret through a secret configuration provider, not committed settings.
Existing application identifiers are rejected rather than overwritten.

Both settings are optional and must be supplied together. When omitted, Auto Setup
keeps the selected recipe's normal behavior. The administrator account is created
in either case, using the supplied administrator password. Feature profiles must
allow the required remote management features. `pomi install
--enable-remote-management` supplies these settings through the temporary setup
process environment and saves the application credentials locally for subsequent
commands.

## Videos

This video installs sites with Auto Setup, without the setup screen.

<!-- video:auto-setup -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/kewT2I9Nwdk" title="Auto Setup: Install Sites Without the Setup Screen" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video uses Redis for the distributed cache, locks, message bus and data protection.

<!-- video:redis -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/sKssHcovFW8" title="Redis: Distributed Cache, Locks, Bus and Data Protection" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
