# Code analyzers

The projects that reference the Orchard Core packages are checked by Roslyn analyzers, which report at build time some
mistakes that Orchard Core would otherwise ignore at runtime. There is nothing to configure: the analyzers come with the
packages, in `OrchardCore.SourceGenerators`.

| Rule | Severity | Reports |
| --- | --- | --- |
| [`OCSG002`](#ocsg002-a-feature-attribute-targets-a-feature-of-another-module) | Warning | A `[Feature]` attribute that targets a feature of another module |

## OCSG002: A feature attribute targets a feature of another module

> Feature 'OrchardCore.Media' is not defined by the current module 'MyModule', so OrchardCore will ignore this target. Known local feature IDs: MyModule, MyModule.Gallery.

The `[Feature]` attribute of a class, such as a startup class, a controller or a permission provider, gives the feature that
the class belongs to. Orchard Core only looks for this feature among the ones that the manifest of the same module declares. If
it isn't there, the attribute is ignored, and the class belongs to the default feature of its module.

```csharp
// Reported: 'OrchardCore.Media' is declared by another module, so this class runs whenever 'MyModule' is enabled.
[Feature("OrchardCore.Media")]
public sealed class MediaStartup : StartupBase
{
}
```

Use one of these instead:

- To run a startup class only when a feature of another module is enabled, use `[RequireFeatures]`:

    ```csharp
    [RequireFeatures("OrchardCore.Media")]
    public sealed class MediaStartup : StartupBase
    {
    }
    ```

- To have a feature of its own, which can depend on the other module, declare it in the `Manifest.cs` of the module, and use
  its ID in the attribute:

    ```csharp
    [assembly: Feature(
        Id = "MyModule.Gallery",
        Name = "My Gallery",
        Dependencies = ["OrchardCore.Media"]
    )]
    ```

    ```csharp
    [Feature("MyModule.Gallery")]
    public sealed class GalleryStartup : StartupBase
    {
    }
    ```

## Suppress a rule

Like any other analyzer, a rule can be changed or disabled in an `.editorconfig` file:

```ini
[*.cs]
dotnet_diagnostic.OCSG002.severity = none
```
