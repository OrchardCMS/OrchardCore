using Xunit;

namespace OrchardCore.Localization.Extraction.Tests;

public sealed class BackgroundTaskLocalizationExtractorTests
{
    [Fact]
    public void Extract_BackgroundTaskAttributeWithTitle_UsesTaskTypeContextAndIgnoresDescription()
    {
        var catalog = Extract("""
            using OrchardCore.BackgroundTasks;

            namespace SampleModule.Services;

            [BackgroundTask(
                Title = "Sample Background Task",
                Schedule = "* * * * *",
                Description = "Should not be extracted.")]
            public sealed class SampleBackgroundTask
            {
            }
            """);

        Assert.Empty(catalog.Diagnostics);
        var message = Assert.Single(catalog.Messages);
        Assert.Equal("SampleModule.Services.SampleBackgroundTask", message.Context);
        Assert.Equal("Sample Background Task", message.Text);
        Assert.Equal("Task.cs", Assert.Single(message.References).Path);
    }

    [Fact]
    public void Extract_BackgroundTaskAttributeWithoutTitleOrWhitespace_ExtractsNothing()
    {
        var catalog = Extract("""
            using OrchardCore.BackgroundTasks;

            namespace SampleModule.Services;

            [BackgroundTask(Schedule = "0 0 * * *", Description = "No title.")]
            public sealed class UntitledTask
            {
            }

            [BackgroundTask(Title = "   ")]
            public sealed class WhitespaceTitleTask
            {
            }
            """);

        Assert.Empty(catalog.Messages);
        Assert.Empty(catalog.Diagnostics);
    }

    [Fact]
    public void Extract_NestedType_UsesDotSeparatedContext()
    {
        var catalog = Extract("""
            using OrchardCore.BackgroundTasks;

            namespace SampleModule.Services;

            public static class Container
            {
                [BackgroundTask(Title = "Nested Task")]
                public sealed class NestedBackgroundTask
                {
                }
            }
            """);

        Assert.Empty(catalog.Diagnostics);
        var message = Assert.Single(catalog.Messages);
        Assert.Equal("SampleModule.Services.Container.NestedBackgroundTask", message.Context);
        Assert.Equal("Nested Task", message.Text);
    }

    [Fact]
    public void Extract_SkipLocalizationExtractionAttribute_ExcludesTask()
    {
        var catalog = Extract("""
            using OrchardCore.BackgroundTasks;
            using OrchardCore.Localization;

            namespace SampleModule.Services;

            [SkipLocalizationExtraction]
            [BackgroundTask(Title = "Excluded Task")]
            public sealed class ExcludedTask
            {
            }

            [BackgroundTask(Title = "Included Task")]
            public sealed class IncludedTask
            {
            }
            """);

        Assert.Empty(catalog.Diagnostics);
        var message = Assert.Single(catalog.Messages);
        Assert.Equal("Included Task", message.Text);
    }

    [Fact]
    public void Extract_TranslatorComment_PreservesComment()
    {
        var catalog = Extract("""
            using OrchardCore.BackgroundTasks;

            namespace SampleModule.Services;

            // TRANSLATORS: Shown in the background tasks admin list.
            [BackgroundTask(Title = "Commented Task")]
            public sealed class CommentedTask
            {
            }
            """);

        Assert.Empty(catalog.Diagnostics);
        var message = Assert.Single(catalog.Messages);
        Assert.Equal("Commented Task", message.Text);
        Assert.Contains("Shown in the background tasks admin list.", message.Comments);
    }

    private static LocalizationCatalog Extract(string source)
    {
        using var workspace = new TestWorkspace();
        var options = workspace.Options();
        options.Sources.Add(new ExtractionFile(workspace.Write("Task.cs", source), "Task.cs"));
        options.Sources.Add(new ExtractionFile(workspace.Write("GlobalUsings.cs", "global using System;"), "GlobalUsings.cs"));
        options.Sources.Add(new ExtractionFile(
            Path.Combine(TestWorkspace.RepositoryRoot, "src", "OrchardCore", "OrchardCore.Abstractions", "BackgroundTasks", "BackgroundTaskAttribute.cs"),
            "BackgroundTaskAttribute.cs"));
        options.Sources.Add(new ExtractionFile(
            Path.Combine(TestWorkspace.RepositoryRoot, "src", "OrchardCore", "OrchardCore.Abstractions", "Localization", "SkipLocalizationExtractionAttribute.cs"),
            "SkipLocalizationExtractionAttribute.cs"));

        return LocalizationExtractor.Extract(options, TestContext.Current.CancellationToken);
    }
}
