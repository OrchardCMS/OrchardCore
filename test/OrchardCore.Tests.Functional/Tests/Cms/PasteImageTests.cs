using System.Text.RegularExpressions;
using Microsoft.Playwright;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

// The images pasted in the Trumbowyg editors of the HtmlBodyPart and the HtmlField. In Media mode they are uploaded to
// the folder of the editor and inserted as a shortcode, or as an img with their URL when the editor inserts media with
// URLs. In Default mode Trumbowyg's pasteImage plugin still inserts them as Base64 data. The same applies to the
// Wysiwyg (EasyMDE) editors of the MarkdownBodyPart and the MarkdownField, which insert nothing in Default mode.
//
// The pastes are synthetic ClipboardEvents holding a PNG drawn on a canvas: Playwright can't fill the clipboard of the
// operating system with an image in headless Chromium. Real clipboards are checked manually.
public sealed class PasteImageTests : CmsTestBase<PasteImageTestsFixture>, IClassFixture<PasteImageTestsFixture>
{
    public PasteImageTests(PasteImageTestsFixture fixture) : base(fixture) { }

    // Pastes a PNG in the editor of a textarea and returns once the paste was handled.
    private static Task<bool> PasteImageAsync(IPage page, string textareaName)
        => page.EvaluateAsync<bool>(
            """
            async (name) => {
                const textarea = document.querySelector(`textarea[name="${name}"]`);
                const editor = window.jQuery(textarea).data("trumbowyg");
                const editable = editor.$ed[0];
                editable.focus();

                const range = document.createRange();
                range.selectNodeContents(editable);
                range.collapse(false);
                getSelection().removeAllRanges();
                getSelection().addRange(range);

                const canvas = document.createElement("canvas");
                canvas.width = 8;
                canvas.height = 8;
                canvas.getContext("2d").fillRect(0, 0, 8, 8);
                const blob = await new Promise((resolve) => canvas.toBlob(resolve, "image/png"));

                const data = new DataTransfer();
                data.items.add(new File([blob], "image.png", { type: "image/png" }));
                const event = new ClipboardEvent("paste", { clipboardData: data, bubbles: true, cancelable: true });
                editable.dispatchEvent(event);

                return event.defaultPrevented;
            }
            """,
            textareaName);

    private static ILocator EditorOf(IPage page, string textareaName)
        => page.Locator($"textarea[name='{textareaName}']").Locator("xpath=..").Locator(".trumbowyg-editor");

    private static ILocator StatusOf(IPage page, string textareaName)
        => page.Locator($"textarea[name='{textareaName}']").Locator("xpath=../following-sibling::*[contains(@class, 'trumbowyg-paste-status')]");

    [Fact]
    public async Task Paste_HtmlBodyPartInMediaMode_UploadsImageAndInsertsShortcode()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentTypes/PasteMediaPage/Create");
        await page.Locator("#TitlePart_Title").FillAsync("Pasted shortcode");

        Assert.True(await PasteImageAsync(page, "HtmlBodyPart.Html"));

        var editor = EditorOf(page, "HtmlBodyPart.Html");
        await Assertions.Expect(editor).ToContainTextAsync(new Regex(@"\[image\]upload/pasted/pasted-[0-9a-f-]+\.png\[/image\]"));
        await Assertions.Expect(StatusOf(page, "HtmlBodyPart.Html")).ToHaveTextAsync("The pasted image was uploaded to the media library.");
        await Assertions.Expect(editor.Locator("img")).ToHaveCountAsync(0);

        // The upload is listed in the upload toast, as completed. The toasts of the page are stacked in one container.
        var toast = page.Locator(".mf-upload-toast-stack .mf-upload-toast")
            .Filter(new LocatorFilterOptions { HasTextRegex = new Regex(@"pasted-[0-9a-f-]+\.png") });
        await Assertions.Expect(toast).ToContainTextAsync("Uploads");
        await Assertions.Expect(toast).ToContainTextAsync(new Regex(@"pasted-[0-9a-f-]+\.png"));
        await Assertions.Expect(toast.Locator(".fa-check")).ToHaveCountAsync(1);

        var value = await page.Locator("textarea[name='HtmlBodyPart.Html']").InputValueAsync();
        var filePath = Regex.Match(value, @"\[image\](?<path>[^\[]+)\[/image\]").Groups["path"].Value;
        Assert.DoesNotContain("data-oc-paste", value);

        // The image is in the media library.
        var media = await page.APIRequest.GetAsync($"/media/{filePath}");
        Assert.Equal(200, media.Status);

        // The shortcode is saved and rendered as the uploaded image.
        await page.ClickPublishContinueAsync();
        await Assertions.Expect(page.Locator(".message-success")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("textarea[name='HtmlBodyPart.Html']")).ToHaveValueAsync(new Regex(Regex.Escape($"[image]{filePath}[/image]")));

        var contentItemId = Regex.Match(page.Url, @"/ContentItems/(?<id>[^/]+)/Edit").Groups["id"].Value;
        Assert.NotEmpty(contentItemId);

        await page.GotoAndAssertOkAsync($"/Contents/ContentItems/{contentItemId}");
        await Assertions.Expect(page.Locator($"img[src^='/media/{filePath}']")).ToHaveCountAsync(1);

        await page.CloseAsync();
    }

    [Fact]
    public async Task Paste_HtmlFieldInMediaModeWithUrls_UploadsImageAndInsertsImg()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentTypes/PasteMediaPage/Create");

        Assert.True(await PasteImageAsync(page, "PasteMediaPage.Summary.Html"));

        var img = EditorOf(page, "PasteMediaPage.Summary.Html").Locator("img");
        await Assertions.Expect(img).ToHaveCountAsync(1);
        await Assertions.Expect(img).ToHaveAttributeAsync("src", new Regex(@"^/media/upload/pasted-summaries/pasted-[0-9a-f-]+\.png\?v="));

        // The other editor of the page, in Media mode too, isn't affected.
        await Assertions.Expect(EditorOf(page, "HtmlBodyPart.Html")).Not.ToContainTextAsync("[image]");

        await page.CloseAsync();
    }

    [Fact]
    public async Task Paste_HtmlBodyPartInDefaultMode_KeepsBase64Image()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentTypes/PasteDefaultPage/Create");

        // The editor isn't wrapped with paste settings, and runs Trumbowyg's own pasteImage plugin.
        await Assertions.Expect(page.Locator("[data-paste-image-mode]")).ToHaveCountAsync(0);

        Assert.True(await PasteImageAsync(page, "HtmlBodyPart.Html"));

        var img = EditorOf(page, "HtmlBodyPart.Html").Locator("img");
        await Assertions.Expect(img).ToHaveCountAsync(1);
        await Assertions.Expect(img).ToHaveAttributeAsync("src", new Regex("^data:image/png;base64,"));
        await Assertions.Expect(page.Locator(".trumbowyg-paste-status")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".media-paste-upload-toast")).ToHaveCountAsync(0);

        await page.CloseAsync();
    }

    // Pastes a PNG at the end of the EasyMDE editor of a textarea and returns once the paste was handled.
    private static Task<bool> PasteImageInMarkdownAsync(IPage page, string textareaName)
        => page.EvaluateAsync<bool>(
            """
            async (name) => {
                const textarea = document.querySelector(`textarea[name="${name}"]`);
                const cm = textarea.parentElement.querySelector(".CodeMirror").CodeMirror;
                cm.focus();
                cm.setCursor(cm.lineCount(), 0);

                const canvas = document.createElement("canvas");
                canvas.width = 8;
                canvas.height = 8;
                canvas.getContext("2d").fillRect(0, 0, 8, 8);
                const blob = await new Promise((resolve) => canvas.toBlob(resolve, "image/png"));

                const data = new DataTransfer();
                data.items.add(new File([blob], "image.png", { type: "image/png" }));
                const event = new ClipboardEvent("paste", { clipboardData: data, bubbles: true, cancelable: true });
                cm.getInputField().dispatchEvent(event);

                return event.defaultPrevented;
            }
            """,
            textareaName);

    [Fact]
    public async Task Paste_MarkdownEditors_UploadsImageInMediaModeOnly()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentTypes/PasteMarkdownPage/Create");
        await page.Locator("#TitlePart_Title").FillAsync("Pasted markdown");

        // The MarkdownBodyPart is in Media mode: the image is uploaded and inserted as a shortcode.
        Assert.True(await PasteImageInMarkdownAsync(page, "MarkdownBodyPart.Markdown"));

        var textarea = page.Locator("textarea[name='MarkdownBodyPart.Markdown']");
        await Assertions.Expect(textarea).ToHaveValueAsync(new Regex(@"^ \[image\]upload/pasted-markdown/pasted-[0-9a-f-]+\.png\[/image\]$"));
        await Assertions.Expect(page.Locator(".easymde-paste-status")).ToHaveTextAsync("The pasted image was uploaded to the media library.");

        var filePath = Regex.Match(await textarea.InputValueAsync(), @"\[image\](?<path>[^\[]+)\[/image\]").Groups["path"].Value;
        var media = await page.APIRequest.GetAsync($"/media/{filePath}");
        Assert.Equal(200, media.Status);

        // The MarkdownField is in Default mode: the editor isn't wrapped with paste settings, and is left as is.
        await Assertions.Expect(page.Locator("[data-paste-image-mode] textarea[name='PasteMarkdownPage.Notes.Markdown']")).ToHaveCountAsync(0);
        Assert.False(await PasteImageInMarkdownAsync(page, "PasteMarkdownPage.Notes.Markdown"));
        await Assertions.Expect(page.Locator("textarea[name='PasteMarkdownPage.Notes.Markdown']")).ToHaveValueAsync(string.Empty);

        // The shortcode is saved and rendered as the uploaded image.
        await page.ClickPublishContinueAsync();
        await Assertions.Expect(page.Locator(".message-success")).ToBeVisibleAsync();

        var contentItemId = Regex.Match(page.Url, @"/ContentItems/(?<id>[^/]+)/Edit").Groups["id"].Value;
        Assert.NotEmpty(contentItemId);

        await page.GotoAndAssertOkAsync($"/Contents/ContentItems/{contentItemId}");
        await Assertions.Expect(page.Locator($"img[src^='/media/{filePath}']")).ToHaveCountAsync(1);

        await page.CloseAsync();
    }

    private static ILocator PasteMode(IPage page) => page.Locator("[id$='PasteImageSettingsDriver_Mode']");

    private static ILocator PasteFolder(IPage page) => page.Locator("[id$='PasteImageSettingsDriver_Folder']");

    private static ILocator TypePartEditor(IPage page) => page.Locator("[data-type-part-editor-select]");

    // The folder of an editor without the setting is hidden: an invalid one, e.g. saved by a recipe, must not block the
    // save of the settings with an error about a field that can't be seen. Each settings driver is covered.
    [Theory]
    [InlineData("/Admin/ContentTypes/PasteHiddenPage/ContentParts/HtmlBodyPart/Edit", "PasteHiddenPage")]
    [InlineData("/Admin/ContentParts/PasteHiddenPage/Fields/Summary/Edit", "PasteHiddenPage")]
    [InlineData("/Admin/ContentParts/PasteHiddenPage/Fields/Notes/Edit", "PasteHiddenPage")]
    [InlineData("/Admin/ContentTypes/PasteHiddenMarkdownPage/ContentParts/MarkdownBodyPart/Edit", "PasteHiddenMarkdownPage")]
    public async Task SaveSettings_HiddenInvalidFolder_Succeeds(string settingsUrl, string contentType)
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        await page.GotoAndAssertOkAsync(settingsUrl);
        await Assertions.Expect(PasteMode(page)).ToBeHiddenAsync();

        await page.ClickSaveAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Regex($"/Admin/ContentTypes/Edit/{contentType}$"));
        await Assertions.Expect(page.Locator(".validation-summary-errors")).ToHaveCountAsync(0);

        await page.CloseAsync();
    }

    // Switching to an editor without the setting hides an invalid folder typed before: the save succeeds, and keeps the
    // settings saved before.
    [Fact]
    public async Task SaveSettings_SwitchToHiddenEditorWithInvalidFolder_KeepsSavedSettings()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        const string SettingsUrl = "/Admin/ContentTypes/PasteSwitchPage/ContentParts/HtmlBodyPart/Edit";
        await page.GotoAndAssertOkAsync(SettingsUrl);
        await PasteMode(page).SelectOptionAsync("Media");
        await PasteFolder(page).FillAsync("../outside");
        await TypePartEditor(page).SelectOptionAsync(new SelectOptionValue { Value = string.Empty });
        await Assertions.Expect(PasteMode(page)).ToBeHiddenAsync();

        await page.ClickSaveAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Regex("/Admin/ContentTypes/Edit/PasteSwitchPage$"));

        await page.GotoAndAssertOkAsync(SettingsUrl);
        await Assertions.Expect(TypePartEditor(page)).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(PasteMode(page)).ToHaveValueAsync("Media");
        await Assertions.Expect(PasteFolder(page)).ToHaveValueAsync("upload/pasted");

        await page.CloseAsync();
    }

    // The settings are saved with the editor selected on the page: switching to an editor with the setting shows the invalid
    // folder again, which is then validated, and its settings are saved along with the editor.
    [Fact]
    public async Task SaveSettings_SwitchToVisibleEditorWithInvalidFolder_ShowsError()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        const string SettingsUrl = "/Admin/ContentTypes/PasteSwitchBackPage/ContentParts/HtmlBodyPart/Edit";
        await page.GotoAndAssertOkAsync(SettingsUrl);
        await TypePartEditor(page).SelectOptionAsync("Trumbowyg");
        await Assertions.Expect(PasteFolder(page)).ToBeVisibleAsync();
        await Assertions.Expect(PasteFolder(page)).ToHaveValueAsync("../outside");

        await page.ClickSaveAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Regex(Regex.Escape(SettingsUrl) + "$"));
        await Assertions.Expect(PasteFolder(page)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".field-validation-error")).ToContainTextAsync("The folder is required");

        await PasteFolder(page).FillAsync("upload/fixed");
        await page.ClickSaveAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Regex("/Admin/ContentTypes/Edit/PasteSwitchBackPage$"));

        await page.GotoAndAssertOkAsync(SettingsUrl);
        await Assertions.Expect(TypePartEditor(page)).ToHaveValueAsync("Trumbowyg");
        await Assertions.Expect(PasteFolder(page)).ToHaveValueAsync("upload/fixed");

        await page.CloseAsync();
    }
}
