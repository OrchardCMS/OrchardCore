# Writing UI text

Every label, button, title and message in Orchard Core follows the same casing rules, so the admin reads the same way on every screen, in every module. This page is the standard to follow when you add or change a localized string (`S["..."]`, `T["..."]`, `H["..."]`, `LocalizationSource.Create(...)`, or a string in a Razor view or Liquid template), in code, recipes, themes and documentation.

## The two casings

| Casing | What it looks like | Example |
| --- | --- | --- |
| **Title Case** | The first and the last word, and every other word except the small ones listed below, start with a capital letter. | `Content Types`, `Edit Content Type - {0}` |
| **Sentence case** | Only the first word and proper nouns, product names and acronyms start with a capital letter. | `Display name`, `Add to deployment plan` |

In Title Case, write these words in lowercase unless they are the first or the last word: *a, an, the, and, but, or, nor, as, at, by, for, from, in, of, on, to, with, vs*. A hyphenated word is capitalized on both sides (`Two-Factor Authentication`).

## Where each casing applies

| Use Title Case for | Use sentence case for |
| --- | --- |
| Breadcrumb items | Admin menu items (**Remote clients**) |
| Page titles and headings, including modal and dialog titles | Buttons and submit actions (**Save**, **Add widget**) |
| Names of things that act as titles: workflow activities and events, deployment steps | Links and dropdown actions (**Edit nodes**) |
| | Field labels, checkbox and radio labels (**Display name**) |
| | Select options, tab names and card titles (**Sender**) |
| | Table column headers (**Content item ID**) |
| | Tooltips, placeholders, hints, descriptions (**Exports the admin settings.**) |
| | Messages, notifications and validation errors |
| | Permission descriptions (**Manage admin settings**) |

A string that is a whole sentence (a hint, a description, a message) is always in sentence case, whatever it is placed in, and ends with a period. Labels, buttons, menu items and titles don't end with a period.

## Acronyms, proper nouns and placeholders

Keep the casing of acronyms, product names and technical terms in both casings: `URL`, `API`, `HTML`, `JSON`, `SQL`, `HTTP`, `ID`, `SMS`, `OpenID Connect`, `Azure AI Search`, `Elasticsearch`, `Lucene`, `GraphQL`, `JavaScript`, `GitHub`, `Liquid`, `Razor`, `Orchard Core`.

- Write **API key**, **Link URL** and **Client ID**, never *Api key*, *Link Url* or *Client Id*.
- Write **JavaScript**, never *Javascript*.
- Write "and", never an ampersand (`&`, `&amp;`): `Save and configure`, not `Save & Configure`. A product or proper name that contains one is the only exception.
- Leave placeholders (`{0}`), HTML and format strings as they are. In a Title Case string, a placeholder keeps its position: `Edit Content Type - {0}`.

## Naming other parts of the screen

A text sometimes refers to another menu, tab, button, page, card, field, option, outcome or feature. Write its exact on-screen text in single quotes, so a word such as *New* or *Search* isn't read as ordinary text.

- Write **Display 'New' menu**, never *Display New menu* or *Display new menu*, which can't be told apart from a plain sentence.
- Write **Enable it on the 'Workflow' tab** and **Click the 'Manage dashboard' button**.
- Quote the text as it appears on screen, in the casing of the place that shows it.
- Quote only names. A generic noun stays lowercase and unquoted: **the admin menu**, **the display name can't be empty**. Capitalizing it in the middle of a sentence (*The Display Name can't be empty*) is wrong.
- Don't quote a link that is already marked up, or text in bold or code.

## Examples

| Place | Don't | Do |
| --- | --- | --- |
| Admin menu item | `Remote Clients` | `Remote clients` |
| Breadcrumb | `Create a new scope` | `Create a New Scope` |
| Page heading | `Change password` | `Change Password` |
| Button | `Add Widget` | `Add widget` |
| Link | `Edit Nodes` | `Edit nodes` |
| Field label | `Display All Content Types` | `Display all content types` |
| Select option | `Checkbox List` | `Checkbox list` |
| Column header | `Content Item Id` | `Content item ID` |
| Permission | `Manage Media Profiles` | `Manage media profiles` |
| Workflow activity | `Create content task` | `Create Content Task` |
| Field label naming a menu | `Display New menu` | `Display 'New' menu` |
| Hint naming a tab | `Enable it on the Workflow tab.` | `Enable it on the 'Workflow' tab.` |
| Validation error | `The Display Name can't be empty.` | `The display name can't be empty.` |
| Acronym in a hint | `The url of the link.` | `The URL of the link.` |

## Applying the standard

- Write each string with the casing of the place where it is displayed. When the same words appear in two places, such as the **Content types** menu item and the **Content Types** heading of a deployment step, each follows its own rule.
- Use the same words in the menu item, the breadcrumb and the page title of a screen, so that the three read alike. They follow the menu item, so they are in sentence case. The other breadcrumbs and titles stay in Title Case.
- Regenerate the translation templates (`.pot` files) after changing a string, and commit the files that change: `dotnet build OrchardCore.slnx -p:UpdateLocalizationCatalogs=true`.
- Documentation quotes the labels exactly as they appear on screen, in bold: write **Add widget**, not "Add Widget". See [Contributing documentation](contributing-documentation.md).
- Pull requests that add or change UI text are reviewed against this page.
