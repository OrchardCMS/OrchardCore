using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Modules;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.Services;

namespace WorkflowsSample;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // begin-snippet: expression-provider
        services.AddWorkflowExpressionProvider<UpperCaseExpressionProvider>();
        // end-snippet

        services.AddActivity<TransientFailureTask, TransientFailureTaskDisplayDriver>();
    }
}
