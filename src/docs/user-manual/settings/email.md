---
title: Email
description: Connect the site to an email service (SMTP or Azure Communication Services) with an integration, choose the default provider, and send a test email.
technical_manual:
  - reference/modules/Email/README.md
  - reference/modules/Integrations/README.md
  - reference/modules/Email.Smtp/README.md
  - reference/modules/Email.Azure/README.md
---

# Email

The site sends email for many tasks: password reset links, registration confirmations, two-factor codes, notifications, and the **Send Email** task of [workflows](../forms-and-automation/workflows.md). Before any of this works, you connect the site to an email service with an [integration](../administration/integrations.md). Orchard Core can send through any mail server that speaks SMTP (such as your company mail server, SendGrid, Mailgun or Microsoft 365), or through Azure Communication Services. You can add several SMTP servers, for example one for password resets and one for newsletters, and choose the email integration the site uses by default.

| | |
| --- | --- |
| **Menu** | **Tools → Integrations** (email services and the default one), **Tools → Testing → Email Test** |
| **Permission** | *Manage integrations* to configure email services and choose the default one, *Manage Email Settings* to send a test (the Administrator role has both by default) |
| **Feature** | **Email** (`OrchardCore.Email`). The **SMTP** and **Azure Communication Services Email** services are turned on when you save their first integration. |

## Before you start

Get the connection details from whoever runs your email service:

- For SMTP: the server name, the port, the kind of encryption, and a user name and password if the server needs them.
- For Azure Communication Services: the connection string of the Azure resource, and a sender address the resource is allowed to use.
- In both cases: the address the site sends from, such as `no-reply@example.com`.

## Add an SMTP integration

SMTP can have several integrations, called instances: each one is a mail server.

1. Open **Tools → Integrations** and click **Configure Integrations**.
2. Under **Email**, click **Configure** under **SMTP**. The **SMTP Instances** page opens.
3. Click **Add Instance**.
4. Type a **Name**, such as *Company mail server*.
5. Type the **Sender email address**.
6. Leave **Delivery method** on **Network**, then fill in the **Network delivery** card (see the table below).
7. If the server needs a sign-in, check **Require credentials**, then type the **User name** and **Password**.
8. Click **Save**.

If the site has no default email integration yet, this one becomes the default. Send a test email to check the settings (see [Send a test email](#send-a-test-email)). To change it later, open **Tools → Integrations**, click **Manage** on the **SMTP** row, then click its name.

| Field | What it does |
| --- | --- |
| **Name** | Required. The name of the integration, shown in the list of providers. |
| **Enabled** | Clear it to stop using this server while keeping its settings. If it was the default provider, choose another one. |
| **Sender email address** | Required. The address emails come from, unless the email itself names another sender. It must be a valid email address. |
| **Delivery method** | **Network** sends the mail to a mail server; use it for a real site. **Specified pickup directory** writes each email as a file in a folder on the server instead of sending it, which helps when testing. |
| **Host name** | Required for **Network**. The mail server's name, for example `smtp.mailprovider.com`. |
| **Port number** | The mail server's port. The default is 25. Your provider tells you which port to use (often 587 or 465). |
| **Proxy host name** | Optional. A proxy server to connect through. |
| **Proxy port number** | Optional. The port of that proxy server. |
| **Auto Select Encryption method** | Lets the site pick the encryption from the port number. While it is checked, **Encryption method to use** can't be changed. |
| **Encryption method to use** | **None** (an insecure connection), **SSL/TLS** (a secure connection from the start), or **STARTTLS** (an insecure connection that is then upgraded to a secure one). |
| **Require credentials** | Check it when the mail server needs a sign-in. |
| **Use Windows authentication** | Shown under **Require credentials**. Signs in to the mail server with the identity the site runs under, instead of a user name and password. Your IT team tells you when to use it. |
| **User name** | The user name for the mail server. |
| **Password** | The password for the mail server. It is stored encrypted, and it is never shown again: leave it blank to keep the current one. You can also keep it in a [secret](secrets.md) (see below). |
| **Pickup directory location** | For **Specified pickup directory** only. The folder for the email files: `/` for the site's default folder, or a subfolder such as `/Outbound`. Your IT team sets the base folder; emails always stay inside it. |
| **Ignore Invalid SSL Certificate** | Sends email even when the mail server's security certificate isn't valid. Use it only for testing, never on a live site. |

## Add an Azure Communication Services integration

Azure Communication Services Email has a single integration.

1. Open **Tools → Integrations** and click **Configure Integrations**.
2. Under **Email**, click **Configure** under **Azure Communication Services Email**.
3. Type a **Name**.
4. Type the **Sender email address**.
5. Paste the **Connection String** of your Azure resource, or pick a [secret](secrets.md) that holds it.
6. Click **Save**.

| Field | What it does |
| --- | --- |
| **Name** | Required. The name of the integration, shown in the list of providers. |
| **Enabled** | Clear it to stop using this service while keeping its settings. |
| **Sender email address** | Required. The address emails come from. It must be a valid email address that your Azure resource is allowed to send from. |
| **Connection String** | Required the first time. The connection string from the Azure portal. It is stored encrypted and never shown again: leave it blank to keep the current one. |

If the site has no default email integration yet, this one becomes the default.

## Keep a password or connection string in a secret

When the **Secrets** feature is on, the **Password** of an SMTP integration and the **Connection String** of an Azure integration have a list above the box that says where the value is kept:

- **User-specified value**: you type the value, and it is stored, encrypted, with these settings.
- **Use a secret**: you pick a secret from the list. Click the reload button next to the list after you create one, or click **New secret** to create it in a new browser tab. The value stored with the settings is removed once you save with a secret selected.

Keeping credentials in secrets lets you change a password in one place, and lets your IT team keep them in a vault. See [Secrets](secrets.md).

## Choose the default provider

When more than one email integration is on, the site sends with the default one, shown with a **Default** badge on **Tools → Integrations**.

1. Open **Tools → Integrations**.
2. For **Azure Communication Services Email**, open the actions of its row and click **Set as Default**. For an SMTP server, click **Manage** on the **SMTP** row, then open the actions of the server and click **Set as Default**.

Only an enabled integration can be the default. Until you choose one, the first email integration you turned on is used. Mail servers set up by your IT team in the site configuration, such as **Simple Mail Transfer Protocol (Default SMTP)**, are used when the site has no email integration.

## Send a test email

![The Email Test screen](images/email-test.webp)

1. Open **Tools → Testing → Email Test**.
2. Pick the **Provider** to test. The default email integration is selected for you.
3. Fill in **To**, **Subject** and **Body**. The other fields are optional.
4. Click **Send**.

| Field | What it does |
| --- | --- |
| **Provider** | Required. The provider to send with. |
| **To** | Required. The address that receives the test. |
| **Sender** | Optional. Useful when the author of the email is different from the address that sends it. |
| **Cc**, **Bcc** | Optional. Copy and blind copy addresses. |
| **Reply To** | Optional. The address replies go to. |
| **Subject** | Required. The subject line. |
| **Body** | Required. The text of the email, sent as plain text. |

When it works, you see *Message sent successfully.* Otherwise the screen shows the provider's error, or *Unable to send the message using the selected provider.* In that case, check the settings with whoever runs your email service. If no provider is turned on, the screen says *No email providers are currently enabled. Please enable at least one email provider feature.*

## Where else email is used

- [Login and registration](../users/login-and-registration.md): password reset, email confirmation and changing an email address.
- The **Two-Factor Email Method** feature sends sign-in codes by email.
- [Notifications](../forms-and-automation/notifications.md): the **Email Notifications** feature sends notifications to users by email.
- [Workflow activities](../forms-and-automation/workflow-activities.md#messaging): the **Send Email** task.

!!! example "See it in practice"
    [Add a contact form](../use-cases/contact-form.md) walks through this step by step.

## Videos

This video sets up an SMTP provider and sends a test email.

<!-- video:email-smtp -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/OquGRm3GiMA" title="Email: Configure SMTP and Send a Test Email" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sends email through Azure Communication Services.

<!-- video:email-azure-communication-services -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FOt1wX2NPRI" title="Azure Communication Services Email" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
