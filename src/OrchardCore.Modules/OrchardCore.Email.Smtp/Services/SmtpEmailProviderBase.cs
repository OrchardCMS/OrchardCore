using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using MailKit;
using MailKit.Net.Proxy;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using OrchardCore.Infrastructure;

namespace OrchardCore.Email.Smtp.Services;

public abstract class SmtpEmailProviderBase<TOptions> : IEmailProvider
    where TOptions : SmtpOptions
{
    private const string EmailExtension = ".eml";

    private readonly IOptionsMonitor<TOptions> _optionsMonitor;
    private readonly IEmailAddressValidator _emailAddressValidator;
    private readonly ILogger _logger;

    protected readonly IStringLocalizer S;

    public SmtpEmailProviderBase(
        IOptionsMonitor<TOptions> optionsMonitor,
        IEmailAddressValidator emailAddressValidator,
        ILogger logger,
        IStringLocalizer stringLocalizer)
        : this(emailAddressValidator, logger, stringLocalizer)
    {
        _optionsMonitor = optionsMonitor;
    }

    /// <summary>
    /// Initializes a provider whose options are returned by <see cref="GetOptionsAsync"/>, which must be overridden.
    /// </summary>
    protected SmtpEmailProviderBase(
        IEmailAddressValidator emailAddressValidator,
        ILogger logger,
        IStringLocalizer stringLocalizer)
    {
        _emailAddressValidator = emailAddressValidator;
        _logger = logger;
        S = stringLocalizer;
    }

    public abstract LocalizedString DisplayName { get; }

    /// <summary>
    /// Gets the options to send an email with. By default, the current value of the options monitor.
    /// </summary>
    protected virtual ValueTask<TOptions> GetOptionsAsync()
    {
        if (_optionsMonitor is null)
        {
            throw new InvalidOperationException($"'{nameof(GetOptionsAsync)}' must be overridden when no options monitor is provided.");
        }

        return ValueTask.FromResult(_optionsMonitor.CurrentValue);
    }

    /// <summary>
    /// Sends the specified email message by using the configured SMTP delivery method.
    /// </summary>
    /// <param name="message">The email message to send.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Result"/> describing whether the email was sent successfully.</returns>
    public virtual async Task<Result> SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var options = await GetOptionsAsync();

        if (options is null || !options.IsEnabled)
        {
            return Result.Failed(S["The SMTP email provider is disabled."]);
        }

        var senderAddress = string.IsNullOrWhiteSpace(message.From)
            ? options.DefaultSender
            : message.From;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Attempting to send email to {Email}.", message.To);
        }

        // Set the MailMessage.From, to avoid the confusion between DefaultSender (Author) and submitter (Sender).
        if (!string.IsNullOrWhiteSpace(senderAddress))
        {
            if (!_emailAddressValidator.Validate(senderAddress))
            {
                return Result.Failed(new ResultError
                {
                    Key = nameof(message.From),
                    Message = S["Invalid email address for the sender: '{0}'.", senderAddress],
                });
            }

            message.From = senderAddress;
        }

        var mimeMessage = GetMimeMessage(message, options);

        try
        {
            if (options.DeliveryMethod == SmtpDeliveryMethod.Network)
            {
                var response = await SendOnlineMessageAsync(mimeMessage, options);

                return Result.Success(response);
            }

            if (options.DeliveryMethod == SmtpDeliveryMethod.SpecifiedPickupDirectory)
            {
                await SendOfflineMessageAsync(mimeMessage, options.PickupDirectoryLocation);

                return Result.Success();
            }

            throw new NotSupportedException($"The '{options.DeliveryMethod}' delivery method is not supported.");
        }
        catch (Exception ex)
        {
            return Result.Failed(S["An error occurred while sending an email: '{0}'", ex.Message]);
        }
    }

    private static MimeMessage GetMimeMessage(MailMessage message, TOptions options)
    {
        var mimeMessage = new MimeMessage();
        var submitterAddress = string.IsNullOrWhiteSpace(message.Sender)
            ? options.DefaultSender
            : message.Sender;

        if (!string.IsNullOrEmpty(submitterAddress))
        {
            mimeMessage.Sender = MailboxAddress.Parse(submitterAddress);
        }

        mimeMessage.From.AddRange(message.GetSender().Select(MailboxAddress.Parse));

        var recipients = message.GetRecipients();
        mimeMessage.To.AddRange(recipients.To.Select(MailboxAddress.Parse));
        mimeMessage.Cc.AddRange(recipients.Cc.Select(MailboxAddress.Parse));
        mimeMessage.Bcc.AddRange(recipients.Bcc.Select(MailboxAddress.Parse));

        mimeMessage.ReplyTo.AddRange(message.GetReplyTo().Select(MailboxAddress.Parse));

        mimeMessage.Subject = message.Subject;

        var body = new BodyBuilder
        {
            TextBody = message.TextBody,
            HtmlBody = message.HtmlBody,
        };

        foreach (var attachment in message.Attachments)
        {
            // Stream must not be null, otherwise it would try to get the filesystem path
            if (attachment.Stream != null)
            {
                body.Attachments.Add(attachment.Filename, attachment.Stream);
            }
        }

        mimeMessage.Body = body.ToMessageBody();

        return mimeMessage;
    }

    private async Task<string> SendOnlineMessageAsync(MimeMessage message, TOptions options)
    {
        var secureSocketOptions = SecureSocketOptions.Auto;

        if (!options.AutoSelectEncryption)
        {
            secureSocketOptions = options.EncryptionMethod switch
            {
                SmtpEncryptionMethod.None => SecureSocketOptions.None,
                SmtpEncryptionMethod.SslTls => SecureSocketOptions.SslOnConnect,
                SmtpEncryptionMethod.StartTls => SecureSocketOptions.StartTls,
                _ => SecureSocketOptions.Auto,
            };
        }

        using var client = new SmtpClient();

        client.ServerCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors)
            => CertificateValidationCallback(certificate, chain, sslPolicyErrors, options.IgnoreInvalidSslCertificate);

        await client.ConnectAsync(options.Host, options.Port, secureSocketOptions);

        if (options.RequireCredentials)
        {
            if (options.UseDefaultCredentials)
            {
                // There's no notion of 'UseDefaultCredentials' in MailKit, so empty credentials is passed in.
                await client.AuthenticateAsync(string.Empty, string.Empty);
            }
            else if (!string.IsNullOrWhiteSpace(options.UserName))
            {
                await client.AuthenticateAsync(options.UserName, options.Password);
            }
        }

        if (!string.IsNullOrEmpty(options.ProxyHost))
        {
            client.ProxyClient = new Socks5Client(options.ProxyHost, options.ProxyPort);
        }

        var response = await client.SendAsync(new SendRequest(message));

        await client.DisconnectAsync(true);

        return response.ResponseText;
    }

    private static Task SendOfflineMessageAsync(MimeMessage message, string pickupDirectory)
    {
        Directory.CreateDirectory(pickupDirectory);

        var mailPath = Path.Combine(pickupDirectory, Guid.NewGuid().ToString() + EmailExtension);

        return message.WriteToAsync(mailPath, CancellationToken.None);
    }

    private bool CertificateValidationCallback(X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors, bool ignoreInvalidSslCertificate)
    {
        if (sslPolicyErrors == SslPolicyErrors.None)
        {
            return true;
        }

        const string logErrorMessage = "SMTP Server's certificate {CertificateSubject} issued by {CertificateIssuer} " +
                               "with thumbprint {CertificateThumbprint} and expiration date {CertificateExpirationDate} " +
                               "is considered invalid with {SslPolicyErrors} policy errors";

        _logger.LogError(logErrorMessage,
            certificate.Subject,
            certificate.Issuer,
            certificate.GetCertHashString(),
            certificate.GetExpirationDateString(),
            sslPolicyErrors);

        if (sslPolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors) && chain?.ChainStatus != null)
        {
            foreach (var chainStatus in chain.ChainStatus)
            {
                _logger.LogError("Status: {Status} - {StatusInformation}", chainStatus.Status, chainStatus.StatusInformation);
            }
        }

        return ignoreInvalidSslCertificate;
    }
}
