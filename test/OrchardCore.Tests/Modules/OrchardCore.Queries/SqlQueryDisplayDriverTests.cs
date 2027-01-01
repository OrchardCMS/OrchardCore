using System.Linq.Expressions;
using Fluid;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Queries;
using OrchardCore.Queries.Sql;
using OrchardCore.Queries.Sql.Drivers;
using OrchardCore.Queries.Sql.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.Queries;

public class SqlQueryDisplayDriverTests
{
    [Fact]
    public async Task Update_LocalizedWarningWithHtml_EncodesWarning()
    {
        // Arrange
        var localizer = new Mock<IStringLocalizer<SqlQueryDisplayDriver>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns<string>(name => new LocalizedString(name, "<b>Unsafe '{{ ... }}'</b>"));

        var updater = new Mock<IUpdateModel>();
        updater.SetupGet(u => u.ModelState).Returns(new ModelStateDictionary());
        updater.Setup(u => u.TryUpdateModelAsync(
            It.IsAny<SqlQueryViewModel>(),
            It.IsAny<string>(),
            It.IsAny<Expression<Func<SqlQueryViewModel, object>>[]>()))
            .Callback<SqlQueryViewModel, string, Expression<Func<SqlQueryViewModel, object>>[]>(
                (model, _, _) => model.Query = "select * from ContentItemIndex where ContentType = '{{ type }}'")
            .ReturnsAsync(true);

        LocalizedHtmlString warning = null;
        var notifier = new Mock<INotifier>();
        notifier.Setup(n => n.AddAsync(NotifyType.Warning, It.IsAny<LocalizedHtmlString>()))
            .Callback<NotifyType, LocalizedHtmlString>((_, message) => warning = message);

        var driver = new SqlQueryDisplayDriver(
            notifier.Object,
            new SqlLiquidOutputExpressionDetector(new FluidParser()),
            localizer.Object);

        // Act
        await driver.UpdateAsync(
            new Query { Source = SqlQuerySource.SourceName },
            new UpdateEditorContext(null, null, false, string.Empty, null, null, updater.Object));

        // Assert
        Assert.NotNull(warning);

        using var writer = new StringWriter();
        warning.WriteTo(writer, HtmlEncoder.Default);

        Assert.Equal("&lt;b&gt;Unsafe &#x27;{{ ... }}&#x27;&lt;/b&gt;", writer.ToString());
    }
}
