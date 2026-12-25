---
features:
  OrchardCore.AdminMenu: Admin Menu
---

# Admin menu

The Admin Menu module provides a way for users to create custom admin menus through the Admin UI.

## General concepts

There are two basic concepts:

1. **Admin Menu**: A tree of Admin Nodes whose root is at the first level of the Admin Menu. There can be one or several of them.  

2. **Admin node**: Each one of the nodes that form an Admin Menu. An AdminNode can contain other Admin Nodes. Each admin node results in one or more menu items rendered on TheAdmin menu.

These trees of menu items are merged with the standard admin menu that Orchard Core provides out of the box. In this document when we refer to that menu that is provided by Orchard Core out of the box we use the term **TheAdmin Menu**.

You can disable an Admin Menu and it won't be shown.

You can disable an Admin Node and neither it nor their descendants will be shown.

## How to create admin menu

1. Ensure the Admin Menu module is enabled.

2. Go to Tools: Admin Menus.

3. Create a new Admin Menu, and start adding Admin Nodes to it. The Link Admin Node is the simplest type and it's perfect to test the feature.

4. As you keep adding Admin Nodes you will see them rendered automatically on TheAdmin Menu.

## Provided admin node types

At the time of writing this document there are 3 Admin Node Types provided out of the box by Orchard Core:

1. **Link admin node**: It provides a simple menu item. The user can add a text, a URL, and a Font Awesome icon class so that the current admin theme can use them when rendering the menu item. At the moment TheAdmin theme is using that icon class only for first level menu items.
This link is the only one provided by the OrchardCore.AdminMenu module itself.

2. **Content types admin node**: It provides a list of menu items containing a menu item for each content type. The links point to the Index action in the Contents Controller.
This node type is provided by the OrchardCore.Contents module.

3. **Lists admin node**: It provides menu items pointing to the Edit Page of those Content Items that include a part list on them.
For example, if you have a Blog Content Type, and several Blog Content Items, it will provide a link for each existing Blog.
This node type is provided by the OrchardCore.Lists module.

Note that each one of these nodes can have other nodes nested on it. The nesting is done through drag and drop on the UI.

## How are the admin menu rendered as admin menu items

### How it works without the admin menu module

The Admin Menu that OrchardCore provides out of the box it's built broadly speaking like this:

1. NavigationManager retrieves all classes that implement `INavigationProvider`. There are many of them through many modules with the file name of "AdminMenu.cs".

2. On each AdminMenu the NavigationManager calls the BuildNavigationAsync method, passing a builder to it. The builder is the object where each AdminMenu can add their own menuItems.

3. Once all the AdminMenu classes finished adding their own menu items to the builder, the NavigationManager uses the info on the builder to "render" the full menu.

### What changes when the admin menu is enabled

1. The AdminMenu module declares it's own `INavigationProvider` and so it will be called too by NavigationManager. The name of that `INavigationProvider` is AdminMenuNavigationProvidersCoordinator.

2. The coordinator retrieves all AdminMenu stored on the database and for each one of them call a BuildTreeAsync method, where each node add recursively its own menu items to the builder.

## Deployment plan step and recipe step

The module provides an Admin Menu Deployment Step. So an admin user can spend some time configuring a custom admin menu, add it to a deployment plan, export a JSON file, and use the generated JSON on a setup recipe. This way the sites that are built using that recipe will have the admin menu as the user prepared it.

## Permissions

There are two kind of permissions associated with the module:

1. Manage Admin Menus. It its about being able to create edit and delete admin menus from the admin.

2. View Admin Menus. It enables the possibility to show or hide an admin menu per role. You can do that from the standard Edit Roles page

## Developing custom admin node types

Any module can add it's own custom admin node types so that they can be used by users to build custom admin menus.

Commonly the steps that you follow in order to do that are:

1. Add a class that inherits from `AdminNode`. On this class add the specific properties that you want for your node type. This is the info that will go into the database.
2. Add a Driver to handle the display and edit of your admin node on the Admin. This won't handle the actual rendering of the admin menu. Drivers are only about the views required to create and edit the admin menu.
3. Optionally, you could implement a ViewModel to move info between the edit views and the driver.
4. Add a class that implements IAdminNodeNavigationBuilder. Its BuildNavigationAsync() method will be called by the AdminMenuNavigationProvidersCoordinator class when it is time to render the menu.
5. Create the views required to create and edit the admin nodes based on your node type.
6. Register the new services `services.AddAdminNode<CustomAdminNode, CustomAdminNodeNavigationBuilder, CustomAdminNodeDriver>();`

By convention you should store all these non-view classes on a "AdminNodes" folder. This is optional.

By convention you have to store the views on a "Items" folder inside the "Views" folder. This is required.

Don't forget to register the corresponding classes on the Startup class.

### Code snippets based on the LinkAdminNode

This is the LinkAdminNode.cs

```csharp

public class LinkAdminNode : AdminNode
{
    [Required]
    public string LinkText { get; set; }

    [Required]
    public string LinkUrl { get; set; }

    public string IconClass { get; set; }

    /// <summary>
    /// The names of the permissions required to view this admin menu node
    /// </summary>
    public string[] PermissionNames { get; set; } = Array.Empty<string>();
}
```

This is how `LinkAdminNodeBuilder` builds a link.

This class is responsible for:

* Converting the admin node info in the database to menuItems and adding them to the global builder.

* Setting the id of the menu item to the `UniqueId` of the node, so that a template can target it, e.g. `NavigationItemText_Id-[UniqueId].cshtml`. A node that builds several menu items adds a suffix, separated by an underscore, to keep their ids unique, e.g. `[UniqueId]_[ContentType]`.

* Calling the same `BuildNavigationAsync()` method on each of their AdminNode's children.

This pattern ensures that at the end of the process the full tree will be processed.

```csharp
public Task BuildNavigationAsync(MenuItem menuItem, NavigationBuilder builder, IEnumerable<IAdminNodeNavigationBuilder> treeNodeBuilders)
{
    // Cast the received item to the concrete admin node type we are handling.
    var node = menuItem as LinkAdminNode;
    if (node == null || String.IsNullOrEmpty(node.LinkText) || !node.Enabled)
    {
        return Task.CompletedTask;
    }

    // This is the standard Orchard Core way of adding menuItems to a builder.
    return builder.AddAsync(new LocalizedString(node.LinkText, node.LinkText), async itemBuilder =>
    {
        var nodeLinkUrl = node.LinkUrl;
        if (!String.IsNullOrEmpty(nodeLinkUrl) && nodeLinkUrl[0] != '/' && !nodeLinkUrl.Contains("://"))
        {
            if (nodeLinkUrl.StartsWith("~/", StringComparison.Ordinal))
            {
                nodeLinkUrl = nodeLinkUrl[2..];
            }

            // Check if the first segment of 'nodeLinkUrl' is not equal to the admin prefix.
            if (!nodeLinkUrl.StartsWith($"{_adminOptions.AdminUrlPrefix}", StringComparison.OrdinalIgnoreCase) ||
                (nodeLinkUrl.Length != _adminOptions.AdminUrlPrefix.Length
                && nodeLinkUrl[_adminOptions.AdminUrlPrefix.Length] != '/'))
            {
                nodeLinkUrl = $"{_adminOptions.AdminUrlPrefix}/{nodeLinkUrl}";
            }
        }

        // Add the actual link.
        itemBuilder.Id(node.UniqueId);
        itemBuilder.Url(nodeLinkUrl);
        itemBuilder.Priority(node.Priority);
        itemBuilder.Position(node.Position);

        if (node.PermissionNames.Any())
        {
            var permissions = await _adminMenuPermissionService.GetPermissionsAsync();
            // Find the actual permissions and apply them to the menu.
            var selectedPermissions = permissions.Where(p => node.PermissionNames.Contains(p.Name));
            itemBuilder.Permissions(selectedPermissions);
        }

        // Add adminNode's IconClass property values to menuItem.Classes.
        // Add them with a prefix so that later the shape template can extract them to use them on a <i> tag.
        node.IconClass?.Split(' ').ToList().ForEach(c => itemBuilder.AddClass("icon-class-" + c));

        // Let children build themselves inside this MenuItem.
        // Todo: This logic can be shared by all TreeNodeNavigationBuilders.
        foreach (var childTreeNode in menuItem.Items)
        {
            try
            {
                var treeBuilder = treeNodeBuilders.FirstOrDefault(x => x.Name == childTreeNode.GetType().Name);
                await treeBuilder.BuildNavigationAsync(childTreeNode, itemBuilder, treeNodeBuilders);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "An exception occurred while building the '{MenuItem}' child Menu Item.", childTreeNode.GetType().Name);
            }
        }
    });
}
```

## CREDITS

### Font Awesome icon picker

<https://farbelous.github.io/fontawesome-iconpicker/>

Originally written by (c) 2016 Javi Aguilar

Licensed under the MIT License
<https://github.com/farbelous/fontawesome-iconpicker/blob/master/LICENSE>

### jQuery UI nested sortable

v 2.1a / 2016-02-04
<https://github.com/ilikenwf/nestedSortable>

Depends on:
jquery.ui.sortable.js 1.10+

Copyright (c) 2010-2016 Manuele J Sarfatti and contributors
Licensed under the MIT License
<http://www.opensource.org/licenses/mit-license.php>

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/R_Z6gPoAfHE" title="Menus and navigation in Orchard Core - Dojo Course 3 (09)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/3w68lDwUzFQ" title="Adding an admin menu from code in Orchard Core - Dojo Course 3 (37)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video takes a tour of the admin: its menu, its search and its main screens.

<!-- video:admin-tour -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/hQPLynQAPeY" title="The Admin: Find Your Way Around Orchard Core" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video shows how to add your own links to the admin menu.

<!-- video:admin-menus-custom -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/YEWzj98xntI" title="Admin Menus: Add Your Own Links to the Admin Navigation" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates an admin theme to restyle the admin.

<!-- video:admin-theme-create -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ht6M2TWKLaU" title="Create an Admin Theme: Restyle the Admin" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
