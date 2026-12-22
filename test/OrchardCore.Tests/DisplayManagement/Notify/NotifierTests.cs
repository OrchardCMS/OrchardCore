using System.Text.Json;
using OrchardCore.DisplayManagement.Notify;

namespace OrchardCore.Tests.DisplayManagement.Notify;

public class NotifierTests
{
    [Fact]
    public async Task AddAsync_WithArguments_LogsTheMessageWithoutThem()
    {
        var logger = new Mock<ILogger<Notifier>>();
        logger.Setup(x => x.IsEnabled(LogLevel.Information)).Returns(true);

        await new Notifier(logger.Object).SuccessAsync(new LocalizedHtmlString("Sent to {0}.", "Sent to {0}.", false, "user@example.com"));

        var state = Assert.Single(logger.Invocations, invocation => invocation.Method.Name == nameof(ILogger.Log)).Arguments[2].ToString();
        Assert.Contains("Sent to {0}.", state);
        Assert.DoesNotContain("user@example.com", state);
    }

    [Fact]
    public async Task SuccessAsync_OutMilliseconds_DoesNotAutoDismissByDefault()
    {
        var notifier = new Notifier(NullLogger<Notifier>.Instance);

        await notifier.SuccessAsync(new LocalizedHtmlString("Saved", "Saved"));

        var entry = Assert.Single(notifier.List());
        Assert.Equal(NotifyType.Success, entry.Type);
        Assert.Null(entry.DismissalMilliseconds);
    }

    [Fact]
    public async Task SuccessAsync_OutMilliseconds_UsesConfiguredDefault()
    {
        var notifier = CreateNotifier(new NotifierOptions { SuccessDismissalSeconds = 8 });

        await notifier.SuccessAsync(new LocalizedHtmlString("Saved", "Saved"));

        var entry = Assert.Single(notifier.List());
        Assert.Equal(8000, entry.DismissalMilliseconds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task SuccessAsync_OutMilliseconds_NullOrZeroConfigured_DoesNotAutoDismiss(int? configured)
    {
        var notifier = CreateNotifier(new NotifierOptions { SuccessDismissalSeconds = configured });

        await notifier.SuccessAsync(new LocalizedHtmlString("Saved", "Saved"));

        var entry = Assert.Single(notifier.List());
        Assert.Null(entry.DismissalMilliseconds);
    }

    [Fact]
    public async Task SuccessAsync_Milliseconds_WinsOverConfiguredDefault()
    {
        var notifier = CreateNotifier(new NotifierOptions { SuccessDismissalSeconds = 8 });

        await notifier.SuccessAsync(new LocalizedHtmlString("Saved", "Saved"), 3000);

        var entry = Assert.Single(notifier.List());
        Assert.Equal(3000, entry.DismissalMilliseconds);
    }

    [Fact]
    public async Task ErrorAsync_OutMilliseconds_IgnoresConfiguredSuccessDefault()
    {
        var notifier = CreateNotifier(new NotifierOptions { SuccessDismissalSeconds = 8 });

        await notifier.ErrorAsync(new LocalizedHtmlString("Problem", "Problem"));

        var entry = Assert.Single(notifier.List());
        Assert.Null(entry.DismissalMilliseconds);
    }

    [Fact]
    public async Task ErrorAsync_OutMilliseconds_DoesNotSetMilliseconds()
    {
        var notifier = new Notifier(NullLogger<Notifier>.Instance);

        await notifier.ErrorAsync(new LocalizedHtmlString("Problem", "Problem"));

        var entry = Assert.Single(notifier.List());
        Assert.Equal(NotifyType.Error, entry.Type);
        Assert.Null(entry.DismissalMilliseconds);
    }

    [Fact]
    public async Task SuccessAsync_Milliseconds_SetsMillisecondsOnNotifyEntry()
    {
        var notifier = new Notifier(NullLogger<Notifier>.Instance);

        await notifier.SuccessAsync(new LocalizedHtmlString("Saved", "Saved"), 3000);

        var entry = Assert.Single(notifier.List());
        Assert.Equal(NotifyType.Success, entry.Type);
        Assert.Equal(3000, entry.DismissalMilliseconds);
    }

    [Fact]
    public void NotifyEntryConverter_Default_RoundTripsMilliseconds()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new NotifyEntryConverter(HtmlEncoder.Default));

        var entry = new NotifyEntry
        {
            Type = NotifyType.Warning,
            Message = new HtmlString("<strong>Heads up</strong>"),
            DismissalMilliseconds = 3000,
        };

        var json = JsonSerializer.Serialize(entry, options);
        var result = JsonSerializer.Deserialize<NotifyEntry>(json, options);

        Assert.Contains(@"""DismissalMilliseconds"":3000", json);
        Assert.NotNull(result);
        Assert.Equal(NotifyType.Warning, result.Type);
        Assert.Equal(3000, result.DismissalMilliseconds);
        Assert.Equal("<strong>Heads up</strong>", result.ToHtmlString(HtmlEncoder.Default));
    }

    private static Notifier CreateNotifier(NotifierOptions options)
    {
        var monitor = new Mock<IOptionsMonitor<NotifierOptions>>();
        monitor.Setup(m => m.CurrentValue).Returns(options);

        return new Notifier(NullLogger<Notifier>.Instance, monitor.Object);
    }
}
