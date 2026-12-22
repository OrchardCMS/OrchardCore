---
title: Remote management
description: Let the Pomi command line, scripts and AI assistants manage your site from another computer, and decide what each of them may do.
technical_manual:
  - reference/modules/RemoteManagement/README.md
  - reference/api/README.md
  - reference/api/authentication/README.md
  - guides/remote-management/README.md
---

# Remote management

Remote management lets programs do what you do in the admin: edit content, turn features on, set up tenants, run recipes and more. Two kinds of programs use it:

- **Pomi**, the Orchard Core command line. A developer or an IT team runs it on their own computer or in a script.
- **MCP clients**, such as an AI assistant, which connect with the Model Context Protocol.

Both sign in through your site's own [OpenID Connect server](../users/openid-server.md). A program acts for the person who signed in, and can only do what the permissions of that person allow.

| | |
| --- | --- |
| **Menu** | **Settings → Remote management** |
| **Permission** | *Manage remote management configuration* to open the screens, and *View and edit the OpenID Connect server settings.* to change the configuration. *Access remote management APIs* for the people and applications that manage the site remotely. |
| **Feature** | **Remote Management CLI** (`OrchardCore.RemoteManagement.Cli`) for Pomi, **Remote Management MCP** (`OrchardCore.RemoteManagement.Mcp`) for MCP clients. Each one turns on **Remote Management** (`OrchardCore.RemoteManagement`). |

By default only the Administrator role has these permissions.

!!! warning
    Remote management opens your site to programs. Turn it on only when you need it, and only on a site that uses HTTPS.

## Check and configure the authentication

![The Remote management page](images/remote-management.webp)

1. Open **Settings → Remote management**.
2. Read the **Authentication** card. Each requirement shows **Configured** or **Action required**.
3. Click **Configure remote management**, or **Repair remote management** when everything is already configured.

Only the settings remote management requires are changed. The other OpenID Connect settings, and the applications you added, are kept. The **Client applications** card opens the screens for Pomi and for MCP clients, when their features are on. Each of these screens also configures the authentication, so you can start there.

If the site accepts tokens from another site or service, you see an error instead: change **Settings → OpenID Connect → Token validation** first, see [Validate tokens](../users/openid-server.md#validate-tokens).

## Let people connect with Pomi

1. Turn on **Remote Management CLI** in **Tools → Features**.
2. Open **Settings → Remote management** and click **Configure Pomi CLI**.
3. Click **Configure CLI authentication**.
4. Give the people who use Pomi a role with *Access remote management APIs*, and with the permissions for what they manage, see [Manage roles](../users/roles.md).
5. Send them the address of the site.

When they connect, Pomi opens your site's login page in their browser, or shows a code to type on the **Device authorization** page of your site.

## Approve a sign-in code

A person who signs in from a computer without a browser gets an address and a code.

1. Open the address in a browser, and log in.
2. Check that the code on the **Device authorization** page is the one the program shows.
3. Click **Allow access**. If the codes differ, or if you didn't start this request, click **Cancel**.

Never approve a code that somebody else sent you: it gives them access with your account.

## Connect an MCP client

1. Turn on **Remote Management MCP** in **Tools → Features**.
2. Open **Settings → Remote management** and click **Configure MCP authentication**.
3. Click **Configure MCP authentication** at the bottom of the page.
4. Copy the **MCP endpoint** into your MCP client, and start the connection there.
5. Log in on the page that opens, read what the client asks for, and accept.

The client registers itself, and appears in **Access control → OpenID Connect → Applications**. The name it shows is the one it gave itself, so check that you started the connection before you accept.

An MCP client can't delete anything, run recipes or turn features off, unless your IT team allows it in the site's configuration.

## Register an MCP client manually

Do this when a client can't register itself, or when your IT team turned the automatic registration off.

1. Open **Settings → Remote management**, click **Configure MCP authentication**, then click **Register a client manually**.
2. Type a **Client identifier**, different for each client.
3. Type the **Callback URLs** that the client gives you, one per line.
4. Click **Register MCP client**.
5. Type the same identifier in the settings of the client.

## Stop a program from managing the site

- To stop one client, open **Access control → OpenID Connect → Applications** and delete its application.
- To stop one person, remove the role that has *Access remote management APIs* from their account.
- To stop all of them, turn off **Remote Management CLI**, **Remote Management MCP** and **Remote Management** in **Tools → Features**.
