using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Html.Models;
using OrchardCore.Html.Settings;
using OrchardCore.Markdown.Fields;
using OrchardCore.Markdown.Models;
using OrchardCore.Markdown.Settings;
using OrchardCore.Media;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public class PasteImageSettingsTests
{
    [Fact]
    public void GetSettings_MissingPasteImageSettingsOnPart_ReturnsDefault()
    {
        var typePart = new ContentTypeDefinitionBuilder()
            .WithName("Article")
            .WithPart(nameof(HtmlBodyPart), part => part.WithSettings(new HtmlBodyPartSettings { SanitizeHtml = true }))
            .Build()
            .Parts
            .Single();

        var settings = typePart.GetSettings<PasteImageSettings>();

        Assert.Equal(PasteImageMode.Default, settings.Mode);
        Assert.Equal(PasteImageSettings.DefaultFolder, settings.Folder);
    }

    [Fact]
    public void GetSettings_MissingPasteImageSettingsOnField_ReturnsDefault()
    {
        var partField = new ContentPartDefinitionBuilder()
            .Named("Article")
            .WithField<HtmlField>("Body", field => field.WithEditor("Trumbowyg"))
            .Build()
            .Fields
            .Single();

        var settings = partField.GetSettings<PasteImageSettings>();

        Assert.Equal(PasteImageMode.Default, settings.Mode);
        Assert.Equal(PasteImageSettings.DefaultFolder, settings.Folder);
    }

    [Fact]
    public void WithSettings_PasteImageSettings_LeavesHtmlBodyPartSettingsUntouched()
    {
        var typePart = new ContentTypeDefinitionBuilder()
            .WithName("Article")
            .WithPart(nameof(HtmlBodyPart), part => part
                .WithSettings(new HtmlBodyPartSettings { SanitizeHtml = false })
                .WithSettings(new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "images/pasted" }))
            .Build()
            .Parts
            .Single();

        Assert.False(typePart.GetSettings<HtmlBodyPartSettings>().SanitizeHtml);
        Assert.Equal(PasteImageMode.Media, typePart.GetSettings<PasteImageSettings>().Mode);
        Assert.Equal("images/pasted", typePart.GetSettings<PasteImageSettings>().Folder);
    }

    [Fact]
    public void GetSettings_MissingPasteImageSettingsOnMarkdownPart_ReturnsDefault()
    {
        var typePart = new ContentTypeDefinitionBuilder()
            .WithName("Article")
            .WithPart(nameof(MarkdownBodyPart), part => part.WithEditor("Wysiwyg"))
            .Build()
            .Parts
            .Single();

        var settings = typePart.GetSettings<PasteImageSettings>();

        Assert.Equal(PasteImageMode.Default, settings.Mode);
        Assert.Equal(PasteImageSettings.DefaultFolder, settings.Folder);
    }

    [Fact]
    public void GetSettings_MissingPasteImageSettingsOnMarkdownField_ReturnsDefault()
    {
        var partField = new ContentPartDefinitionBuilder()
            .Named("Article")
            .WithField<MarkdownField>("Body", field => field.WithEditor("Wysiwyg"))
            .Build()
            .Fields
            .Single();

        var settings = partField.GetSettings<PasteImageSettings>();

        Assert.Equal(PasteImageMode.Default, settings.Mode);
        Assert.Equal(PasteImageSettings.DefaultFolder, settings.Folder);
    }

    [Fact]
    public void WithSettings_PasteImageSettings_LeavesMarkdownSettingsUntouched()
    {
        var typePart = new ContentTypeDefinitionBuilder()
            .WithName("Article")
            .WithPart(nameof(MarkdownBodyPart), part => part
                .WithSettings(new MarkdownBodyPartSettings { SanitizeHtml = false })
                .WithSettings(new MarkdownBodyPartWysiwygEditorSettings { Options = "{ spellChecker: false }" })
                .WithSettings(new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "images/pasted" }))
            .Build()
            .Parts
            .Single();

        Assert.False(typePart.GetSettings<MarkdownBodyPartSettings>().SanitizeHtml);
        Assert.Equal("{ spellChecker: false }", typePart.GetSettings<MarkdownBodyPartWysiwygEditorSettings>().Options);
        Assert.Equal(PasteImageMode.Media, typePart.GetSettings<PasteImageSettings>().Mode);
        Assert.Equal("images/pasted", typePart.GetSettings<PasteImageSettings>().Folder);
    }

    [Theory]
    [InlineData("upload/pasted", "upload/pasted")]
    [InlineData("  upload/pasted  ", "upload/pasted")]
    [InlineData("/upload/pasted/", "upload/pasted")]
    [InlineData(@"upload\pasted", "upload/pasted")]
    [InlineData("pasted", "pasted")]
    [InlineData("images/2026 pasted", "images/2026 pasted")]
    public void TryNormalizeFolder_ValidFolder_ReturnsNormalizedFolder(string folder, string expected)
    {
        Assert.True(PasteImageSettings.TryNormalizeFolder(folder, out var normalizedFolder));
        Assert.Equal(expected, normalizedFolder);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/")]
    [InlineData("..")]
    [InlineData("upload/../secrets")]
    [InlineData("upload/./pasted")]
    [InlineData("upload//pasted")]
    [InlineData("C:/upload")]
    [InlineData("https://example.com/upload")]
    [InlineData("upload/pas*ted")]
    [InlineData("upload/pas?ted")]
    [InlineData("upload/<pasted>")]
    [InlineData("upload/ pasted")]
    [InlineData("upload/pas\tted")]
    [InlineData("upload/pas\u0001ted")]
    public void TryNormalizeFolder_InvalidFolder_ReturnsFalse(string folder)
    {
        Assert.False(PasteImageSettings.TryNormalizeFolder(folder, out var normalizedFolder));
        Assert.Null(normalizedFolder);
    }

    [Fact]
    public void TryUpdate_MediaMode_SavesNormalizedFolder()
    {
        var posted = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = @"\images\pasted\" };

        Assert.True(PasteImageSettings.TryUpdate(posted, new PasteImageSettings(), out var settings));
        Assert.Equal(PasteImageMode.Media, settings.Mode);
        Assert.Equal("images/pasted", settings.Folder);
    }

    [Fact]
    public void TryUpdate_MediaModeWithInvalidFolder_Fails()
    {
        var posted = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "../outside" };

        Assert.False(PasteImageSettings.TryUpdate(posted, new PasteImageSettings(), out var settings));
        Assert.Null(settings);
    }

    [Theory]
    [InlineData(PasteImageMode.Default)]
    [InlineData(PasteImageMode.Disabled)]
    public void TryUpdate_NotMediaMode_KeepsSavedFolder(PasteImageMode mode)
    {
        var posted = new PasteImageSettings { Mode = mode, Folder = "../not validated" };
        var saved = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "images/pasted" };

        Assert.True(PasteImageSettings.TryUpdate(posted, saved, out var settings));
        Assert.Equal(mode, settings.Mode);
        Assert.Equal("images/pasted", settings.Folder);
    }

    [Fact]
    public void TryUpdate_UndefinedModeOverSavedSettings_SavesDefault()
    {
        var posted = new PasteImageSettings { Mode = (PasteImageMode)42 };

        Assert.True(PasteImageSettings.TryUpdate(posted, new PasteImageSettings(), out var settings));
        Assert.Equal(PasteImageMode.Default, settings.Mode);
        Assert.Equal(PasteImageSettings.DefaultFolder, settings.Folder);
    }

    [Theory]
    [InlineData(PasteImageMode.Default)]
    [InlineData((PasteImageMode)42)]
    public void TryUpdate_DefaultModeWithoutSavedSettings_SavesNothing(PasteImageMode mode)
    {
        var posted = new PasteImageSettings { Mode = mode };

        Assert.True(PasteImageSettings.TryUpdate(posted, null, out var settings));
        Assert.Null(settings);
    }

    [Theory]
    [InlineData(PasteImageMode.Disabled)]
    [InlineData(PasteImageMode.Media)]
    public void TryUpdate_OtherModeWithoutSavedSettings_SavesIt(PasteImageMode mode)
    {
        var posted = new PasteImageSettings { Mode = mode, Folder = "images/pasted" };

        Assert.True(PasteImageSettings.TryUpdate(posted, null, out var settings));
        Assert.Equal(mode, settings.Mode);
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("")]
    [InlineData("C:/temp")]
    public void TryUpdate_HiddenSettingWithInvalidFolder_KeepsSavedFolder(string folder)
    {
        var posted = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = folder };
        var saved = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "images/pasted" };

        Assert.True(PasteImageSettings.TryUpdate(posted, saved, validateFolder: false, out var settings));
        Assert.Equal(PasteImageMode.Media, settings.Mode);
        Assert.Equal("images/pasted", settings.Folder);
    }

    [Fact]
    public void TryUpdate_HiddenSettingWithInvalidSavedFolder_KeepsItWithoutError()
    {
        // As a recipe can save it, while the selected editor doesn't show the setting.
        var saved = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "../outside" };
        var posted = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "../outside" };

        Assert.True(PasteImageSettings.TryUpdate(posted, saved, validateFolder: false, out var settings));
        Assert.Equal("../outside", settings.Folder);
    }

    [Fact]
    public void TryUpdate_HiddenSettingWithValidFolder_SavesNormalizedFolder()
    {
        var posted = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = @"\images\other\" };

        Assert.True(PasteImageSettings.TryUpdate(posted, null, validateFolder: false, out var settings));
        Assert.Equal("images/other", settings.Folder);
    }

    [Fact]
    public void TryUpdate_HiddenSettingWithoutSavedSettings_UsesDefaultFolder()
    {
        var posted = new PasteImageSettings { Mode = PasteImageMode.Media, Folder = "../outside" };

        Assert.True(PasteImageSettings.TryUpdate(posted, null, validateFolder: false, out var settings));
        Assert.Equal(PasteImageSettings.DefaultFolder, settings.Folder);
    }
}
