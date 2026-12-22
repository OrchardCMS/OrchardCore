using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Email.ViewModels;

namespace OrchardCore.Email.Drivers;

/// <summary>
/// Builds the editor of the test email page, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class EmailTestDisplayDriver : DisplayDriver<EmailTestViewModel>
{
    public override IDisplayResult Edit(EmailTestViewModel model, BuildEditorContext context)
    {
        return Combine(
            View("EmailTestProvider_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(EmailLocalizationSources.Provider, "10")),
            View("EmailTestAddresses_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(EmailLocalizationSources.Addresses, "20")),
            View("EmailTestMessage_Edit", model)
                .Location(l => l.Zone("Content", "3").Card(EmailLocalizationSources.Message, "30")));
    }

    public override async Task<IDisplayResult> UpdateAsync(EmailTestViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Provider,
            m => m.To,
            m => m.From,
            m => m.Cc,
            m => m.Bcc,
            m => m.ReplyTo,
            m => m.Subject,
            m => m.Body);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates.
    protected override void BuildPrefix(EmailTestViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
