---
last_update:
  date: 2026-06-02
page_authors:
  - "Mike Alhayek"
  - "Hisham Bin Ateya"
  - "Gábor Pór"
  - "Szabolcs Deme"
  - "Antoine Griffard"
features:
  OrchardCore.Roles: Roles
  OrchardCore.Roles.Core: Roles Core Services
---

# Roles

Enabling the `OrchardCore.Roles` module will allow you to manage the user roles.

## Predefined Roles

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

## Roles Configuration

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

### Example: Adding a New Permission to a Role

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

## Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FmgZHpFHCcg" title="User management in Orchard Core - Dojo Course 3 (06)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/2O1F7pwUrTY" title="Permissions and authorization in code in Orchard Core - Dojo Course 3 (35)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/PY61oZm6mBo" title="Developing custom Orchard Core permissions - Dojo Course 3 (36)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
