using Microsoft.Extensions.Configuration;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell.Configuration;

namespace OrchardCore.Tests.DisplayManagement.Notify;

public class NotifierOptionsSetupTests
{
    [Fact]
    public void Configure_BindsTheNotifierSection()
    {
        var options = Configure(new Dictionary<string, string>
        {
            ["Notifier:SuccessDismissalMilliseconds"] = "8000",
        });

        Assert.Equal(8000, options.SuccessDismissalMilliseconds);
    }

    [Fact]
    public void Configure_WithoutNotifierSection_LeavesTheDelayNull()
    {
        var options = Configure([]);

        Assert.Null(options.SuccessDismissalMilliseconds);
    }

    private static NotifierOptions Configure(Dictionary<string, string> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var options = new NotifierOptions();

        new NotifierOptionsSetup(new ShellConfiguration(configuration)).Configure(options);

        return options;
    }
}
