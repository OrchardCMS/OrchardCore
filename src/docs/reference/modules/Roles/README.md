---
features:
  OrchardCore.Roles: Roles
  OrchardCore.Roles.Core: Roles Core Services
---

# Roles

Enabling the `OrchardCore.Roles` module will allow you to manage the user roles.

## Predefined roles

Orchard Core defines the following predefined permission stereotypes:

| Name            | Description                                                          |
|-----------------|----------------------------------------------------------------------|
| `Administrator` | A **system role** that grants all permissions to the assigned users. |
| `Anonymous`     | A **system role** representing all non-authenticated users.          |
| `Authenticated` | A **system role** representing all authenticated users.              |
| `Author`        | Grants users the ability to create content.                          |
| `Contributor`   | Grants users the ability to contribute content.                      |
| `Editor`        | Grants users the ability to edit existing content.                   |
| `Moderator`     | Grants users the ability to moderate content.                        |

:::note

System roles cannot be deleted, and the `Administrator` role cannot be edited.

:::

## Roles configuration

Roles can be created and configured through the roles menu in the admin dashboard, but also through a recipe step. Note that roles for features are not predefined. They are created out of predefined permission stereotypes.

A sample of a roles configuration step:

```json
{
    "steps": [
        {
            "name": "roles",
            "Roles": [
                {
                    "Name": "Journalist",
                    "Description": "Journalist Role",
                    "PermissionBehavior": "Replace",
                    "Permissions": ["PublishContent", "EditContent"]
                },
                {
                    "Name": "Subscriber",
                    "Description": "Subscriber Role",
                    "PermissionBehavior": "Replace",
                    "Permissions": []
                }
            ]
        }
    ]
}
```

The `Roles` recipe step supports specific permission behaviors so you can control how permissions are managed within a role. The following behaviors are available:

- **Replace**: This behavior removes all existing permissions associated with the role and replaces them with the new permissions from the `Permissions` collection. This is the default behavior.
- **Add**: This behavior adds the new permission(s) from the `Permissions` collection to the role, but only if they do not already exist. Existing permissions are left unchanged.
- **Remove**: This behavior removes the specified permission(s) from the role's existing permissions based on the `Permissions` collection.

### Example: Adding a new permission to a role

For instance, to add the "CanChat" permission to the `Subscriber` role, use the following configuration:

```json
{
    "steps": [
        {
            "name": "roles",
            "Roles": [
                {
                    "Name": "Subscriber",
                    "PermissionBehavior": "Add",
                    "Permissions": ["CanChat"]
                }
            ]
        }
    ]
}
```

## Declaring permissions

A module declares its permissions in an `IPermissionProvider`. Create the description with `LocalizationSource`, and pass the type that declares the permission as the translation context:

```csharp
using OrchardCore.Localization;
using OrchardCore.Security.Permissions;

namespace MyModule;

public static class MyPermissions
{
    public static readonly Permission ManageWidgets = new(
        "ManageWidgets",
        LocalizationSource.Create("Manage widgets", typeof(MyPermissions)));
}
```

The roles editor and the admin menu and menu item permission pickers translate the description with the full name of that type as the context, for example `MyModule.MyPermissions`, so a PO file entry for the description uses `msgctxt "MyModule.MyPermissions"`. These descriptions are translated only with PO files. They are not listed in Data Localization. The source remains untranslated; use `IStringLocalizerFactory.Localize(permission.Description)` at display time, or `permission.Description.Value` when the original text is needed.

A description passed as a plain `string` is still supported, for example `new Permission("ManageWidgets", "Manage widgets")`. The constructor wraps it in a `LocalizationSource` without a type. It is not translated with PO files, but it can be translated with Data Localization in the roles editor. Built-in templates, for example `"Edit {0}"`, use this context-free path because the format arguments are applied before the description is shown; the permissions built from them, for example "Edit Article", are also translated with Data Localization. Permission categories are translated with Data Localization too.

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FmgZHpFHCcg" title="User management in Orchard Core - Dojo Course 3 (06)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/2O1F7pwUrTY" title="Permissions and authorization in code in Orchard Core - Dojo Course 3 (35)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/PY61oZm6mBo" title="Developing custom Orchard Core permissions - Dojo Course 3 (36)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video controls who can do what with roles and permissions.

<!-- video:roles-and-permissions -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Jz57DRQlIts" title="Roles and Permissions: Control Who Can Do What" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sets content permissions by content type and by owner.

<!-- video:roles-content-permissions -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/dm2dLVWDg08" title="Content Permissions: By Content Type and by Owner" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video declares permissions and checks them in your module.

<!-- video:permissions-create -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Agv3a67CId4" title="Permissions: Declare Them and Check Them in Your Module" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a members area with registration, roles and members-only pages.

<!-- video:build-a-members-area -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/zkYk-F01wQg" title="Build a Members Area: Registration, Roles and Members-Only Pages" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
