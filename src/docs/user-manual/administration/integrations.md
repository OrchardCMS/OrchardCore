---
title: Integrations
description: Connect the site to external services, such as an email or text message service, add several connections to the same service, and turn them on and off.
technical_manual:
  - reference/modules/Integrations/README.md
---

# Integrations

An **integration** connects the site to an external service, for example an SMTP mail server that sends the site's email, or a Twilio account that sends its text messages. All of them are in one place, the **Integrations** page, grouped by kind: **Email**, **SMS**, and the kinds other features add.

You can add as many integrations of a service as you need, each with its own name and settings: for example one SMTP server for password resets and another one for newsletters. Each one can be turned off on its own, without losing its settings. A service that does several things, such as sending both email and text messages, is listed under each kind, and one integration of it works for all of them.

![The Integrations page, listing two SMTP integrations and a Twilio integration with their type, provider and state, the Default badges of the default email and SMS integrations, and the Type filter in the toolbar](images/integrations.webp)

| | |
| --- | --- |
| **Menu** | **Tools → Integrations** |
| **Permission** | *Manage integrations* (the Administrator role has it by default) |
| **Feature** | **Integrations** (`OrchardCore.Integrations`). It is turned on with the features that use integrations, such as **Email** and **SMS**. |

## Before you start

The **Add integration** list only shows the services of the features that are turned on: turn on **Email** to connect an email service, and **SMS** to connect a text message service (see [Features](../getting-started/features.md#turn-a-feature-on)). You don't need to turn on a feature for each service: the site does it when you add the first integration of a service.

Get the connection details, such as server names, accounts and passwords, from whoever runs the service.

## Add an integration

1. Open **Tools → Integrations** and click **Add integration**.
2. Find the service in the list. Click a kind of service on the left, such as **Email** or **SMS**, to show only its services, or type in **Search providers** to filter them. **All** shows the services of every kind again.
3. Click **Add** under the service.
4. Type a **Name** for the integration. It is how you find it later, for example when you choose the default email provider.
5. Fill in the settings of the service. Each service has its own, described on its page: [Email](../settings/email.md) and [SMS](../settings/sms.md).
6. Click **Save**.

![The Add integration dialog, with the kinds of services on the left and the email and SMS services grouped by kind](images/add-integration.webp)

The first email integration you turn on becomes the site's default email provider, and the first SMS integration its default SMS provider. If you save with a mistake, such as a phone number that isn't valid, fix it and save again: the passwords and tokens you typed are kept.

| Field | What it does |
| --- | --- |
| **Provider** | The service the integration connects to. It can't be changed. |
| **Name** | Required. A name that no other integration of the site has. |
| **Enabled** | Clear it to stop using the integration while keeping its settings. |

## Find an integration

1. Open **Tools → Integrations**.
2. Type part of its name or of its service in **Search**, or choose a kind of service, such as **Email** or **SMS**, in the **Type** list of the toolbar. **All types** lists every integration again.

The **Type** list also filters the integrations set up by your IT team.

## Change an integration

1. Open **Tools → Integrations**.
2. Click the name of the integration, or **Edit**.
3. Change the settings.
4. Click **Save**.

![The editor of an SMTP integration, with its name and enabled state in the General card, the sender in the Sender card and the server settings in the Network delivery card](images/smtp-integration.webp)

Changes apply right away, without restarting the site.

## Turn an integration on or off

1. Open **Tools → Integrations**.
2. Open the actions of the integration and click **Disable** (or **Enable**).
3. When you disable it, click **Yes** to confirm. When it is the default integration of its kind, the message says so.

To turn several on or off at once, tick them, then choose **Enable** or **Disable** in the bulk actions list. A turned-off integration isn't used to send anything. If it was the default email or SMS provider, another integration of its kind is used until you choose one.

## Choose the default integration

Each kind of service has a default integration, used when nothing else selects one: the default email provider and the default SMS provider. The **Integrations** page shows it with a **Default** badge.

1. Open **Tools → Integrations**.
2. Open the actions of the integration and click **Set as default**.

An integration of a service of several kinds can be the default of each kind separately: its actions show **Set as default for Email**, **Set as default for SMS**, and its badges say which kinds it is the default of. Only an enabled integration can be the default. You can also choose it in [Email](../settings/email.md#choose-the-default-provider) and [SMS](../settings/sms.md#choose-the-default-provider) settings.

## When an integration says Provider off

An integration with a **Provider off** badge isn't used, whatever its state: the feature of its kind of service, such as **Email** or **SMS**, is turned off. Its editor says so and only shows its name. Turn the feature on again in **Tools → Features**: the services of its enabled integrations are turned back on with it.

## Delete an integration

1. Open **Tools → Integrations**.
2. Open the actions of the integration and click **Delete**, then confirm. When it is the default integration of its kind, the message says so.

The settings of the integration are deleted with it. If it was the default email or SMS provider, another integration of its kind is used until you choose one.

## Integrations set up by your IT team

Your IT team can set up integrations in the site's configuration. They are listed with a **Configuration** badge, and you can open them with **View**, but you can't change, turn off or delete them here: ask your IT team. You can still make one the default integration of its kind with **Set as default**.

## Keep passwords in secrets

When the **Secrets** feature is on, passwords, tokens and connection strings of integrations can be kept in [secrets](../settings/secrets.md) instead of with the integration. **Tools → Security → Migrate Secrets** lists the ones that aren't yet, with the name of their integration, so you can move them in one go.

## Where else integrations appear

- [Email](../settings/email.md): set up an email integration, choose the default email provider, and send a test email.
- [SMS](../settings/sms.md): set up an SMS integration, choose the default SMS provider, and send a test SMS.
- [Import and export](import-and-export.md): the **All Integrations** step copies the integrations, with their settings, to another site.
