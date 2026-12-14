namespace OrchardCore.Localization;

/// <summary>
/// Untranslated categories, commands and labels that have the same meaning across modules.
/// </summary>
/// <remarks>
/// Reuse these sources instead of declaring the same text in each module, so that it is translated once.
/// Keep vocabulary tied to a feature in the project that owns it, even when other modules extend that feature.
/// The root sources use the PO context <c>OrchardCore.Localization.CommonLocalizationSources</c>.
/// Nested classes separate meanings that have the same English text. Property names and translator notes
/// alone do not distinguish translations: the source type and value identify a PO entry.
/// Resolve sources with the current tenant's localizer factory; never cache translated values statically.
/// Declare module-specific strings in an internal class of that module, and keep view-specific strings
/// in the view's localizer.
/// </remarks>
public static class CommonLocalizationSources
{
    /// <summary>The "Configuration" category for application configuration, such as site settings and deployment steps that export settings.</summary>
    public static readonly LocalizationSource Configuration = LocalizationSource.Create("Configuration", typeof(CommonLocalizationSources),
        note: "Category noun for application configuration and configuration deployment steps.");

    /// <summary>The "Content" category for site content, such as layers and shortcode templates, not the body of a field or message.</summary>
    public static readonly LocalizationSource Content = LocalizationSource.Create("Content", typeof(CommonLocalizationSources),
        note: "Category noun for site content, such as layers and shortcode templates; not a field value or message body.");

    /// <summary>The "Content Management" category for managing site content, such as content definitions and media profiles.</summary>
    public static readonly LocalizationSource ContentManagement = LocalizationSource.Create("Content Management", typeof(CommonLocalizationSources),
        note: "Category for managing site content, including deployment of content definitions and media profiles.");

    /// <summary>The "Development" category for developer tools, such as placements and admin templates.</summary>
    public static readonly LocalizationSource Development = LocalizationSource.Create("Development", typeof(CommonLocalizationSources),
        note: "Category noun for developer tools and related deployment steps, such as placements and admin templates.");

    /// <summary>The "Infrastructure" category for application infrastructure, such as feature and tenant feature profile deployment.</summary>
    public static readonly LocalizationSource Infrastructure = LocalizationSource.Create("Infrastructure", typeof(CommonLocalizationSources),
        note: "Category noun for application infrastructure and related deployment steps, such as features and tenant feature profiles.");

    /// <summary>The "Search" category noun, for example in the navigation for Lucene and Elasticsearch indexes. Use <see cref="Commands.Search"/> for a search command.</summary>
    public static readonly LocalizationSource Search = LocalizationSource.Create("Search", typeof(CommonLocalizationSources),
        note: "Category noun for search functionality, such as Lucene and Elasticsearch indexes; not a command.");

    /// <summary>The "Security" category for application security, such as role and rate limit policy deployment.</summary>
    public static readonly LocalizationSource Security = LocalizationSource.Create("Security", typeof(CommonLocalizationSources),
        note: "Category noun for application security and related deployment steps, such as roles and rate limit policies.");

    /// <summary>The "SEO" tab of the content item editor, which the SEO meta and sitemap parts share.</summary>
    public static readonly LocalizationSource Seo = LocalizationSource.Create("SEO", typeof(CommonLocalizationSources),
        note: "Abbreviation of search engine optimization, the name of the content item editor tab that the SEO meta and sitemap parts share.");

    /// <summary>The "Settings" heading for configuration menus, editor sections and categories, such as Audit Trail navigation and Autoroute options.</summary>
    public static readonly LocalizationSource Settings = LocalizationSource.Create("Settings", typeof(CommonLocalizationSources),
        note: "Plural noun heading for configuration settings, such as the Audit Trail settings menu and the Autoroute settings card.");

    /// <summary>The "General" heading for an editor's general settings, such as when editing an admin menu or a background task.</summary>
    public static readonly LocalizationSource General = LocalizationSource.Create("General", typeof(CommonLocalizationSources),
        note: "Standalone heading for general settings, such as in the admin menu and background task editors.");

    /// <summary>The "Cancel" command that dismisses an editor or dialog without accepting changes, such as in the admin menu editor or the dashboard delete confirmation. Use <see cref="RunningOperations.Cancel"/> to stop execution.</summary>
    public static readonly LocalizationSource Cancel = LocalizationSource.Create("Cancel", typeof(CommonLocalizationSources),
        note: "Command to dismiss an editor or dialog without accepting changes, such as the admin menu editor or dashboard delete confirmation; not to stop a running operation.");

    /// <summary>The "Delete" command that deletes an entity, such as a content item or admin menu, including a bulk action or confirmation title.</summary>
    public static readonly LocalizationSource Delete = LocalizationSource.Create("Delete", typeof(CommonLocalizationSources),
        note: "Command to delete one or more entities, such as content items or admin menus; also used as the confirmation dialog title.");

    /// <summary>The "Edit" command that opens an existing entity's editor, such as for an admin menu or a background task.</summary>
    public static readonly LocalizationSource Edit = LocalizationSource.Create("Edit", typeof(CommonLocalizationSources),
        note: "Command to open the editor of an existing entity, such as an admin menu or background task.");

    /// <summary>The "Save" command that persists editor changes, such as in the admin menu and background task editors.</summary>
    public static readonly LocalizationSource Save = LocalizationSource.Create("Save", typeof(CommonLocalizationSources),
        note: "Command to persist changes made in an editor, such as changes to an admin menu or background task.");

    /// <summary>The "Save and continue" command that saves changes and stays in the editor, such as when editing a content type or a role.</summary>
    public static readonly LocalizationSource SaveAndContinue = LocalizationSource.Create("Save and continue", typeof(CommonLocalizationSources),
        note: "Command to save changes and continue editing the same entity, such as a content type or role.");

    /// <summary>The "Actions" heading for commands on items, such as in the admin menu and background task lists. Not the label for action names defined by a workflow user task.</summary>
    public static readonly LocalizationSource Actions = LocalizationSource.Create("Actions", typeof(CommonLocalizationSources),
        note: "Plural noun for a menu, toolbar or column of commands on items, such as admin menus and background tasks; not workflow user-task action names.");

    /// <summary>The "Save actions" accessible label for a group of save commands, such as in the content type and media profile editors.</summary>
    public static readonly LocalizationSource SaveActions = LocalizationSource.Create("Save actions", typeof(CommonLocalizationSources),
        note: "Accessible label for a button group offering save commands, such as in the content type and media profile editors.");

    /// <summary>The "Toggle Dropdown" accessible command that opens or closes a dropdown, such as the publishing actions or media profile save actions.</summary>
    public static readonly LocalizationSource ToggleDropdown = LocalizationSource.Create("Toggle Dropdown", typeof(CommonLocalizationSources),
        note: "Accessible command label for opening or closing a dropdown menu, such as a content item's publishing actions or a media profile's save actions.");

    /// <summary>The "Status" heading for an entity's state or an operation's execution state, such as in the content item and data pipeline run lists.</summary>
    public static readonly LocalizationSource Status = LocalizationSource.Create("Status", typeof(CommonLocalizationSources),
        note: "Noun heading for an entity's current state or an operation's execution state, such as for a content item or pipeline run; not an HTTP status code.");

    /// <summary>The "See documentation" link that opens documentation for the current feature, such as Liquid or media settings.</summary>
    public static readonly LocalizationSource SeeDocumentation = LocalizationSource.Create("See documentation", typeof(CommonLocalizationSources),
        note: "Link to open documentation about the current feature or editor, such as Liquid or media settings.");

    /// <summary>The "Ok" command that confirms a dialog, such as deleting a dashboard or marking notifications as read.</summary>
    public static readonly LocalizationSource Ok = LocalizationSource.Create("Ok", typeof(CommonLocalizationSources),
        note: "Dialog confirmation command, such as deleting a dashboard or marking notifications as read.");

    /// <summary>The "Yes" affirmative response to a confirmation question, such as discarding a content draft or cancelling a data pipeline run. Use <see cref="BooleanValues.Yes"/> for a boolean value.</summary>
    public static readonly LocalizationSource Yes = LocalizationSource.Create("Yes", typeof(CommonLocalizationSources),
        note: "Affirmative response to a confirmation question, such as discarding a content draft or cancelling a data pipeline run.");

    /// <summary>The "No" negative response to a confirmation question, such as discarding a content draft or cancelling a data pipeline run. Use <see cref="BooleanValues.No"/> for a boolean value.</summary>
    public static readonly LocalizationSource No = LocalizationSource.Create("No", typeof(CommonLocalizationSources),
        note: "Negative response to a confirmation question, such as discarding a content draft or cancelling a data pipeline run.");

    /// <summary>The singular "Content item" noun for an Orchard content entity, such as in the template inspector or on data pipeline columns.</summary>
    public static readonly LocalizationSource ContentItem = LocalizationSource.Create("Content item", typeof(CommonLocalizationSources),
        note: "Singular noun for an Orchard content entity, such as in the template inspector or on data pipeline columns.");

    /// <summary>The plural "Content types" noun for Orchard content-type definitions in sentence case, such as in content deployment and indexing settings.</summary>
    public static readonly LocalizationSource ContentTypes = LocalizationSource.Create("Content types", typeof(CommonLocalizationSources),
        note: "Plural noun for Orchard content-type definitions, such as in content deployment and indexing settings.");

    /// <summary>The title-case "Content Types" noun for Orchard content-type definitions, such as in Content Management navigation and content picker settings. Use <see cref="ContentTypes"/> for sentence case.</summary>
    public static readonly LocalizationSource ContentTypesTitle = LocalizationSource.Create("Content Types", typeof(CommonLocalizationSources),
        note: "Title-case plural noun for Orchard content-type definitions, such as in Content Management navigation and content picker settings.");

    /// <summary>The "Name" label for an entity's name, such as a template, role or admin menu. Use <see cref="TechnicalNames.Name"/> for a technical identifier. Not a username.</summary>
    public static readonly LocalizationSource Name = LocalizationSource.Create("Name", typeof(CommonLocalizationSources),
        note: "Noun label for the name of an entity, such as a template, role, tenant, menu, file or pipeline; not a user's name or a technical field identifier.");

    /// <summary>The "Standard" option for a default content-part or field editor, such as for an Alias part or Boolean field. Use <see cref="DisplayModes.Standard"/> for a display mode.</summary>
    public static readonly LocalizationSource StandardEditor = LocalizationSource.Create("Standard", typeof(CommonLocalizationSources),
        note: "Option selecting the default editor of a content part or field, such as an Alias part or Boolean field; not a display mode or form validation option.");

    /// <summary>The "Enabled" state of an entity or feature, such as a background task or admin menu. Use <see cref="BooleanFields.Enabled"/> for a boolean field label.</summary>
    public static readonly LocalizationSource EnabledState = LocalizationSource.Create("Enabled", typeof(CommonLocalizationSources),
        note: "Standalone state of an enabled entity or feature, such as a background task or admin menu; not a boolean field caption or past event.");

    /// <summary>The "Disabled" state of an entity or feature, such as a data pipeline or installed feature. Not a boolean field label or a past event.</summary>
    public static readonly LocalizationSource DisabledState = LocalizationSource.Create("Disabled", typeof(CommonLocalizationSources),
        note: "Standalone state of a disabled entity or feature, such as a data pipeline or installed feature; not a boolean field caption or past event.");

    /// <summary>The "Remove" command that removes a selection or relationship, such as clearing a content picker selection or removing a link from an admin menu. Use <see cref="Commands.Remove"/> for deletion.</summary>
    public static readonly LocalizationSource Remove = LocalizationSource.Create("Remove", typeof(CommonLocalizationSources),
        note: "Command to remove a selection, relationship or editor row without deleting the referenced entity, such as removing a selection from a content picker or a link from an admin menu.");

    /// <summary>Command meanings that differ from the root categories or relationship labels.</summary>
    public static class Commands
    {
        /// <summary>The "Search" command or prompt to enter search terms, such as in the audit trail or the background task list. Use <see cref="CommonLocalizationSources.Search"/> for the search category.</summary>
        public static readonly LocalizationSource Search = LocalizationSource.Create("Search", typeof(Commands),
            note: "Command to perform a search, or the prompt on a search box, such as in the audit trail or background task list; not the search category or an HTML input type.");

        /// <summary>The "Remove" command that deletes a record or credential, such as a notification or a passkey. Use <see cref="CommonLocalizationSources.Remove"/> for deselection.</summary>
        public static readonly LocalizationSource Remove = LocalizationSource.Create("Remove", typeof(Commands),
            note: "Command to delete a stored record or credential, such as a notification, tenant, run or passkey; not merely to deselect it.");
    }

    /// <summary>Commands for cancelling execution, separate from dismissing an editor or dialog.</summary>
    public static class RunningOperations
    {
        /// <summary>The "Cancel" command that stops execution, for example of a running workflow or data pipeline. Use <see cref="CommonLocalizationSources.Cancel"/> to dismiss an editor or dialog.</summary>
        public static readonly LocalizationSource Cancel = LocalizationSource.Create("Cancel", typeof(RunningOperations),
            note: "Command to stop execution, for example of a running workflow or data pipeline; not to dismiss an editor or dialog.");
    }

    /// <summary>Boolean values, separate from answers to confirmation questions.</summary>
    public static class BooleanValues
    {
        /// <summary>The "Yes" value for a true boolean, such as in background task details or a data pipeline filter. Not a dialog confirmation.</summary>
        public static readonly LocalizationSource Yes = LocalizationSource.Create("Yes", typeof(BooleanValues),
            note: "Value representing true, such as in background task details or a data pipeline filter; not a dialog response.");

        /// <summary>The "No" value for a false boolean, such as in background task details or a data pipeline filter. Not a dialog response.</summary>
        public static readonly LocalizationSource No = LocalizationSource.Create("No", typeof(BooleanValues),
            note: "Value representing false, such as in background task details or a data pipeline filter; not a dialog response.");
    }

    /// <summary>Captions of boolean fields, separate from states and past events.</summary>
    public static class BooleanFields
    {
        /// <summary>The "Enabled" caption of a boolean field, such as the checkbox in the sitemap editor or the toggle in the workflow editor.</summary>
        public static readonly LocalizationSource Enabled = LocalizationSource.Create("Enabled", typeof(BooleanFields),
            note: "Caption of a boolean field indicating whether something is enabled, such as in the sitemap and workflow editors; not a current-state badge or past event.");
    }

    /// <summary>Labels of technical identifiers, separate from entity names.</summary>
    public static class TechnicalNames
    {
        /// <summary>The "Name" label for a technical identifier, such as a workflow variable, a data pipeline HTTP header or an OpenID scope.</summary>
        public static readonly LocalizationSource Name = LocalizationSource.Create("Name", typeof(TechnicalNames),
            note: "Noun label for a technical identifier, such as a workflow variable, a data pipeline HTTP header or an OpenID scope; not an entity's name.");
    }

    /// <summary>Content display-mode options, separate from editor options.</summary>
    public static class DisplayModes
    {
        /// <summary>The "Standard" option selecting the default display mode of a content part or field, such as an HTML Body part or Media field.</summary>
        public static readonly LocalizationSource Standard = LocalizationSource.Create("Standard", typeof(DisplayModes),
            note: "Option selecting the default display mode of a content part or field, such as an HTML Body part or Media field; not its editor or form validation.");
    }
}
