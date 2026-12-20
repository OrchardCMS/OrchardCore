using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Redis;
using OrchardCore.Redis.Services;
using StackExchange.Redis;

namespace OrchardCore.Tests.Modules.OrchardCore.Redis;

public sealed class RedisDatabaseFactoryTests
{
    [Fact]
    public async Task Dispose_RedisUnreachable_DoesNotThrow()
    {
        // Arrange
        using var stopped = new CancellationTokenSource();
        var lifetime = new Mock<IHostApplicationLifetime>();
        lifetime.SetupGet(l => l.ApplicationStopped).Returns(stopped.Token);

        var factory = new RedisDatabaseFactory(lifetime.Object, NullLogger<RedisDatabaseFactory>.Instance);
        var options = new RedisOptions
        {
            // Nothing listens on port 1, so the connection fails and no database is created.
            Configuration = "127.0.0.1:1,abortConnect=true,connectTimeout=500,connectRetry=1",
        };
        options.ConfigurationOptions = ConfigurationOptions.Parse(options.Configuration);

        var database = await factory.CreateAsync(options);
        Assert.Null(database);

        // Act
        await stopped.CancelAsync();
        var exception = Record.Exception(factory.Dispose);

        // Assert
        Assert.Null(exception);
    }
}
