namespace OrchardCore.Email.Services;

public class EmailProviderTypeOptions
{
    public Type Type { get; }

    public EmailProviderTypeOptions(Type type)
    {
        if (!typeof(IEmailProvider).IsAssignableFrom(type))
        {
            throw new ArgumentException($"The type must implement the '{nameof(IEmailProvider)}' interface.");
        }

        Type = type;
    }

    public bool IsEnabled { get; set; }

    /// <summary>
    /// Gets or sets a function creating the provider, used instead of creating an instance of <see cref="Type"/>
    /// when the provider needs arguments, such as the integration it sends the email with.
    /// </summary>
    public Func<IServiceProvider, IEmailProvider> Factory { get; set; }
}
