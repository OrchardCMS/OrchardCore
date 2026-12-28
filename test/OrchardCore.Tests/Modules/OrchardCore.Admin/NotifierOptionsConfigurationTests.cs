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
        site.Put(new AdminSettings { SuccessNotificationDismissalSeconds = 10 });

        var options = Configure(new NotifierOptions { SuccessDismissalSeconds = 5 }, site);

        Assert.Equal(10, options.SuccessDismissalSeconds);
    }

    [Fact]
    public void Configure_SiteSettingZero_TurnsOffAutoDismiss()
    {
        var site = new SiteSettings();
        site.Put(new AdminSettings { SuccessNotificationDismissalSeconds = 0 });

        var options = Configure(new NotifierOptions { SuccessDismissalSeconds = 5 }, site);

        Assert.Null(options.SuccessDismissalSeconds);
    }

    [Fact]
    public void Configure_SiteWithoutChoice_KeepsTheConfiguredValue()
    {
        var options = Configure(new NotifierOptions { SuccessDismissalSeconds = 5 }, new SiteSettings());

        Assert.Equal(5, options.SuccessDismissalSeconds);
    }

    private static NotifierOptions Configure(NotifierOptions options, ISite site)
    {
        var siteService = new Mock<ISiteService>();
        siteService.Setup(s => s.GetSiteSettingsAsync()).ReturnsAsync(site);

        new NotifierOptionsConfiguration(siteService.Object).Configure(options);

        return options;
    }
}
