using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Email;
using OrchardCore.Email.Smtp.Services;

namespace OrchardCore.Tests.Email;

/// <summary>
/// An SMTP email provider sending email with the given options, as the provider of an SMTP integration does with the
/// settings of the integration.
/// </summary>
public sealed class TestSmtpEmailProvider : SmtpEmailProviderBase<SmtpOptions>
{
    public TestSmtpEmailProvider(
        IOptionsMonitor<SmtpOptions> optionsMonitor,
        IEmailAddressValidator emailAddressValidator,
        ILogger logger,
        IStringLocalizer stringLocalizer)
        : base(optionsMonitor, emailAddressValidator, logger, stringLocalizer)
    {
    }

    public override LocalizedString DisplayName
        => new("SMTP", "SMTP");
}
