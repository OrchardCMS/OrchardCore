using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.DisplayManagement.Zones;
using OrchardCore.Environment.Extensions;
using OrchardCore.Localization;
using OrchardCore.RateLimits.Controllers;
using OrchardCore.RateLimits.Core;
using OrchardCore.RateLimits.Drivers;
using OrchardCore.RateLimits.Models;
using OrchardCore.RateLimits.Services;
using OrchardCore.RateLimits.ViewModels;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.RateLimits;

public class RateLimiterSourceDisplayTests
{
    [Fact]
    public async Task Create_SourceWithoutDescription_ShowsItsTechnicalName()
    {
        // Arrange
        var services = CreateServices()
            .AddKeyedSingleton<IRateLimiterSource>("Custom", new CustomSource("Custom"))
            .BuildServiceProvider();

        // Act
        var result = await CreateController(services).Create("policy", "Custom");

        // Assert
        var model = Assert.IsType<RateLimiterEditorViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Custom", model.DisplayName);
        Assert.Equal(string.Empty, model.Description);
    }

    [Fact]
    public async Task Create_DescribedSource_ShowsItsDescription()
    {
        // Arrange
        var services = CreateServices()
            .Configure<RateLimiterSourceOptions>(options => options.AddSource<CustomSource>("Custom"))
            .AddKeyedSingleton<IRateLimiterSource>("Custom", new CustomSource("Custom"))
            .BuildServiceProvider();

        // Act
        var result = await CreateController(services).Create("policy", "Custom");

        // Assert
        var model = Assert.IsType<RateLimiterEditorViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Custom source", model.DisplayName);
        Assert.Equal("A custom source.", model.Description);
    }

    [Theory]
    [InlineData(typeof(FixedWindowRateLimiterDisplayDriver), FixedWindowRateLimiterSource.SourceName)]
    [InlineData(typeof(SlidingWindowRateLimiterDisplayDriver), SlidingWindowRateLimiterSource.SourceName)]
    [InlineData(typeof(ConcurrencyRateLimiterDisplayDriver), ConcurrencyRateLimiterSource.SourceName)]
    [InlineData(typeof(TokenBucketRateLimiterDisplayDriver), TokenBucketRateLimiterSource.SourceName)]
    public async Task Display_ReplacedBuiltInSource_ShowsTheNameOfTheReplacement(Type driverType, string sourceName)
    {
        // Arrange
        var services = CreateServices()
            .AddRateLimiterSource<FixedWindowRateLimiterSource>(FixedWindowRateLimiterSource.SourceName)
            .AddRateLimiterSource<SlidingWindowRateLimiterSource>(SlidingWindowRateLimiterSource.SourceName)
            .AddRateLimiterSource<ConcurrencyRateLimiterSource>(ConcurrencyRateLimiterSource.SourceName)
            .AddRateLimiterSource<TokenBucketRateLimiterSource>(TokenBucketRateLimiterSource.SourceName)
            .Configure<RateLimiterSourceOptions>(options => options.AddSource<CustomSource>(sourceName))
            .AddKeyedSingleton<IRateLimiterSource>(sourceName, new CustomSource(sourceName))
            .BuildServiceProvider();

        var driver = (IDisplayDriver<RateLimitLimiter>)ActivatorUtilities.CreateInstance(services, driverType);
        var shapeFactory = services.GetRequiredService<IShapeFactory>();
        var row = new ZoneHolding(() => shapeFactory.CreateAsync("ContentZone"));
        var context = new BuildDisplayContext(row, "SummaryAdmin", "", shapeFactory, null, null);

        // Act
        var result = await driver.BuildDisplayAsync(new RateLimitLimiter { Source = sourceName }, context);
        await result.ApplyAsync(context);

        // Assert
        var model = Assert.IsAssignableFrom<RateLimiterSourceViewModel>(Assert.Single(row.Zones["Content"].Items));
        Assert.Equal("Custom source", model.DisplayName);
        Assert.Equal("Described by the custom source.", model.Description);
    }

    private static IServiceCollection CreateServices()
    {
        var shapeTable = new ShapeTable(
            new Dictionary<string, ShapeDescriptor>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, ShapeBinding>(StringComparer.OrdinalIgnoreCase));

        return new ServiceCollection()
            .AddOptions()
            .AddSingleton<ILoggerFactory, NullLoggerFactory>()
            .AddSingleton<IStringLocalizerFactory, NullStringLocalizerFactory>()
            .AddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>))
            .AddSingleton<IThemeManager, ThemeManager>()
            .AddSingleton<IExtensionManager, StubExtensionManager>()
            .AddSingleton(shapeTable)
            .AddSingleton<IShapeTableManager, TestShapeTableManager>()
            .AddSingleton<IShapeFactory, DefaultShapeFactory>();
    }

    private static LimiterController CreateController(IServiceProvider services)
    {
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(x => x.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        var policyStore = new Mock<IRateLimitPolicyStore>();
        policyStore
            .Setup(x => x.FindByIdAsync("policy", PolicyVersion.Current))
            .Returns(() => ValueTask.FromResult(new RateLimitPolicy { PolicyId = "policy" }));

        return new LimiterController(
            authorizationService.Object,
            Mock.Of<IDisplayManager<RateLimitLimiter>>(),
            Mock.Of<IHtmlLocalizer<LimiterController>>(),
            Mock.Of<INotifier>(),
            policyStore.Object,
            services,
            Mock.Of<IUpdateModelAccessor>(),
            services.GetRequiredService<IOptions<RateLimiterSourceOptions>>(),
            services.GetRequiredService<IStringLocalizerFactory>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext(),
            },
        };
    }

    private sealed class CustomSource : IRateLimiterSource, IRateLimiterSourceDescriptor
    {
        public CustomSource(string name)
        {
            Name = name;
        }

        public static LocalizationSource DisplayName { get; } = LocalizationSource.Create<CustomSource>("Custom source");

        public static LocalizationSource Description { get; } = LocalizationSource.Create<CustomSource>("A custom source.");

        public string Name { get; }

        public RateLimitPartition<string> CreatePartition(string policyName, HttpContext context, RateLimitLimiter limiter)
        {
            return RateLimitPartition.GetNoLimiter(policyName);
        }

        public string Describe(RateLimitLimiter limiter)
        {
            return "Described by the custom source.";
        }
    }
}
