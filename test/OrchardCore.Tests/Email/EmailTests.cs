using MimeKit;
using OrchardCore.Email;
using OrchardCore.Email.Smtp.Services;

namespace OrchardCore.Tests.Email;

public class EmailTests
{
    [Fact]
    public async Task SendEmail_Default_UsesDefaultSender()
    {
        // Arrange
        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
        };

        // Act
        var content = await SendEmailAsync(message, "Your Name <youraddress@host.com>");

        // Assert
        Assert.Contains("From: Your Name <youraddress@host.com>", content);
    }

    [Fact]
    public async Task SendEmail_CcHeader_Succeeds()
    {
        // Arrange
        var message = new MailMessage
        {
            Cc = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
        };

        // Act
        var content = await SendEmailAsync(message);

        // Assert
        Assert.Contains("Cc: info@oc.com", content);
    }

    [Fact]
    public async Task SendEmail_BccHeader_Succeeds()
    {
        // Arrange
        var message = new MailMessage
        {
            Bcc = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
        };

        // Act
        var content = await SendEmailAsync(message);

        // Assert
        Assert.Contains("Bcc: info@oc.com", content);
    }

    [Fact]
    public async Task SendEmail_DisplayName_Succeeds()
    {
        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
        };

        await SendEmailAsync(message, "Your Name <youraddress@host.com>");
    }

    [Fact]
    public async Task SendEmail_Default_UsesCustomSender()
    {
        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
            From = "My Name <youraddress@host.com>",
        };
        var content = await SendEmailAsync(message, "Your Name <youraddress@host.com>");

        Assert.Contains("From: My Name <youraddress@host.com>", content);
        Assert.Contains("Sender: Your Name <youraddress@host.com>", content);
    }

    [Fact]
    public async Task SendEmail_Default_UsesCustomAuthorAndSender()
    {
        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
            Sender = "Hisham Bin Ateya <hishamco_2007@hotmail.com>",
        };
        var content = await SendEmailAsync(message, "Sebastien Ros <sebastienros@gmail.com>");

        Assert.Contains("From: Sebastien Ros <sebastienros@gmail.com>", content);
        Assert.Contains("Sender: Hisham Bin Ateya <hishamco_2007@hotmail.com>", content);
    }

    [Fact]
    public async Task SendEmail_Default_UsesMultipleAuthors()
    {
        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
            From = "sebastienros@gmail.com,hishamco_2007@hotmail.com",
        };
        var content = await SendEmailAsync(message, "Hisham Bin Ateya <hishamco_2007@hotmail.com>");

        Assert.Contains("From: sebastienros@gmail.com, hishamco_2007@hotmail.com", content);
        Assert.Contains("Sender: Hisham Bin Ateya <hishamco_2007@hotmail.com>", content);
    }

    [Fact]
    public async Task SendEmail_Default_UsesReplyTo()
    {
        var message = new MailMessage
        {
            To = "Hisham Bin Ateya <hishamco_2007@hotmail.com>",
            Subject = "Test",
            TextBody = "Test Message",
            From = "Hisham Bin Ateya <hishamco_2007@hotmail.com>",
            ReplyTo = "Hisham Bin Ateya <hishamco_2007@yahoo.com>",
        };
        var content = await SendEmailAsync(message, "Your Name <youraddress@host.com>");

        Assert.Contains("From: Hisham Bin Ateya <hishamco_2007@hotmail.com>", content);
        Assert.Contains("Reply-To: Hisham Bin Ateya <hishamco_2007@yahoo.com>", content);
    }

    [Fact]
    public async Task ReplyTo_NotSet_HasAuthors()
    {
        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Test Message",
            From = "Sebastien Ros <sebastienros@gmail.com>",
        };
        var content = await SendEmailAsync(message, "Your Name <youraddress@host.com>");

        Assert.Contains("From: Sebastien Ros <sebastienros@gmail.com>", content);
        Assert.Contains("Reply-To: Sebastien Ros <sebastienros@gmail.com>", content);
    }

    [Theory]
    [InlineData("me <mailbox@domain.com>", "me", "mailbox@domain.com")]
    [InlineData("me<mailbox@domain.com>", "me", "mailbox@domain.com")]
    [InlineData("me     <mailbox@domain.com>", "me", "mailbox@domain.com")]
    [InlineData("<mailbox@domain.com>", "", "mailbox@domain.com")]
    [InlineData("mailbox@domain.com", "", "mailbox@domain.com")]
    [InlineData("(comment)mailbox(comment)@(comment)domain.com(me) ", "me", "mailbox@domain.com")]
    [InlineData("Sébastien <sébastien@domain.com>", "Sébastien", "sébastien@domain.com")]
    public void MailBoxAddress_Default_ParsesEmail(string text, string name, string address)
    {
        Assert.True(MailboxAddress.TryParse(text, out var mailboxAddress));
        Assert.Equal(name, mailboxAddress.Name);
        Assert.Equal(address, mailboxAddress.Address);
    }

    [Fact]
    public async Task SendEmail_OutToAndCcAndBccHeaders_ThrowsException()
    {
        // Arrange
        var message = new MailMessage
        {
            Subject = "Test",
            TextBody = "Test Message",
        };

        var options = new SmtpOptions
        {
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
        };

        var smtp = CreateSmtpService(options);

        // Act
        var result = await smtp.SendAsync(message, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Errors.Any());
    }

    [Fact]
    public async Task SendEmail_TextAndHtmlFormats_Succeeds()
    {
        // Arrange
        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Plain text Message",
            HtmlBody = "<p>HTML Message</p>",
        };

        // Act
        var content = await SendEmailAsync(message);

        // Assert
        Assert.Contains("Content-Type: text/plain; charset=utf-8", content);
        Assert.Contains("Plain text Message", content);
        Assert.Contains("Content-Type: text/html; charset=utf-8", content);
        Assert.Contains("<p>HTML Message</p>", content);
    }

    [Fact]
    public async Task SendEmail_Default_CreatesMissingPickupDirectory()
    {
        // Arrange
        var pickupDirectoryPath = Path.Combine(Directory.GetCurrentDirectory(), "Email", "Sites", "Blog1", "Emails");

        if (Directory.Exists(pickupDirectoryPath))
        {
            Directory.Delete(pickupDirectoryPath, recursive: true);
        }

        var message = new MailMessage
        {
            To = "info@oc.com",
            Subject = "Test",
            TextBody = "Plain text Message",
        };

        var options = new SmtpOptions
        {
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
            PickupDirectoryLocation = pickupDirectoryPath,
            IsEnabled = true,
        };

        var smtp = CreateSmtpService(options);

        // Act
        var result = await smtp.SendAsync(message, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.Succeeded);
        Assert.True(Directory.Exists(pickupDirectoryPath));
        Assert.NotNull(new DirectoryInfo(pickupDirectoryPath).GetFiles().FirstOrDefault());
    }

    private static async Task<string> SendEmailAsync(MailMessage message, string defaultSender = null)
    {
        var pickupDirectoryPath = Path.Combine(Directory.GetCurrentDirectory(), "Email");

        if (Directory.Exists(pickupDirectoryPath))
        {
            var directory = new DirectoryInfo(pickupDirectoryPath);
            directory.GetFiles().ToList().ForEach(f => f.Delete());
        }

        Directory.CreateDirectory(pickupDirectoryPath);

        var options = new SmtpOptions
        {
            DefaultSender = defaultSender,
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
            PickupDirectoryLocation = pickupDirectoryPath,
            IsEnabled = true,
        };
        var smtp = CreateSmtpService(options);

        var result = await smtp.SendAsync(message);

        Assert.True(result.Succeeded);

        var file = new DirectoryInfo(pickupDirectoryPath).GetFiles().FirstOrDefault();

        Assert.NotNull(file);

        var content = File.ReadAllText(file.FullName);

        return content;
    }

    private static TestSmtpEmailProvider CreateSmtpService(SmtpOptions smtpOptions)
    {
        var options = new Mock<IOptionsMonitor<SmtpOptions>>();
        options.Setup(o => o.CurrentValue)
            .Returns(smtpOptions);

        var logger = new Mock<ILogger<SmtpEmailProvider>>();
        var localizer = new Mock<IStringLocalizer<SmtpEmailProvider>>();
        var emailValidator = new Mock<IEmailAddressValidator>();

        emailValidator.Setup(x => x.Validate(It.IsAny<string>()))
            .Returns(true);

        var smtp = new TestSmtpEmailProvider(options.Object, emailValidator.Object, logger.Object, localizer.Object);

        return smtp;
    }
}
