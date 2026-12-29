using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement;
using OrchardCore.Environment.Shell;
using OrchardCore.Rules;
using OrchardCore.Rules.Models;
using OrchardCore.Rules.ViewModels;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Rules;

/// <summary>
/// The rule editor is rendered for a rule that isn't stored in the layers, with the route values of the module managing it.
/// </summary>
public class RuleEditorTests
{
    [Fact]
    public async Task RuleEditor_RuleStoredByAnotherModule_LinksToItsController()
    {
        using var context = new SiteContext { RecipeName = "SaaS" };
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = await featuresManager.GetAvailableFeaturesAsync();
            await featuresManager.EnableFeaturesAsync(features.Where(feature => feature.Id == "OrchardCore.Layers"), force: true);
        });

        // The first request builds the routes of the tenant.
        await context.Client.GetStringAsync("", TestContext.Current.CancellationToken);

        await context.UsingTenantScopeAsync(async scope =>
        {
            // The shapes generate their links with the endpoint routing of the request.
            scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext.SetEndpoint(new Endpoint(null, null, "Rule editor"));

            // Stands for the controller of the module, whose actions have the same names.
            var routeValues = new RouteValueDictionary
            {
                { "area", "OrchardCore.Layers" },
                { "controller", "LayerRule" },
                { "name", "Profile 1" },
            };

            var rule = new Rule
            {
                ConditionId = "rule",
                Conditions =
                [
                    new AllConditionGroup
                    {
                        ConditionId = "group",
                        Conditions = [new HomepageCondition { ConditionId = "homepage", Value = true }],
                    },
                ],
            };

            var editor = await RenderAsync(scope.ServiceProvider, new RuleEditorViewModel { Rule = rule, RouteValues = routeValues });

            Assert.EndsWith("/Admin/Layers/Rules/Order?name=Profile%201", editor.GetElementById("ruleOrderUrl").GetAttribute("data-url"));

            // The shape is rendered in the layout of the theme, which has links of its own.
            var links = editor.QuerySelectorAll("main a[href]").Select(link => link.GetAttribute("href")).ToArray();
            Assert.Equal(4, links.Length);
            Assert.All(links, link => Assert.Contains("name=Profile%201", link));
            Assert.Contains(links, link => link.Contains("/Rules/Edit?") && link.Contains("conditionId=homepage"));
            Assert.Contains(links, link => link.Contains("/Rules/Delete?") && link.Contains("conditionId=group"));

            // The buttons adding a condition to the rule and to its group.
            Assert.Equal(["rule", "group"], editor.QuerySelectorAll("[data-condition-group-id]").Select(button => button.GetAttribute("data-condition-group-id")));

            // The route values of the module are not changed by the shape.
            Assert.Equal(["area", "controller", "name"], routeValues.Keys);

            var modal = await RenderAsync(scope.ServiceProvider, new RuleConditionsModalViewModel { RouteValues = routeValues });

            // The dialog has the antiforgery token of the requests of the editor, as the page may have no form. The editor
            // doesn't, since it can be in a form that has one.
            Assert.Single(modal.QuerySelectorAll("input[name='__RequestVerificationToken']"));
            Assert.Empty(editor.QuerySelectorAll("input[name='__RequestVerificationToken']"));

            var targets = modal.QuerySelectorAll(".condition-thumbnail").Select(link => link.GetAttribute("data-target-url")).ToArray();

            Assert.Equal(scope.ServiceProvider.GetServices<IConditionFactory>().Count(), targets.Length);
            Assert.Contains(targets, target => target.EndsWith("/Admin/Layers/Rules/Create?name=Profile%201&type=UrlCondition"));
        });
    }

    private static async Task<AngleSharp.Html.Dom.IHtmlDocument> RenderAsync(IServiceProvider services, IShape shape)
    {
        var content = await services.GetRequiredService<IDisplayHelper>().ShapeExecuteAsync(shape);

        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);

        return new HtmlParser().ParseDocument(writer.ToString());
    }
}
