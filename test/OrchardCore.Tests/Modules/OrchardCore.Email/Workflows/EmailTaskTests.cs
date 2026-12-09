using OrchardCore.Email;
using OrchardCore.Email.Services;
using OrchardCore.Email.Smtp.Services;
using OrchardCore.Email.Workflows.Activities;
using OrchardCore.Localization;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Email.Workflows;

public class EmailTaskTests
{
    private static readonly IDictionary<string, object> s_emptyDictionary = new Dictionary<string, object>();

    [Fact]
    public async Task ExecuteTask_Default_ToAndCcAndBccAreNotSetFail()
    {
        // Arrange
        var emailService = CreateSmtpService(new SmtpOptions()
        {
            IsEnabled = true,
        });

        var task = new EmailTask(
            emailService,
            new SimpleWorkflowExpressionEvaluator(),
            new NullStringLocalizerFactory(),
            Mock.Of<IStringLocalizer<EmailTask>>(),
            HtmlEncoder.Default)
        {
            Subject = new WorkflowExpression<string>("Test"),
            TextBody = new WorkflowExpression<string>("Test message!!"),
        };

        var executionContext = new WorkflowExecutionContext(
            new WorkflowType(),
            new Workflow(),
            s_emptyDictionary,
            s_emptyDictionary,
            s_emptyDictionary,
            [],
            default,
            []);
        var activityContext = Mock.Of<ActivityContext>();

        // Act
        var result = await task.ExecuteAsync(executionContext, activityContext);

        // Assert
        Assert.Equal("Failed", result.Outcomes.First());
    }

    private static DefaultEmailService CreateSmtpService(SmtpOptions smtpOptions)
    {
        var options = new Mock<IOptionsMonitor<SmtpOptions>>();
        var logger = new Mock<ILogger<SmtpEmailProvider>>();
        var logger2 = new Mock<ILogger<DefaultEmailService>>();

        var localizer = new Mock<IStringLocalizer<SmtpEmailProvider>>();
        var emailServiceLocalizer = new Mock<IStringLocalizer<DefaultEmailService>>();
        var emailValidator = new Mock<IEmailAddressValidator>();

        emailValidator.Setup(x => x.Validate(It.IsAny<string>()))
            .Returns(true);

        options.Setup(o => o.CurrentValue)
            .Returns(smtpOptions);

        var smtp = new global::OrchardCore.Tests.Email.TestSmtpEmailProvider(options.Object, emailValidator.Object, logger.Object, localizer.Object);

        var resolver = new Mock<IEmailProviderResolver>();
        resolver.Setup(x => x.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(smtp);

        var emailService = new Mock<IEmailService>();

        return new DefaultEmailService(
            resolver.Object,
            [],
            logger2.Object,
            emailServiceLocalizer.Object);
    }

    private sealed class SimpleWorkflowExpressionEvaluator : IWorkflowExpressionEvaluator
    {
        public async Task<T> EvaluateAsync<T>(WorkflowExpression<T> expression, WorkflowExecutionContext workflowContext, TextEncoder encoder)
            => await Task.FromResult((T)Convert.ChangeType(expression.Expression, typeof(T)));
    }
}
