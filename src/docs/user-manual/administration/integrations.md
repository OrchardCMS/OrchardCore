---
title: Integrations
description: Connect the site to external services, such as an email, text message or captcha service, configure several mail servers, choose the default service of each kind, and turn them on and off.
technical_manual:
  - reference/modules/Integrations/README.md
---

# Integrations

An **integration** connects the site to an external service, for example an SMTP mail server that sends the site's email, a Twilio account that sends its text messages, or Google reCAPTCHA, which checks that visitors aren't robots. All of them are in one place, the **Integrations** page, grouped by kind: **Email**, **SMS**, **Captcha**, and the kinds other features add.

Most services have a single integration: you configure it once, and change it later. A few services can have several integrations, called instances: SMTP, for example, can have one mail server for password resets and another one for newsletters. Each integration can be turned off on its own, without losing its settings. A service that does several things, such as sending both email and text messages, is listed under each kind, and its integration works for all of them.

![The Integrations page, listing SMTP with two instances, Twilio with its Support SMS integration and Google reCAPTCHA, with their kind and state, the Default badges of the default email and SMS services, and the Type filter in the toolbar](images/integrations.webp)

| | |
| --- | --- |
| **Menu** | **Tools → Integrations** |
| **Permission** | *Manage integrations* (the Administrator role has it by default) |
| **Feature** | **Integrations** (`OrchardCore.Integrations`). It is turned on with the features that use integrations, such as **Email** and **SMS**. |

The **Integrations** page lists one row per service that has integrations. The row of a service with a single integration shows the name and state of the integration; the row of a service with instances, such as SMTP, shows how many it has. A **Default** badge marks the service whose integration is the default of its kind.

## Before you start

The **Configure Integrations** dialog only shows the services of the features that are turned on: turn on **Email** to connect an email service, and **SMS** to connect a text message service (see [Features](../getting-started/features.md#turn-features-on-or-off)). Captcha services are always listed. You don't need to turn on a feature for each service: opening the screen of a service changes nothing, and the site turns the service on when you save its first integration.

Get the connection details, such as server names, accounts, keys and passwords, from whoever runs the service.

## Add an integration

1. Open **Tools → Integrations** and click **Configure Integrations**.
2. Find the service in the list. Click a kind of service on the left, such as **Email** or **SMS**, to show only its services, or type in **Search providers** to filter them. **All** shows the services of every kind again. A service that already has integrations says **Configured**, or how many instances it has.
3. Click **Configure** under the service.
4. For a service with a single integration, its form opens: the form of the integration it already has, or a new one. For a service with instances, such as SMTP, the page of its instances opens: click **Add Instance**.
5. Type a **Name** for the integration. It is how you find it later.
6. Fill in the settings of the service. Each service has its own, described on its page: [Email](../settings/email.md), [SMS](../settings/sms.md) and [Security](../settings/security.md#protect-sign-in-and-forms-with-recaptcha).
7. Click **Save**.

![The Configure Integrations dialog, with the kinds of services on the left, and the email and SMS services grouped by kind, each with a Configure button and SMTP and Twilio marked as already configured](images/add-integration.webp)

The first email integration you turn on becomes the site's default email integration, and the first SMS integration its default SMS integration. If you save with a mistake, such as a phone number that isn't valid, fix it and save again: the passwords and tokens you typed are kept.

| Field | What it does |
| --- | --- |
| **Provider** | The service the integration connects to. It can't be changed. |
| **Name** | Required. A name that no other integration of the site has. |
| **Enabled** | Clear it to stop using the integration while keeping its settings. |

## Manage the instances of a service

A service that can have several integrations, such as SMTP, has a page listing them, its **Instances** page.

1. Open **Tools → Integrations**.
2. Click **Manage** on the row of the service, or click its name.

![The SMTP Instances page, listing the Primary SMTP instance, enabled and the default one, and the disabled Newsletter SMTP instance, with Add Instance in the toolbar](images/smtp-instances.webp)

On this page, **Add Instance** adds an integration, and the actions of each instance are **Edit**, **Set as Default**, **Disable** (or **Enable**) and **Delete**. To turn several instances on or off at once, or to delete them, tick them, then choose **Enable**, **Disable** or **Delete** in the bulk actions list.

## Find an integration

1. Open **Tools → Integrations**.
2. Type part of the name of a service, or of one of its integrations, in **Search**, or choose a kind of service, such as **Email** or **SMS**, in the **Type** list of the toolbar. **All types** lists every service again.

The **Type** list also filters the integrations set up by your IT team.

## Change an integration

1. Open **Tools → Integrations**.
2. Click **Configure** on the row of the service. For a service with instances, click **Manage**, then the name of the instance, or **Edit**.
3. Change the settings.
4. Click **Save**.

![The editor of the Primary SMTP instance, with its name and enabled state in the General card, the sender in the Sender card and the server settings in the Network delivery card](images/smtp-integration.webp)

Changes apply right away, without restarting the site.

## Turn an integration on or off

1. Open **Tools → Integrations**. For a service with instances, click **Manage** on its row.
2. Open the actions of the integration and click **Disable** (or **Enable**).
3. When you disable it, click **Yes** to confirm. When it is the default integration of its kind, the message says so.

A turned-off integration isn't used to send anything. If it was the default email or SMS integration, another integration of its kind is used until you choose one.

## Choose the default integration

Each kind of service that needs one, such as **Email** and **SMS**, has a default integration, used when nothing else selects one. The **Integrations** page shows it with a **Default** badge, on the row of its service and on its instance.

1. Open **Tools → Integrations**.
2. For a service with a single integration, open the actions of its row and click **Set as Default**. For a service with instances, click **Manage** on its row, then open the actions of the instance and click **Set as Default**.

The default is chosen among every integration of the kind, whatever its service. An integration of a service of several kinds can be the default of each kind separately: its actions show **Set as Default for Email**, **Set as Default for SMS**, and its badges say which kinds it is the default of. Only an enabled integration can be the default.

## When an integration says Provider off

An integration with a **Provider off** badge isn't used, whatever its state: the feature of its kind of service, such as **Email** or **SMS**, was turned off. Turn the feature on again in **Tools → Features**: the services of its enabled integrations are turned back on with it. A service whose kind isn't available at all says **Unavailable**, and the editor of its integration says so.

## Delete an integration

1. Open **Tools → Integrations**. For a service with instances, click **Manage** on its row.
2. Open the actions of the integration and click **Delete**, then confirm. When it is the default integration of its kind, the message says so.

The settings of the integration are deleted with it. If it was the default email or SMS integration, another integration of its kind is used until you choose one.

## Integrations set up by your IT team

Your IT team can set up integrations in the site's configuration. They are listed with a **Configuration** badge, and you can open them with **View**, but you can't change, turn off or delete them here: ask your IT team. You can still make one the default integration of its kind with **Set as Default**. A service with a single integration set up this way can't get another one from the admin.

## Keep passwords in secrets

When the **Secrets** feature is on, passwords, tokens, keys and connection strings of integrations can be kept in [secrets](../settings/secrets.md) instead of with the integration. **Tools → Security → Migrate Secrets** lists the ones that aren't yet, with the name of their integration, so you can move them in one go.

## Where else integrations appear

- [Email](../settings/email.md): set up an email integration and send a test email.
- [SMS](../settings/sms.md): set up an SMS integration and send a test SMS.
- [Security](../settings/security.md#protect-sign-in-and-forms-with-recaptcha): set up the Google reCAPTCHA integration.
- [Import and export](import-and-export.md): the **All Integrations** step copies the integrations, with their settings, to another site.
