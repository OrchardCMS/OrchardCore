namespace OrchardCore.DisplayManagement.ViewModels;

/// <summary>
/// The model of the <c>DateTime</c> shape, that renders a date in the time zone of the user.
/// </summary>
public class DateTimeViewModel
{
    /// <summary>
    /// The date, or <see langword="null"/> for the current one.
    /// </summary>
    public DateTime? Utc { get; set; }

    /// <summary>
    /// The format of the date, or <see langword="null"/> for the default one.
    /// </summary>
    public string Format { get; set; }
}

/// <summary>
/// The model of the <c>TimeSpan</c> shape, that renders how long ago a date was.
/// </summary>
public class TimeSpanViewModel
{
    /// <summary>
    /// The date, or <see langword="null"/> for the current one.
    /// </summary>
    public DateTime? Utc { get; set; }

    /// <summary>
    /// The date it is compared to, or <see langword="null"/> for the current one.
    /// </summary>
    public DateTime? Origin { get; set; }
}

/// <summary>
/// The model of the <c>Duration</c> shape, that renders a duration.
/// </summary>
public class DurationViewModel
{
    /// <summary>
    /// The duration.
    /// </summary>
    public TimeSpan? TimeSpan { get; set; }
}
