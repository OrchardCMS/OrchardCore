---
features:
  OrchardCore.Features: Features
---

# Features

The `OrchardCore.Features` module lets the administrator of a site manage the installed modules and enable or disable the features they provide.

## Managing features

Go to **Tools → Features** in the admin (requires the `Manage features` permission). Each feature has a switch, and **Apply** applies every change at once, in a single update of the tenant's shell descriptor, which reloads the tenant:

- Enabling a feature also enables any feature it depends on.
- Disabling a feature also disables the enabled features that depend on it.

Clicking a feature shows its details beside the list: its status, its id, its module, the features it depends on and the enabled features that depend on it, and links to its documentation and to the website of its author.

Some features are marked as *always enabled* by their module and cannot be turned off. The [user manual](../../../user-manual/getting-started/features.md) describes the screen.

## Documentation link

A feature links to a page documenting it with the `DocumentationUrl` property of its `Feature` attribute, shown as **Documentation** in the details of the feature in **Tools → Features**, next to the **Website** of its module. Both open in a new tab. Set it on the `Module` attribute to link all the features of a module that don't declare their own:

```csharp
[assembly: Module(
    Name = "Reviews",
    Author = "My Company",
    Website = "https://example.com",
    DocumentationUrl = "https://example.com/docs/reviews"
)]

[assembly: Feature(
    Id = "MyCompany.Reviews.Moderation",
    Name = "Reviews Moderation",
    Description = "Lets editors approve the reviews before they are shown.",
    Category = "Commerce",
    DocumentationUrl = "https://example.com/docs/reviews/moderation"
)]
```

Only absolute `http` and `https` addresses are rendered. Every feature of Orchard Core links to the page of the documentation describing it, built from `ManifestConstants.OrchardCoreDocumentation`.

## Details of a feature

The page renders the details of every feature with the `FeatureDetails` partial view, in a template that the script shows in the card beside the list when a feature is selected, without another request to the server. The rows of the list are built by the display drivers of `FeatureEntry` for the `SummaryAdmin` and `SummaryAdminGrid` display types.

## Permissions

| Permission         | Description                          |
|--------------------|--------------------------------------|
| `Manage features`  | Allows enabling and disabling features. |

Granted to the `Administrator` role by default.

## Enabling features with a recipe

Features can be enabled or disabled from a recipe using the `Feature` step. List the feature ids to turn on or off:

```json
{
  "steps": [
    {
      "name": "Feature",
      "enable": [
        "OrchardCore.Contents",
        "OrchardCore.Lists"
      ],
      "disable": [
        "OrchardCore.HomeRoute"
      ]
    }
  ]
}
```

This is the recommended way to compose a site's enabled feature set as part of a setup or deployment recipe.

A feature id that is not installed is skipped, in `enable` and in `disable`. The recipe still succeeds, and a warning is written to the log naming the feature and the recipe. A recipe can list a feature that only some applications include. The name in the warning is the recipe's name, or the recipe file name when the recipe has none. A feature that is installed but not available on the tenant, such as a feature limited to the default tenant, is skipped without a warning.

## Enabling features from code

`IShellFeaturesManager` enables and disables the features of the current tenant:

```csharp
await shellFeaturesManager.EnableFeaturesAsync("MyCompany.Reviews.Moderation");
```

This overload enables a feature only when all its dependencies are already enabled, including the ones declared with `EnabledByDependencyOnly`. Otherwise it enables nothing for that feature, and writes a warning to the log. To enable the missing dependencies too, pass the features with `force: true`:

```csharp
var features = (await shellFeaturesManager.GetAvailableFeaturesAsync())
    .Where(feature => feature.Id == "MyCompany.Reviews.Moderation");

await shellFeaturesManager.EnableFeaturesAsync(features, force: true);
```

In the same way, `DisableFeaturesAsync` disables a feature that other enabled features depend on only with `force: true`, which disables these features too.

## Videos

This video shows how to enable and disable features.

<!-- video:features-manage -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/BmreMHrfixM" title="Features: Enable and Disable What Your Site Uses" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video explains feature dependencies, and features that enable others.

<!-- video:features-dependencies -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/3tyO-8nl5EQ" title="Features: Dependencies and Features That Enable Others" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
