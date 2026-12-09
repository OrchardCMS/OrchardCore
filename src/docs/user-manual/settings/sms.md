---
title: SMS
description: Connect the site to a text message service (Twilio or Azure Communication Services) with an integration, choose the default provider, and send a test SMS.
technical_manual:
  - reference/modules/Sms/README.md
  - reference/modules/Integrations/README.md
  - reference/modules/Sms.Azure/README.md
---

# SMS

The site can send text messages (SMS), for example two-factor sign-in codes, notifications, and the **Send SMS** task of [workflows](../forms-and-automation/workflows.md). To send them, you connect the site to a text message service, Twilio or Azure Communication Services, with an [integration](../administration/integrations.md). Each service has one integration, and when both are set up you choose the one the site uses by default.

| | |
| --- | --- |
| **Menu** | **Tools → Integrations** (SMS services and the default one), **Tools → Testing → SMS Test** |
| **Permission** | *Manage integrations* to configure SMS services and choose the default one, *Manage SMS Settings* to send a test (the Administrator role has both by default) |
| **Feature** | **SMS** (`OrchardCore.Sms`). The **Twilio** and **Azure Communication Services SMS** services are turned on when you save their first integration. |

## Before you start

Get from your text message service:

- The phone number the site sends from. Phone numbers always include the country code, for example `+1` for the United States.
- For Twilio: the **Account SID** and the **Auth token** of your Twilio account.
- For Azure Communication Services: the connection string of the Azure resource.

## Add a Twilio integration

1. Open **Tools → Integrations** and click **Configure Integrations**.
2. Under **SMS**, click **Configure** under **Twilio**.
3. Type a **Name**, such as *Support line*.
4. Fill in the **Phone number**, the **Account SID** and the **Auth token**.
5. Click **Save**.

| Field | What it does |
| --- | --- |
| **Name** | Required. The name of the integration, shown in the list of providers. |
| **Enabled** | Clear it to stop using this account while keeping its settings. If it was the default integration, choose another one. |
| **Phone number** | Required. The Twilio number messages come from, with the country code, for example `+15555550100`. The site checks that it is a valid phone number. |
| **Account SID** | Required. The account identifier shown in your Twilio console. |
| **Auth token** | Required. The secret token shown in your Twilio console. It is stored encrypted and never shown again: leave it blank to keep the current one. You can keep it in a [secret](secrets.md) instead. |

If the site has no default SMS integration yet, this one becomes the default.

## Add an Azure Communication Services integration

1. Open **Tools → Integrations** and click **Configure Integrations**.
2. Under **SMS**, click **Configure** under **Azure Communication Services SMS**.
3. Type a **Name**.
4. Type the **Phone Number** and paste the **Connection String**, or pick a [secret](secrets.md) that holds it.
5. Click **Save**.

| Field | What it does |
| --- | --- |
| **Name** | Required. The name of the integration, shown in the list of providers. |
| **Enabled** | Clear it to stop using this service while keeping its settings. |
| **Phone Number** | Required. The default number messages come from, with the country code. It must be a valid phone number. |
| **Connection String** | Required. The connection string from the Azure portal. It is stored encrypted and never shown again: leave it blank to keep the current one. |

If the site has no default SMS integration yet, this one becomes the default.

## Keep a token or connection string in a secret

When the **Secrets** feature is on, **Auth token** and **Connection String** have a list that says where the value is kept: **User-specified value** (you type it and it is stored, encrypted, with the settings) or **Use a secret** (you pick a secret from the list; use the reload button or **New secret** to add one). See [Secrets](secrets.md).

## Choose the default provider

When more than one SMS integration is on, the site sends with the default one, shown with a **Default** badge on **Tools → Integrations**.

1. Open **Tools → Integrations**.
2. Open the actions of the row of the service and click **Set as Default**.

Only an enabled integration can be the default. Until you choose one, the first SMS integration you turned on is used. An Azure Communication Services account set up by your IT team in the site configuration (**DefaultAzure**) and, on a developer's computer, the **Log** provider, which writes the messages to the site's log instead of sending them, are used when the site has no SMS integration.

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
