namespace OrchardCore.DisplayManagement.Razor;

/// <summary>
/// Returned by the methods of a page that write their content to its output, such as
/// <see cref="RazorPage{TModel}.DisplayAsync(Shape)"/>, so that they can be used in a Razor expression.
/// </summary>
/// <remarks>
/// It isn't the content: use <see cref="RazorPage{TModel}.CaptureAsync(Shape)"/> to assign the content to a variable,
/// or to use it in the value of an attribute.
/// </remarks>
public readonly struct WrittenContent
{
    /// <summary>
    /// Always throws, as the content was already written.
    /// </summary>
    public override string ToString()
        => throw new InvalidOperationException(
            "The shape was written to the output of the page, so it can't be used as a value. Use 'CaptureAsync' instead of 'DisplayAsync' in the value of an attribute.");
}
