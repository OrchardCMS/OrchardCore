# Features (`OrchardCore.Features`)

The `OrchardCore.Features` module lets the administrator of a site manage the installed modules and enable or disable the features they provide.

## Managing features

Go to **Tools → Features** in the admin (requires the `Manage features` permission). Each feature has a switch, and **Save** applies every change at once, in a single update of the tenant's shell descriptor, which reloads the tenant:

- Enabling a feature also enables any feature it depends on.
- Disabling a feature also disables the enabled features that depend on it.

Clicking a feature shows its details beside the list: its status, its id, its module, the features it depends on and the enabled features that depend on it, and the documentation and video links its manifest declares.

Some features are marked as *always enabled* by their module and cannot be turned off. The [User Manual](../../../user-manual/getting-started/features.md) describes the screen.

## Documentation and video links

A feature links to a page documenting it and to a video presenting it with the `DocumentationUrl` and `VideoUrl` properties of its `Feature` attribute. The details of the feature in **Tools → Features** show them as **Documentation** and **Watch the video**. Set them on the `Module` attribute to link all the features of a module that don't declare their own:

```csharp
[assembly: Feature(
    Id = "MyCompany.Reviews",
    Name = "Reviews",
    Description = "Lets visitors review the products.",
    Category = "Commerce",
    DocumentationUrl = "https://example.com/docs/reviews",
    VideoUrl = "https://www.youtube.com/watch?v=..."
)]
```

Only absolute `http` and `https` URLs are rendered.

## Adding to the details of a feature

The rows of the list and the details of a feature are built by display drivers of `FeatureEntry`, the `SummaryAdmin` display type for a row and the `DetailAdmin` display type for the details. A module adds a section to the details with a display driver placing its shape in the `Content` zone:

```csharp
public sealed class FeatureUsageDisplayDriver : DisplayDriver<FeatureEntry>
{
    public override IDisplayResult Display(FeatureEntry entry, BuildDisplayContext context)
    {
        return View("FeatureEntry_Usage_DetailAdmin", entry)
            .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:20");
    }
}
```

The built-in sections are at positions 1 (status and description), 5 (links), 10 (dependencies) and 15 (technical details).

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

## Videos

This video shows how to enable and disable features.

<!-- video:features-manage -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/BmreMHrfixM" title="Features: Enable and Disable What Your Site Uses" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video explains feature dependencies, and features that enable others.

<!-- video:features-dependencies -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/3tyO-8nl5EQ" title="Features: Dependencies and Features That Enable Others" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
