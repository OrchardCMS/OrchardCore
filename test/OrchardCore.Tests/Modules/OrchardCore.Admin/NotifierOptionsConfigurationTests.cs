using OrchardCore.Admin.Configuration;
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Entities;
using OrchardCore.Settings;

namespace OrchardCore.Tests.Modules.OrchardCore.Admin;

public class NotifierOptionsConfigurationTests
{
    [Fact]
    public void Configure_SiteSetting_WinsOverTheConfiguredValue()
    {
        var site = new SiteSettings();
        site.Put(new AdminSettings { SuccessNotificationDismissalMilliseconds = 10000 });

        var options = Configure(new NotifierOptions { SuccessDismissalMilliseconds = 5000 }, site);

        Assert.Equal(10000, options.SuccessDismissalMilliseconds);
    }

    [Fact]
    public void Configure_SiteSettingZero_TurnsOffAutoDismiss()
    {
        var site = new SiteSettings();
        site.Put(new AdminSettings { SuccessNotificationDismissalMilliseconds = 0 });

        var options = Configure(new NotifierOptions { SuccessDismissalMilliseconds = 5000 }, site);

        Assert.Equal(0, options.SuccessDismissalMilliseconds);
    }

    [Fact]
    public void Configure_SiteWithoutChoice_KeepsTheConfiguredValue()
    {
        var options = Configure(new NotifierOptions { SuccessDismissalMilliseconds = 5000 }, new SiteSettings());

        Assert.Equal(5000, options.SuccessDismissalMilliseconds);
    }

    private static NotifierOptions Configure(NotifierOptions options, ISite site)
    {
        var siteService = new Mock<ISiteService>();
        siteService.Setup(s => s.GetSiteSettingsAsync()).ReturnsAsync(site);

        new NotifierOptionsConfiguration(siteService.Object).Configure(options);

        return options;
    }
}
