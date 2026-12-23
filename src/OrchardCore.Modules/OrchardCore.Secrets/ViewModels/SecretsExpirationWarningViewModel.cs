namespace OrchardCore.Secrets.ViewModels;

/// <summary>
/// The model of the <c>SecretsExpirationWarning</c> shape.
/// </summary>
public class SecretsExpirationWarningViewModel
{
    public int ExpiredCount { get; set; }

    /// <summary>
    /// The number of secrets that expire soon.
    /// </summary>
    public int ExpiringCount { get; set; }

    /// <summary>
    /// Whether to link to the list of secrets.
    /// </summary>
    public bool ShowReviewLink { get; set; }
}
