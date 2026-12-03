---
title: SMS
description: Connect the site to a text message service (Twilio or Azure Communication Services) with an integration, choose the default provider, and send a test SMS.
technical_manual:
  - reference/modules/Sms/README.md
  - reference/modules/Integrations/README.md
  - reference/modules/Sms.Azure/README.md
---

# SMS

The site can send text messages (SMS), for example two-factor sign-in codes, notifications, and the **Send SMS** task of [workflows](../forms-and-automation/workflows.md). To send them, you connect the site to a text message service, Twilio or Azure Communication Services, with an [integration](../administration/integrations.md). You can add several SMS integrations, for example two Twilio accounts, and choose the one the site uses by default.

| | |
| --- | --- |
| **Menu** | **Tools → Integrations** (SMS services), **Settings → Communication → SMS** (default provider), **Tools → Testing → SMS Test** |
| **Permission** | *Manage integrations* to add SMS services, *Manage SMS Settings* to choose the default provider and send a test (the Administrator role has both by default) |
| **Feature** | **SMS** (`OrchardCore.Sms`). The **Twilio** and **Azure Communication Services SMS** services are turned on when you add their first integration. |

## Before you start

Get from your text message service:

- The phone number the site sends from. Phone numbers always include the country code, for example `+1` for the United States.
- For Twilio: the **Account SID** and the **Auth token** of your Twilio account.
- For Azure Communication Services: the connection string of the Azure resource.

## Add a Twilio integration

1. Open **Tools → Integrations** and click **Add integration**.
2. Under **SMS**, click **Add** under **Twilio**.
3. Type a **Name**, such as *Support line*.
4. Fill in the **Phone number**, the **Account SID** and the **Auth token**.
5. Click **Save**.

| Field | What it does |
| --- | --- |
| **Name** | Required. The name of the integration, shown in the list of providers. |
| **Enabled** | Clear it to stop using this account while keeping its settings. If it was the default provider, choose another one. |
| **Phone number** | Required. The Twilio number messages come from, with the country code, for example `+15555550100`. The site checks that it is a valid phone number. |
| **Account SID** | Required. The account identifier shown in your Twilio console. |
| **Auth token** | Required. The secret token shown in your Twilio console. It is stored encrypted and never shown again: leave it blank to keep the current one. You can keep it in a [secret](secrets.md) instead. |

If no default provider was chosen yet, the integration becomes the default provider.

## Add an Azure Communication Services integration

1. Open **Tools → Integrations** and click **Add integration**.
2. Under **SMS**, click **Add** under **Azure Communication Services SMS**.
3. Type a **Name**.
4. Type the **Phone Number** and paste the **Connection String**, or pick a [secret](secrets.md) that holds it.
5. Click **Save**.

| Field | What it does |
| --- | --- |
| **Name** | Required. The name of the integration, shown in the list of providers. |
| **Enabled** | Clear it to stop using this service while keeping its settings. |
| **Phone Number** | Required. The default number messages come from, with the country code. It must be a valid phone number. |
| **Connection String** | Required. The connection string from the Azure portal. It is stored encrypted and never shown again: leave it blank to keep the current one. |

If no default provider was chosen yet, the integration becomes the default provider.

## Keep a token or connection string in a secret

When the **Secrets** feature is on, **Auth token** and **Connection String** have a list that says where the value is kept: **User-specified value** (you type it and it is stored, encrypted, with the settings) or **Use a secret** (you pick a secret from the list; use the reload button or **New secret** to add one). See [Secrets](secrets.md).

## Choose the default provider

![The SMS settings](images/sms.webp)

1. Open **Settings → Communication → SMS**.
2. Pick the **Default SMS provider**.
3. Click **Save**.

The list shows the providers that are turned on:

| Provider in the list | What it is |
| --- | --- |
| The name of each SMS integration, such as **Twilio** or **Support line** | **Tools → Integrations**. |
| **DefaultAzure** | An Azure Communication Services account set up by your IT team in the site configuration, if they did so. |
| **Log** | Appears only on a developer's computer. It doesn't send anything: it writes the messages to the site's log, for testing. |

Until you pick one, the last provider in the list is used. The **Default SMS provider** is also shown with a **Default** badge on the **Integrations** page, where **Set as default** in the actions of another SMS integration changes it. If no provider is on, the tab says *No SMS providers are currently enabled.*, with a link to **Tools → Integrations**.

## Send a test SMS

![The SMS Test screen](images/sms-test.webp)

1. Open **Tools → Testing → SMS Test**.
2. Pick the **Provider**.
3. Type the **Phone Number** that receives the test, with the country code.
4. Click **Send**.

The site sends the message *This is a test SMS message.* to that number. When it works, you see *The test SMS message has been successfully sent.* When it fails, you see *The test SMS message failed to send.*: check the provider's settings and your account with the provider. If the number isn't valid, the screen says *Please provide a valid phone number.* If no provider is on, the screen says *No SMS providers are available. Enable at least one SMS provider feature.*

## Where else SMS is used

- The **Two-Factor SMS Method** feature sends sign-in codes by text message. See [Login and registration](../users/login-and-registration.md).
- [Notifications](../forms-and-automation/notifications.md): the **SMS Notifications** feature sends notifications to users by text message.
- [Workflow activities](../forms-and-automation/workflow-activities.md#messaging): the **Send SMS** task sends a message to a **Phone Number**, with an optional sender number and a **Body**, all with Liquid support.

## Video

This video sets up an SMS provider and sends a test message.

<!-- video:sms-settings -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/f_C50Hp40A8" title="SMS: Configure a Provider and Send a Test Message" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
