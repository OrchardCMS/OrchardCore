---
title: Translate content
description: Make a multilingual site - choose its cultures, translate content items, add a language picker, and translate the names and texts shown in the admin.
technical_manual:
  - reference/modules/Localize/README.md
  - reference/modules/ContentLocalization/README.md
  - reference/modules/DataLocalization/README.md
  - topics/localize/README.md
---

# Translate content

Orchard Core can run a site in several languages. A **culture** is a language, optionally with a region: `en-US` (English, United States), `fr-FR` (French, France), `fr` (French). You choose the cultures the site supports, then translate each content item into them. Visitors switch language with a culture picker, and editors can work in the admin in their own language.

This page covers every localization screen. For a step-by-step walkthrough, see [Build a multilingual site](../use-cases/multilingual-site.md).

| | |
| --- | --- |
| **Menu** | **Settings → Localization → Cultures**, **Settings → Localization → Content culture**, **Settings → Localization → Content culture picker**, **Settings → Localization → Dynamic translations**, **Settings → Localization → UI translations** |
| **Permission** | *Manage supported culture*; *Localize content for others*, *Localize own content*; *Manage ContentCulturePicker settings*; *View dynamic translations and statistics*, *Manage all dynamic translations*, *Manage ... translations* (one per culture); *View UI translations*, *Manage all UI translations*, *Manage ... UI translations* (one per culture) |
| **Feature** | **Localization** (`OrchardCore.Localization`), **Content Localization** (`OrchardCore.ContentLocalization`), **Content Culture Picker** (`OrchardCore.ContentLocalization.ContentCulturePicker`), **Admin Culture Picker** (`OrchardCore.Localization.AdminCulturePicker`), **Content Language Header** (`OrchardCore.Localization.ContentLanguageHeader`), **Data Localization** (`OrchardCore.DataLocalization`), **UI Localization Overrides** (`OrchardCore.DataLocalization.UI`), **Localized Content Item Sitemaps** (`OrchardCore.ContentLocalization.Sitemaps`) |

## Choose the site's cultures

![The Cultures settings](images/cultures.webp)

1. Open **Settings → Localization → Cultures**.
2. Pick a culture in the drop-down list under the table, for example `fr-FR (French (France))`, and click **Add culture**. Repeat for each language.
3. Choose the **Default culture** with the radio button in its row.
4. To remove a culture, click the trash button (**Remove culture**) in its row.
5. Click **Save**.

| Field | What it does |
| --- | --- |
| **Define which cultures are supported by the site.** | Required. The table of supported cultures. At least one is needed. |
| **Default culture** | The culture used when no other one applies, and the culture given to new content items. If you remove the default culture, the first culture in the table becomes the default. |
| **Fall back to parent culture(s)** | When a text has no translation for `fr-CA`, use the `fr` one. |

!!! warning
    Saving restarts the site so the change takes effect. It may be slow to respond for a moment, and a message says *The site has been restarted for the settings to take effect.*

The **Localization** feature also translates the admin screens and the theme's built-in texts into the visitor's culture, using translation files your developer installs. Permission: *Manage supported culture* (**Administrator** by default).

## Make a content type translatable

Only content types with the **Localization** part can be translated. When you turn on the **Content Localization** feature, a message reminds you to add the part and links to the content types.

1. Open **Design → Content definition → Content types** and click **Edit** on the type.
2. Click **Add parts**, tick **Localization** and click **Add selected parts**. The part is added right away; there is nothing else to save.

Every content item of that type now has a culture, the default culture for new items. The content items list shows the culture of each item as a badge with a globe icon.

## Translate a content item

1. Open the content item's editor. It must have been saved at least once.
2. Click **Current Culture: ...** at the top of the editor to open the localization panel.
3. Click a culture with a **+** icon to create that translation (cultures with a pencil icon already have one).
4. The site copies the item into a new content item in that culture and opens its editor, with the message *Localized version of the content created successfully.*
5. Translate the texts and click **Publish** or **Save draft**.

You can also translate from **Content → Content Items**: open the **Localizations** menu on the item's row and click the culture to create (**+**) or edit (pencil).

Each translation is a separate content item, with its own permalink, status and versions, linked to the others of the same *localization set*. If a translation already exists, the site shows *A localization already exists for '...'.* and stays on the item.

| Permission | Who has it by default |
| --- | --- |
| *Localize content for others* | **Administrator**, **Editor** |
| *Localize own content* | **Administrator**, **Editor**, **Author**, **Contributor** |

You also need the permission to edit content items of the type.

## Find items by culture

In **Content → Content Items**, use the **Culture** drop-down to show the items of one culture, or **All cultures**. You can also type `culture:fr-FR` in the search box.

## Let visitors switch language

Turn on the **Content culture picker** feature. When the site has more than one culture, a language menu appears in the top navigation of the site (in themes that show the navigation bar). It lists the other cultures by their native names.

When a visitor picks a culture, the site opens the translation of the page they are on. The picker settings decide what happens when there is no translation.

### Content Culture Picker settings

1. Open **Settings → Localization → Content culture picker**.
2. Set the options and click **Save**.

| Setting | What it does |
| --- | --- |
| **Set cookie** | Remembers the visitor's chosen culture in a cookie. |
| **Homepage redirect** | When the page has no translation in the chosen culture, go to the homepage of that culture instead. |

### Content Culture settings

The **Content culture picker** feature also makes the site use the culture of the content item a visitor opens: opening the French translation of a page shows the whole page (menus, theme texts, dates) in French.

1. Open **Settings → Localization → Content culture**.
2. Tick **Set cookie** to remember that culture in the visitor's cookie, so the next pages they open stay in it.
3. Click **Save**.

Both settings screens need the *Manage ContentCulturePicker settings* permission (**Administrator** and **Editor** by default).

## Let editors switch the admin language

Turn on the **Admin Culture Picker** feature. When the site has more than one culture, a language menu appears in the top bar of the admin. Each editor picks the language of the admin screens for themselves; the choice is remembered in their browser.

To let each user choose their culture in their profile instead, use the **User Localization** feature (`OrchardCore.Users.Localization`). See [Users](../users/users.md).

## Send the language to browsers and search engines

The **Content Language Header** feature has no screen. When it is on, every page the site sends tells browsers and search engines its language (with the `Content-Language` response header). Turn it on from **Tools → Features**.

## Add translations to the sitemap

With the **Localized Content Item Sitemaps** feature on, content item sitemaps list each page in the default culture and link to its translations in the other cultures, so search engines know they are the same page in other languages. See [Sitemaps](../search/sitemaps.md).

## Translate names shown in the admin

**Data Localization** translates texts that people typed into the site rather than texts in the code, such as the display names of content types and of their parts, the display names of content fields, and the texts of admin menu items. For example, a French editor can see *Article de blog* instead of *Blog Post*.

Orchard Core comes with translations of the names that its setup recipes create, such as the content types and fields of the **Blog** and **Agency** recipes, for the languages of its translation packages. A site shows them as soon as the **Localization** feature is on, even without **Data Localization**. These translations are mostly made for a language without a region, such as `fr`: for a culture such as `fr-FR` to use them, check **Fall back to parent culture(s)** in **Settings → Localization → Cultures**. Turn on **Data Localization** to change them, or to translate the names you add.

1. Open **Settings → Localization → Dynamic translations**.
2. Pick the **Culture** to translate into.
3. Optionally pick a **Category** (such as the content types or the fields), type in **Search translations**, or tick **Missing only** to show only texts without a translation.
4. Type the translation in the **Translation** column, next to the **Original** text.
5. Click **Save**. **Auto-save** is ticked when the page opens: your changes are then saved two seconds after you stop typing. The bar at the bottom of the page shows how many changes are unsaved, and switching to another culture asks before discarding them.

When the site has no translation of a text, its **Translation** box shows in gray the translation used instead: the one that comes with Orchard Core, or the translation of the parent culture, such as `fr` for `fr-FR`. Type a translation to replace it, or clear yours to go back to it. **Missing only** hides these texts.

Each category shows how many strings it has and how many are translated, counting the ones shown in gray.

### See translation progress

In **Dynamic translations**, click **Actions → Statistics**. The page shows the **Overall progress**, the **Progress by culture** (with a button to edit each culture's translations), and the **Progress by category** for a culture you pick. Click **Edit translations** to go back.

## Change the texts of the admin and the site

**UI translations** changes the translations of the texts in the code of Orchard Core, its modules and its themes, such as buttons, menus, hints and messages, and translates the ones that have no translation yet. Your translations, called overrides, are stored in the site and replace the ones of the translation packages for one culture. Turn on the **UI Localization Overrides** feature to use it.

1. Open **Settings → Localization → UI translations**.
2. Pick the **Culture** to translate into.
3. Find the text: pick an **Assembly** (the module, theme or library the text belongs to), type in **Search translations**, or turn on **Missing only** to show only texts without a translation.
4. Type the translation in the **Translation** column, next to the **Original** text. The text in gray is the translation used when you leave the box empty.
5. Click **Save**. **Auto-save** is on when the page opens: your changes are then saved two seconds after you stop typing.

Some texts need more care:

- **Placeholders** such as `{0}` are replaced by a value when the text is shown. Keep them in your translation, at the place where the value belongs. **Available placeholders** lists them, with what they stand for when it is known.
- **Plural texts** have one box per plural form of the culture, labeled with an example number. Fill all of them, or none.
- **HTML** isn't supported: your translation is plain text, so tags such as `<strong>` are shown as they are typed.

To go back to the translation of Orchard Core, click **Restore fallback** at the end of the row, then **Save**.

### Copy your translations to another site

1. In **UI translations**, pick the **Culture** and click **Actions → Export overrides**. Your browser downloads a PO file with the overrides of that culture.
2. On the other site, open **UI translations**, pick the same **Culture**, and click **Actions → Import overrides…**.
3. Choose the **PO file**, up to 2 MB, and click **Import**.

The import adds the translations of the file to the overrides of the site, and replaces the ones of the same texts. A text without a translation in the file loses its override. When one entry of the file isn't valid, such as a text that the site doesn't have, nothing is imported.

## Translation permissions

**Dynamic translations** and **UI translations** have separate permissions.

These ones are for **Dynamic translations**:

| Permission | What it allows |
| --- | --- |
| *View dynamic translations and statistics* | See the translations and statistics without changing them. Given to **Editor** by default. The page then says you have read-only access. |
| *Manage all dynamic translations* | Translate into every culture. Given to **Administrator** by default. |
| *Manage ... translations* | One permission per supported culture, for example *Manage French (France) translations*: translate into that culture only. |
| *Manage dynamic localizations* | An older permission kept for existing roles. |

These ones are for **UI translations**:

| Permission | What it allows |
| --- | --- |
| *View UI translations* | See and export the translations of every culture, without changing them. The page then says you have read-only access. |
| *Manage all UI translations* | Translate into every culture. Given to **Administrator** by default. |
| *Manage ... UI translations* | One permission per supported culture, for example *Manage French (France) UI translations*: translate into that culture only. |

!!! warning
    The two permissions to manage UI translations are marked **Security critical**, as they allow changing the texts of the whole admin. Give them only to people you trust.

!!! example "See it in practice"
    [Run a multilingual site](../use-cases/multilingual-site.md) walks through this step by step.

## Videos

This video makes your site multilingual by adding cultures.

<!-- video:localization-cultures -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/P4hxFHWEy9I" title="Cultures: Make Your Site Multilingual" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video translates your content items.

<!-- video:content-localization -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/PwSZisXmZ18" title="Content Localization: Translate Your Content Items" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video lets visitors switch languages with the content culture picker.

<!-- video:content-culture-picker -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/nYACOGIK6Dc" title="Content Culture Picker: Let Visitors Switch Languages" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video adds the admin culture picker and sends the Content-Language header.

<!-- video:admin-culture-and-language-header -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/lipnVuOQ3yM" title="Admin Culture Picker and the Content-Language Header" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video translates content type names and other site data.

<!-- video:data-localization -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/E3XMB-lN80Q" title="Dynamic Translations: Translate Type Names and Other Site Data" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
