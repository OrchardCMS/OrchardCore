using System.Text.Unicode;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.ViewModels;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;

namespace OrchardCore.Tests.DisplayManagement;

public class GroupShapesTests
{
    private static readonly HtmlEncoder s_encoder = HtmlEncoder.Create(UnicodeRanges.All);

    private static readonly LocalizationSource s_siteTab = LocalizationSource.Create<SiteSources>("Site");
    private static readonly LocalizationSource s_otherSiteTab = LocalizationSource.Create<OtherSiteSources>("Site");
    private static readonly LocalizationSource s_serverCard = LocalizationSource.Create<SiteSources>("Server");

    private static readonly Dictionary<LocalizationSource, string> s_greek = new()
    {
        [s_siteTab] = "Ιστότοπος",
        [s_otherSiteTab] = "Τοποθεσία",
        [s_serverCard] = "Διακομιστής",
        [CommonLocalizationSources.Content] = "Περιεχόμενο",
    };

    [Fact]
    public void AdminTabs_TabNamedBySource_ShowsItsTranslationAndKeepsTheTabId()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), NullDataLocalizer.Instance);

        var html = RenderTabs(groupShapes, "Site", PlacedIn(tab: new GroupingMetadata(s_siteTab)));

        Assert.Contains(">Ιστότοπος</a>", html);
        Assert.Contains("href=\"#tab-site-test-id\"", html);
        Assert.Contains("aria-controls=\"tab-site-test-id\"", html);
    }

    [Fact]
    public void AdminTabs_TabSourceResolvedWhenRendered_ShowsTheTranslationOfTheCurrentCulture()
    {
        // The placement keeps the untranslated source, so the same shape is shown in the culture of each request.
        var shape = PlacedIn(tab: new GroupingMetadata(s_siteTab));
        var french = new Dictionary<LocalizationSource, string> { [s_siteTab] = "Site web" };

        var greekHtml = RenderTabs(new GroupShapes(new TestLocalizerFactory(s_greek), NullDataLocalizer.Instance), "Site", shape);
        var frenchHtml = RenderTabs(new GroupShapes(new TestLocalizerFactory(french), NullDataLocalizer.Instance), "Site", shape);

        Assert.Contains(">Ιστότοπος</a>", greekHtml);
        Assert.Contains(">Site web</a>", frenchHtml);
    }

    [Fact]
    public void AdminTabs_TabNamedByAString_ShowsTheNameUntranslated()
    {
        // A driver name isn't data: a data translation of the same name doesn't apply to it.
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), new TestDataLocalizer(new() { ["Site"] = "Δεδομένα" }));

        var html = RenderTabs(groupShapes, "Site", PlacedIn(tab: "Site"));

        Assert.Contains(">Site</a>", html);
        Assert.Contains("href=\"#tab-site-test-id\"", html);
    }

    [Fact]
    public void AdminTabs_DataOwnedMemberWithADataTranslation_OverridesTheSource()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), new TestDataLocalizer(new() { ["Site"] = "Δεδομένα" }));

        var html = RenderTabs(groupShapes, "Site",
            PlacedIn(tab: new GroupingMetadata(s_siteTab)),
            PlacedIn(tab: new GroupingMetadata("Site").AsDataOwned()));

        Assert.Contains(">Δεδομένα</a>", html);
        Assert.Contains("href=\"#tab-site-test-id\"", html);
    }

    [Fact]
    public void AdminTabs_DataOwnedMemberWithoutADataTranslation_ShowsTheSourceTranslation()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), new TestDataLocalizer(new()));

        var html = RenderTabs(groupShapes, "Site",
            PlacedIn(tab: new GroupingMetadata("Site").AsDataOwned()),
            PlacedIn(tab: new GroupingMetadata(s_siteTab)));

        Assert.Contains(">Ιστότοπος</a>", html);
    }

    [Fact]
    public void AdminTabs_DataOwnedTabWithDataLocalizationDisabled_ShowsTheName()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), NullDataLocalizer.Instance);

        var html = RenderTabs(groupShapes, "Profile", PlacedIn(tab: new GroupingMetadata("Profile").AsDataOwned()));

        Assert.Contains(">Profile</a>", html);
    }

    [Fact]
    public void AdminTabs_DataOwnedTabWithADataTranslation_ShowsIt()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), new TestDataLocalizer(new() { ["Profile"] = "Προφίλ" }));

        var html = RenderTabs(groupShapes, "Profile", PlacedIn(tab: new GroupingMetadata("Profile").AsDataOwned()));

        Assert.Contains(">Προφίλ</a>", html);
        Assert.Contains("href=\"#tab-profile-test-id\"", html);
    }

    [Fact]
    public void AdminTabs_ConflictingSources_UseTheSameSourceWhateverTheShapeOrder()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), NullDataLocalizer.Instance);
        var first = PlacedIn(tab: new GroupingMetadata(s_siteTab));
        var second = PlacedIn(tab: new GroupingMetadata(s_otherSiteTab));

        var html = RenderTabs(groupShapes, "Site", first, second);
        var reversedHtml = RenderTabs(groupShapes, "Site", second, first);

        // The type name of OtherSiteSources comes first in ordinal order.
        Assert.Contains(">Τοποθεσία</a>", html);
        Assert.Contains(">Τοποθεσία</a>", reversedHtml);
    }

    [Fact]
    public void AdminTabs_ShapesPlacedInNoTab_ShowTheCommonContentTranslation()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), NullDataLocalizer.Instance);

        var html = RenderTabs(groupShapes, TabAndCardNames.Default, new Shape());

        Assert.Contains(">Περιεχόμενο</a>", html);
        Assert.Contains("href=\"#tab-content-test-id\"", html);
    }

    [Fact]
    public async Task Card_CardNamedBySource_ShowsItsTranslationAndKeepsTheCardIds()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), NullDataLocalizer.Instance);

        var html = await RenderCardAsync(groupShapes, "Server", PlacedIn(card: new GroupingMetadata(s_serverCard)));

        Assert.Contains(">Διακομιστής</h5>", html);
        Assert.Contains("id=\"heading-card-test-id-server\"", html);
        Assert.Contains("id=\"collapse-card-test-id-server\"", html);
    }

    [Fact]
    public async Task Card_DataOwnedCardWithADataTranslation_ShowsIt()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), new TestDataLocalizer(new() { ["Details"] = "Λεπτομέρειες" }));

        var html = await RenderCardAsync(groupShapes, "Details", PlacedIn(card: new GroupingMetadata("Details").AsDataOwned()));

        Assert.Contains(">Λεπτομέρειες</h5>", html);
        Assert.Contains("id=\"heading-card-test-id-details\"", html);
    }

    [Fact]
    public async Task Card_CardNamedByAString_ShowsTheNameUntranslated()
    {
        var groupShapes = new GroupShapes(new TestLocalizerFactory(s_greek), new TestDataLocalizer(new() { ["Details"] = "Λεπτομέρειες" }));

        var html = await RenderCardAsync(groupShapes, "Details", PlacedIn(card: "Details"));

        Assert.Contains(">Details</h5>", html);
    }

    private static Shape PlacedIn(GroupingMetadata tab = default, GroupingMetadata card = default)
    {
        var shape = new Shape();
        shape.Metadata.TabGrouping = tab;
        shape.Metadata.CardGrouping = card;

        return shape;
    }

    private static string RenderTabs(GroupShapes groupShapes, string tab, params Shape[] shapes)
    {
        var shape = new Shape();
        shape.Properties["Identifier"] = "test-id";
        shape.Properties["Tabs"] = new List<IGrouping<string, object>> { CreateGrouping(tab, shapes) };

        return GetHtmlString(groupShapes.AdminTabs(shape));
    }

    private static async Task<string> RenderCardAsync(GroupShapes groupShapes, string card, params Shape[] shapes)
    {
        var displayHelper = new Mock<IDisplayHelper>();
        displayHelper
            .Setup(helper => helper.ShapeExecuteAsync(It.IsAny<IShape>()))
            .ReturnsAsync(HtmlString.Empty);

        var shape = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = CreateGrouping(card, shapes),
        };

        return GetHtmlString(await groupShapes.Card(displayHelper.Object, shape));
    }

    private static IGrouping<string, object> CreateGrouping(string key, params Shape[] shapes)
        => shapes.Cast<object>().ToLookup(_ => key).First();

    private static string GetHtmlString(IHtmlContent htmlContent)
    {
        using var writer = new StringWriter();
        htmlContent.WriteTo(writer, s_encoder);

        return writer.ToString();
    }

    private sealed class SiteSources;

    private sealed class OtherSiteSources;

    /// <summary>
    /// Translates the sources it is given, as the localizer of their type does in a culture.
    /// </summary>
    private sealed class TestLocalizerFactory : IStringLocalizerFactory
    {
        private readonly Dictionary<LocalizationSource, string> _translations;

        public TestLocalizerFactory(Dictionary<LocalizationSource, string> translations)
        {
            _translations = translations;
        }

        public IStringLocalizer Create(Type resourceSource)
            => new TestStringLocalizer(resourceSource, _translations);

        public IStringLocalizer Create(string baseName, string location)
            => throw new NotSupportedException();

        private sealed class TestStringLocalizer : IStringLocalizer
        {
            private readonly Type _type;
            private readonly Dictionary<LocalizationSource, string> _translations;

            public TestStringLocalizer(Type type, Dictionary<LocalizationSource, string> translations)
            {
                _type = type;
                _translations = translations;
            }

            public LocalizedString this[string name]
                => _translations.TryGetValue(new LocalizationSource(name, _type), out var translation)
                    ? new LocalizedString(name, translation)
                    : new LocalizedString(name, name, resourceNotFound: true);

            public LocalizedString this[string name, params object[] arguments]
                => this[name];

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
                => [];
        }
    }

    /// <summary>
    /// Translates the names of the tabs and cards context only.
    /// </summary>
    private sealed class TestDataLocalizer : IDataLocalizer
    {
        private readonly Dictionary<string, string> _translations;

        public TestDataLocalizer(Dictionary<string, string> translations)
        {
            _translations = translations;
        }

        public DataLocalizedString this[string name, string context]
            => context == TabAndCardNames.DataLocalizationContext && _translations.TryGetValue(name, out var translation)
                ? new DataLocalizedString(context, name, translation)
                : new DataLocalizedString(context, name, name, resourceNotFound: true);

        public DataLocalizedString this[string name, string context, params object[] arguments]
            => this[name, context];

        public IEnumerable<DataLocalizedString> GetAllStrings(string context, bool includeParentCultures)
            => [];
    }
}
