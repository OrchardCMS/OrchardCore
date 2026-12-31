---
packages:
  - OrchardCore.Configuration.KeyVault
aliases: ../core/KeyVault.Azure/
moved_from: /reference/core/KeyVault.Azure/
---

# Azure Key Vault

The Azure Key Vault configuration provider adds app configuration values from the Azure Key Vault in order to safeguard your cryptographic keys and secrets used by your app. It also contains a custom override of the DefaultKeyVaultManager class that retrieves secrets from Azure Key Vault and translates --- to an underscore (_) and -- to a colon (:). Both underscores and colons are illegal characters in Azure Key Vault.

Example:
Key Vault Input: "OrchardCore--Shells--Database--ConnectionString".
Output: "OrchardCore:Shells:Database:ConnectionString".
See <https://github.com/OrchardCMS/OrchardCore/issues/6359>.

## Authenticating with Azure Key Vault

By default, the Azure Key Vault configuration provider uses the [Azure Identity library](https://github.com/Azure/azure-sdk-for-net/blob/master/sdk/identity/Azure.Identity/README.md) for Microsoft Entra ID (Azure Active Directory) token authentication support across the Azure SDK. At this time, the OrchardCore.Azure.KeyVault only supports the DefaultAzureCredential setting, which is appropriate for most scenarios where the application is intended to be run in Azure.

When debugging or executing locally, developers have several options for authenticating with Azure Key Vault. To authenticate in Visual Studio, select the **Tools → Options** menu to launch the Options dialog. Then navigate to the Azure Service Authentication options to sign in with your Microsoft Entra ID account. Developers using Visual Studio Code can use the [Azure Account Extension] to authenticate via the IDE.

## Configuration

In addition, you will need to specify the name of your Azure Key Vault and optionally a reload interval in seconds.

```jsonc
{
  "OrchardCore": {
    "KeyVault": {
      "Azure": {
        "KeyVaultName": "",
        // Set the name of your Azure Key Vault (not required if you are adding VaultURI).
        "VaultURI": "",
        // Set the Vault URI of your Azure Key Vault (not required if you are adding KeyVaultName).
        "ReloadInterval": null
        // Optional, sets the number of seconds to wait between attempts at polling the Azure Key Vault for changes. Leave blank to disable reloading.
      }
    }
  }
}
```

In the `Program.cs`, add `AddOrchardCoreAzureKeyVault()` to the Generic Host in `CreateHostBuilder()`.

```csharp
using OrchardCore.Configuration.KeyVault.Extensions;

public class Program
{
    public static Task Main(string[] args)
        => BuildHost(args).RunAsync();

    public static IHost BuildHost(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .AddOrchardCoreAzureKeyVault()
            .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<Startup>())
            .Build();
}
```

## Video

This video keeps settings out of files with Azure Key Vault.

<!-- video:azure-key-vault-configuration -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/2j4Zyof8c0E" title="Azure Key Vault Configuration: Keep Settings Out of Files" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
