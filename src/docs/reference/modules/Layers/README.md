# Layers (`OrchardCore.Layers`)

The Layers can be managed from the **Design → Widgets** page in the admin.

A Layer has a name, a description and a rule in which you specify a condition to render the widgets that will be associated to this Layer.

![The Create Layer page, with the name and description of a layer.](images/create-layer.webp)

_The Layer needs to be saved first to reveal the Rule option._

When you add a widget into a zone, you must also select a Layer to associate the widget with. The widget is displayed if the Layer's corresponding display rule evaluates to true.

![The Widgets and Layers page, with the Add widget menu of the Content zone open.](images/add-widget.webp)

You can select the checkbox next to each Layer in order to highlight the associated Widgets on the left.

When a request is re-executed to display an error page, layer rules are evaluated for that page. Previously added layer widgets are replaced, without duplicating widgets or removing unrelated zone content.

In the rule you may specify multiple conditions which must evaluate to true, or you can use condition groups, `All` or `Any`, to vary the rule.

![The Edit Layer page, with the Available Rules dialog open.](images/layer-rules.webp)

_There can be multiple Rules in place for one Layer._

!!! note
    Layer rules have been upgraded from a single JavaScript rule to conditions during RC2, so this document may differ depending on your version.
    A migration converts existing JavaScript rules into either matching conditions or JavaScript conditions.

## Conditions

Here are some available conditions:

| Condition          | Description                                                                                  |
|--------------------|----------------------------------------------------------------------------------------------|
| `Homepage`         | Whether the current page is the site homepage                                                |
| `Is anonymous`     | Whether the current user is anonymous, i.e. not authenticated.                               |
| `Is authenticated` | Whether the current user is authenticated.                                                   |
| `Role`             | A role condition evaluates the current users roles against a value.                          |
| `Url`              | A URL condition evaluates the current URL against a value.                                   |
| `Culture`          | A culture condition evaluates the current ui culture against a value.                        |
| `Content Type`     | A content type condition evaluates the currently displayed content types against a value.    |
| `Javascript`       | A script condition written in JavaScript.                                                    |
| `All`              | An all condition group contains other conditions which are all required to be true.          |
| `Any`              | An any condition group contains other conditions but only requires any condition to be true. |
| `Boolean`          | A boolean condition evaluating to `true` or `false`.                                         |

Ex: The `Always` Layer has a `Boolean Condition` set to `true`, so widgets on this Layer will always be shown.

Refer to [Rules](../Rules/README.md) for more information about creating custom conditions.

Refer to [Scripting](../Scripting/README.md#layers-orchardcorelayers) for more information about the available JavaScript methods.

## Zones

The zones that are listed can be set in the **Design → Settings → Zones** admin page.

You must have declared the corresponding zones as sections in your theme:

=== "Liquid"

    ``` liquid
    {% render_section "Header", required: false %}
    ```

=== "Razor"

    ``` html
    @await RenderSectionAsync("Header", required: false)
    ```

## Core feature

A module can use the layers and zones without the admin pages of Orchard Core, e.g. to manage widgets with its own editing workflow. The `OrchardCore.Layers.Core` feature has no admin page nor menu, and is only enabled as a dependency of other features. It provides:

- The rendering of the widgets of the layers on the site.
- `ILayerService`, which loads and updates the layers and finds their widgets.
- The `LayerSettings` with the zones of the site, the `LayerMetadata` of the widgets and the *Manage layers* permission.
- The `Layers` recipe step when `OrchardCore.Recipes.Core` is enabled, the **All layers** deployment step when `OrchardCore.Deployment` is, and the `siteLayers` GraphQL query when `OrchardCore.Apis.GraphQL` is.
- The [JavaScript methods](../Scripting/README.md#layers-orchardcorelayers) of the layers.

`OrchardCore.Layers` depends on it and adds the **Widgets** and **Zones** pages, and the layer fields of the widget editor.

Reference the `OrchardCore.Layers.Core` package for the types, and the `OrchardCore.Layers` package for the feature, and depend on the core feature in the manifest of the module:

```csharp
[assembly: Feature(
    Id = "My.Module",
    Name = "My Module",
    Dependencies = ["OrchardCore.Layers.Core"]
)]
```

Then read the zones of the site from its settings:

```csharp
using OrchardCore.Layers.Models;
using OrchardCore.Settings;

public sealed class ZoneList
{
    private readonly ISiteService _siteService;

    public ZoneList(ISiteService siteService)
    {
        _siteService = siteService;
    }

    public async Task<string[]> GetZonesAsync()
    {
        var settings = await _siteService.GetSettingsAsync<LayerSettings>();

        return settings.Zones;
    }
}
```

The zones are the ones entered in the **Zones** settings or imported by a recipe, not the sections the active theme declares. Without the `OrchardCore.Layers` feature they can only be changed by a recipe or by code.

`ILayerService` changes the live site and doesn't check permissions: a page calling it has to authorize the user with `Permissions.ManageLayers`. To let users edit a rule stored outside of the layers, see [Reuse the rule editor](../Rules/README.md#reuse-the-rule-editor).

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/NCvytsdED_o" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video shows widgets on the right pages with layers and zones.

<!-- video:layers-zones -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/pTtKqJHzB8E" title="Layers: Show Widgets on the Right Pages" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a landing page with flows, widgets and layers.

<!-- video:build-a-landing-page -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ta8TipzNdOs" title="Build a Landing Page With Flows, Widgets and Layers" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Recipe Configuration

Layer settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "LayerSettings": {
        "Zones": [
          "Content",
          "Footer",
          "Header"
        ]
      }
    }
  ]
}
```

| Property | Type            | Description                                       |
|----------|-----------------|---------------------------------------------------|
| `Zones`  | Array of String | The list of available zones for widget placement. |
