using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;
using OrchardCore.Secrets;
using OrchardCore.Secrets.Providers;
using OrchardCore.Secrets.ViewComponents;
using OrchardCore.Secrets.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.Secrets;

public class SelectSecretViewComponentTests
{
    [Fact]
    public async Task TypeFilter_MatchesDatabaseAndAzureTypeNames()
    {
        var component = CreateComponent(
            new SecretInfo { Name = "database", Store = "Database", Type = typeof(TextSecret).FullName },
            new SecretInfo { Name = "azure", Store = "AzureKeyVault", Type = nameof(TextSecret) },
            new SecretInfo { Name = "rsa", Store = "Database", Type = typeof(RsaKeySecret).FullName });

        var model = await InvokeAsync(component, "database", required: true);

        Assert.Equal(["database", "azure"], model.Secrets.Select(s => s.Value));
        Assert.True(model.Secrets[0].Selected);
    }

    [Fact]
    public async Task InvokeAsync_SelectedSecretMissing_KeepsItSelectedAsNotFound()
    {
        var component = CreateComponent(
            new SecretInfo { Name = "Other.ApiKey", Store = "Database", Type = typeof(TextSecret).FullName });

        var model = await InvokeAsync(component, "Demo.ApiKey", required: false);

        Assert.Equal(["", "Demo.ApiKey", "Other.ApiKey"], model.Secrets.Select(s => s.Value));
        Assert.Equal("Demo.ApiKey (not found)", model.Secrets[1].Text);
        Assert.Equal(["Demo.ApiKey"], model.Secrets.Where(s => s.Selected).Select(s => s.Value));
    }

    [Fact]
    public async Task InvokeAsync_SelectedSecretMissingAndRequired_KeepsItSelected()
    {
        var component = CreateComponent(
            new SecretInfo { Name = "Other.ApiKey", Store = "Database", Type = typeof(TextSecret).FullName });

        var model = await InvokeAsync(component, "Demo.ApiKey", required: true);

        Assert.Equal(["Demo.ApiKey", "Other.ApiKey"], model.Secrets.Select(s => s.Value));
        Assert.Equal(["Demo.ApiKey"], model.Secrets.Where(s => s.Selected).Select(s => s.Value));
    }

    [Fact]
    public async Task InvokeAsync_SelectedSecretInOtherCase_DoesNotAddNotFoundOption()
    {
        var component = CreateComponent(
            new SecretInfo { Name = "Demo.ApiKey", Store = "Database", Type = typeof(TextSecret).FullName });

        var model = await InvokeAsync(component, "demo.apikey", required: false);

        Assert.Equal(["", "Demo.ApiKey"], model.Secrets.Select(s => s.Value));
        Assert.True(model.Secrets[1].Selected);
    }

    private static SelectSecretViewComponent CreateComponent(params SecretInfo[] secretInfos)
    {
        var manager = new Mock<ISecretManager>();
        manager.Setup(m => m.GetSecretInfosAsync()).ReturnsAsync(secretInfos);

        var localizer = new Mock<IStringLocalizer<SelectSecretViewComponent>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        localizer.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format(key, args)));

        return new SelectSecretViewComponent(manager.Object,
            [new TextSecretTypeProvider(Mock.Of<IStringLocalizer<TextSecretTypeProvider>>())],
            localizer.Object)
        {
            ViewComponentContext = new ViewComponentContext
            {
                ViewContext = new ViewContext
                {
                    ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
                },
            },
        };
    }

    private static async Task<SelectSecretViewModel> InvokeAsync(SelectSecretViewComponent component, string selectedSecret, bool required)
    {
        var result = Assert.IsType<ViewViewComponentResult>(await component.InvokeAsync(selectedSecret, "id", "name", [nameof(TextSecret)], required));

        return Assert.IsType<SelectSecretViewModel>(result.ViewData.Model);
    }
}
