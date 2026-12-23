#:package Microsoft.Playwright
#:package NetVips
#:package NetVips.Native
// Playwright serializes JSON with reflection, which file-based apps turn off unless PublishAot is false.
#:property PublishAot=false

// Takes the screenshots of the documentation from a running Orchard Core site.
//
// Each entry of 'shots' names an image of the docs, most under src/docs/user-manual/, and the admin page it shows. Run
// the script again whenever a screen changes, and commit the images that change.
//
// The site must be set up with the Blog recipe, with an 'admin' account and the features the pages describe turned on,
// and with "Display titles in top bar" checked and the "Menu" actions layout in Settings > Admin (see "Screenshots" in
// src/docs/contributing/contributing-documentation.md). A guide that sets up a site of its own is taken in a tenant of
// 'tenants', or on another site of 'sites' with --site; the comment above its shots says what the site must hold.
//
// Usage, from the root of the repository, with only the .NET SDK installed:
//     dotnet run .scripts/docs/screenshots.cs -- --url http://localhost:5000 --password <admin password> [--site <site>] [--only <name> ...]
//
// The script uses the Microsoft Edge installed on the machine. Pass '--browser chrome' to use Google Chrome, or
// '--browser chromium' to use the Chromium of Playwright, which is downloaded the first time.

using Microsoft.Playwright;
using NetVips;
using static Steps;

const string Usage =
    "Usage: dotnet run .scripts/docs/screenshots.cs -- [--url <address>] [--site <site>] [--user <name>] [--password <password>] " +
    "[--browser msedge|chrome|chromium] [--only <name> ...]";

const int Width = 1280;
const int Height = 800;
const int MaxHeight = 1600;
const int Quality = 82;
// The admin theme's default scheme, picked for every page whatever the site's default scheme is.
const string Scheme = "gray";

// The sites the shots are taken from, each with its own App_Data, picked with --site.
string[] sites =
[
    // The Blog recipe site described above.
    "blog",
    // A site set up with the Headless site recipe, named BlazorCMS, as in the 'Create a Blazor CMS' guide.
    "blazor",
];

// The tenants of a site that shots are taken in, with their URL prefix. Each is set up with the 'admin' account, and
// with "Display titles in top bar" and the "Menu" actions layout in Settings > Admin.
var tenants = new Dictionary<string, string>
{
    // Blog site: the 'Microsoft Entra ID integration' guide, set up with the Blog recipe.
    ["EntraId"] = "entra-id",
    // Blog site: the 'Decoupled CMS' guide, set up with the Blank site recipe.
    ["Decoupled"] = "decoupled",
    // Blog site: the admin theme page, set up with the Blog recipe, with "Horizontal form layout" checked on the Gray scheme.
    ["Horizontal"] = "horizontal",
    // Blazor site: the tenant the 'Create a Blazor CMS' guide creates, set up with the Headless site recipe.
    ["FirstTenant"] = "tenant01",
};

// The results of the search page of TheBlogTheme, under its banner.
Func<IPage, Task>[] searchResults = [Scroll("input[name='Terms']", "start")];

// The screenshots to take: see the 'Shot' class for their options, and the 'Steps' class for the actions that prepare a page.
// A guide that goes through several steps shows the site at each step: its shots are listed in the order of the guide,
// and the comment above a group says what the site must hold, so a group can be taken again with --only.
Shot[] shots =
[
    // Getting started
    new("getting-started/images/dashboard.webp", "/Admin"),
    new("getting-started/images/content-list.webp", "/Admin/Contents/ContentItems"),
    new("getting-started/images/features.webp", "/Admin/Features"),
    new("getting-started/images/feature-details.webp", "/Admin/Features")
    {
        Steps = [Click(".feature-details-button[data-feature-id='OrchardCore.Forms']"), Wait(800)],
    },
    new("getting-started/images/role-editor.webp", "/Admin/Roles/Edit/Editor"),
    new("getting-started/images/login.webp", "/Login") { Anonymous = true },
    new("getting-started/images/edit-profile.webp", "/Admin/Users/Edit"),
    new("getting-started/images/change-password.webp", "/Admin") { Steps = [Follow("a:has-text('Change password')")] },
    // Needs a tenant that isn't set up yet: its Setup link carries the setup token.
    new("getting-started/images/setup.webp", "/Admin/Tenants") { Steps = [Follow("a:has-text('Setup')")] },
    // Write and publish
    new("content/images/content-items.webp", "/Admin/Contents/ContentItems"),
    new("content/images/create-article.webp", "/Admin/Contents/ContentTypes/Article/Create"),
    new("content/images/blog-post-editor.webp", "/Admin/Contents/ContentTypes/BlogPost/Create") { FullPage = true },
    new("content/images/page-editor.webp", "/Admin/Contents/ContentTypes/Page/Create"),
    new("content/images/editor-buttons.webp", "/Admin/Contents/ContentTypes/Article/Create") { FullPage = true },
    new("content/images/content-types.webp", "/Admin/ContentTypes/List"),
    new("content/images/edit-content-type.webp", "/Admin/ContentTypes/Edit/BlogPost"),
    new("content/images/add-parts.webp", "/Admin/ContentTypes/AddPartsTo/Article"),
    new("content/images/add-field.webp", "/Admin/OrchardCore.ContentTypes/Admin/AddFieldTo/Article"),
    new("content/images/blog-items.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=Blog")
    {
        Steps = [Follow("a:has-text('Blog Post Items')")],
    },
    new("content/images/taxonomy.webp", "/Admin/Contents/ContentItems/Taxonomy") { Steps = [Follow("a[href*='/Edit']:has-text('Edit')")] },
    new("content/images/cultures.webp", "/Admin/Settings/localization"),
    new("content/images/audit-trail.webp", "/Admin/AuditTrail"),
    new("content/images/audit-trail-settings.webp", "/Admin/Settings/AuditTrail"),
    new("content/images/social-meta-settings.webp", "/Admin/Settings/SocialMetaSettings"),
    new("content/images/robots.webp", "/Admin/Settings/robotsSettings") { FullPage = true },
    // Media
    new("media/images/media-library.webp", "/Admin/Media") { Steps = [Wait(1500)] },
    new("media/images/media-profiles.webp", "/Admin/MediaProfiles"),
    new("media/images/media-options.webp", "/Admin/Media/Options"),
    new("media/images/media-cache.webp", "/Admin/MediaCache"),
    // Search and discovery
    new("search/images/queries.webp", "/Admin/Queries/Index"),
    new("search/images/run-sql-query.webp", "/Admin/Queries/Sql/Query"),
    new("search/images/run-lucene-query.webp", "/Admin/Lucene/query"),
    new("search/images/indexes.webp", "/Admin/indexing"),
    new("search/images/site-search-settings.webp", "/Admin/Settings/search"),
    new("search/images/sitemaps.webp", "/Admin/Sitemaps/List"),
    new("search/images/sitemaps-cache.webp", "/Admin/SitemapsCache/List"),
    new("search/images/blog-feed.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=Blog")
    {
        FullPage = true,
        Steps = [Follow("a[href*='/Edit']:has-text('Edit')")],
    },
    // Design
    new("design/images/themes.webp", "/Admin/Themes"),
    new("design/images/layers.webp", "/Admin/Layers"),
    new("design/images/zones.webp", "/Admin/Settings/zones"),
    new("design/images/templates.webp", "/Admin/Templates"),
    new("design/images/create-template.webp", "/Admin/Templates/Create"),
    new("design/images/placements.webp", "/Admin/Placements"),
    new("design/images/shortcodes.webp", "/Admin/Shortcodes"),
    new("design/images/menu.webp", "/Admin/Contents/ContentItems/Menu") { Steps = [Follow("a[href*='/Edit']:has-text('Edit')")] },
    new("design/images/admin-menus.webp", "/Admin/AdminMenu/List"),
    new("design/images/dashboard.webp", "/Admin"),
    // Forms and automation
    new("forms-and-automation/images/workflows.webp", "/Admin/Workflows/Types"),
    new("forms-and-automation/images/workflow-designer.webp", "/Admin/Workflows/Types")
    {
        Steps = [Follow("a[href*='/Workflows/Types/Edit/']"), Wait(1500)],
    },
    new("forms-and-automation/images/data-pipelines.webp", "/Admin/DataPipelines"),
    new("forms-and-automation/images/data-pipeline-runs.webp", "/Admin/DataPipelines/Runs"),
    new("forms-and-automation/images/shared-links.webp", "/Admin/SharedLinks"),
    new("forms-and-automation/images/notifications.webp", "/Admin/notifications"),
    // Users and access
    new("users/images/users.webp", "/Admin/Users/Index"),
    new("users/images/create-user.webp", "/Admin/Users/Create"),
    new("users/images/roles.webp", "/Admin/Roles/Index"),
    new("users/images/role-editor.webp", "/Admin/Roles/Edit/Editor"),
    new("users/images/user-login-settings.webp", "/Admin/Settings/userLogin"),
    new("users/images/registration-settings.webp", "/Admin/Settings/userRegistration"),
    new("users/images/reset-password-settings.webp", "/Admin/Settings/userResetPassword"),
    new("users/images/microsoft-account.webp", "/Admin/Settings/OrchardCore.Microsoft.Authentication.MicrosoftAccount"),
    new("users/images/google-authentication.webp", "/Admin/Settings/OrchardCore.Google.GoogleAuthentication"),
    new("users/images/github-authentication.webp", "/Admin/Settings/OrchardCore.GitHub.Authentication"),
    new("users/images/openid-server.webp", "/Admin/OpenId/ServerConfiguration"),
    new("users/images/openid-applications.webp", "/Admin/OpenId/Application"),
    new("users/images/openid-scopes.webp", "/Admin/OpenId/Scope"),
    new("users/images/openid-validation.webp", "/Admin/OpenId/ValidationConfiguration"),
    // Site settings
    new("settings/images/general.webp", "/Admin/Settings/general"),
    new("settings/images/admin-settings.webp", "/Admin/Settings/admin"),
    new("settings/images/debugging.webp", "/Admin/Settings/debugging"),
    new("settings/images/email.webp", "/Admin/Settings/email"),
    new("settings/images/email-test.webp", "/Admin/Email/Test"),
    new("settings/images/sms.webp", "/Admin/Settings/sms"),
    new("settings/images/sms-test.webp", "/Admin/sms/test"),
    new("settings/images/security-headers.webp", "/Admin/Settings/SecurityHeaders"),
    new("settings/images/cors.webp", "/Admin/Cors"),
    new("settings/images/recaptcha.webp", "/Admin/Settings/recaptcha"),
    new("settings/images/rate-limits.webp", "/Admin/RateLimits"),
    new("settings/images/reverse-proxy.webp", "/Admin/Settings/ReverseProxy"),
    new("settings/images/google-analytics.webp", "/Admin/Settings/OrchardCore.Google.Analytics"),
    new("settings/images/google-tag-manager.webp", "/Admin/Settings/OrchardCore.Google.TagManager"),
    new("settings/images/meta-app.webp", "/Admin/Settings/OrchardCore.Facebook"),
    new("settings/images/meta-pixel.webp", "/Admin/Settings/facebook-pixel"),
    new("settings/images/secrets.webp", "/Admin/Secrets/Index"),
    new("settings/images/secret-stores.webp", "/Admin/Secrets/Stores/Index"),
    new("settings/images/background-tasks.webp", "/Admin/BackgroundTasks"),
    new("settings/images/url-rewriting.webp", "/Admin/UrlRewriting/Index"),
    new("settings/images/graphiql.webp", "/Admin/GraphQL") { Steps = [Wait(2000)] },
    // Administration
    new("administration/images/deployment-plans.webp", "/Admin/DeploymentPlan/Index"),
    new("administration/images/package-import.webp", "/Admin/DeploymentPlan/Import/Index"),
    new("administration/images/json-import.webp", "/Admin/DeploymentPlan/Import/Json"),
    new("administration/images/recipes.webp", "/Admin/Recipes"),
    new("administration/images/recipe-details.webp", "/Admin/Recipes")
    {
        Steps = [Click(".recipe-details-button[data-recipe-key$='media-api-standalone.recipe.json']"), Wait(800)],
    },
    new("administration/images/remote-clients.webp", "/Admin/Deployment/RemoteClient/Index"),
    new("administration/images/remote-instances.webp", "/Admin/Deployment/RemoteInstance/Index"),
    new("administration/images/tenants.webp", "/Admin/Tenants"),
    new("administration/images/create-tenant.webp", "/Admin/Tenants/Create"),
    new("administration/images/feature-profiles.webp", "/Admin/TenantFeatureProfiles"),
    // Needs the 'Remote Management CLI' feature, with remote management and the command line client enabled.
    new("administration/images/remote-management.webp", "/Admin/RemoteManagement"),
    // Technical Manual: Secrets. Needs a secret to list and edit.
    new("../reference/modules/Secrets/images/features-secrets.webp", "/Admin/Features")
    {
        Steps = [Fill("#search-box", "Secrets"), Wait(500)],
    },
    new("../reference/modules/Secrets/images/admin-menu.webp", "/Admin/Secrets/Index") { Steps = [Scroll("#left-nav li.current")] },
    new("../reference/modules/Secrets/images/secrets-list.webp", "/Admin/Secrets/Index"),
    new("../reference/modules/Secrets/images/secret-create.webp", "/Admin/Secrets/Create?type=TextSecret"),
    new("../reference/modules/Secrets/images/secret-edit.webp", "/Admin/Secrets/Index") { Steps = [Follow("a[href*='/Secrets/Edit/']")] },
    // Guide 'Implement a full-text search'. Needs the 'Blog - Lucene Search' recipe of TheBlogTheme.
    new("../guides/implement-fulltext-search/images/lucene-feature.webp", "/Admin/Features")
    {
        Steps = [Fill("#search-box", "Lucene"), Wait(500)],
    },
    new("../guides/implement-fulltext-search/images/indexes.webp", "/Admin/indexing"),
    new("../guides/implement-fulltext-search/images/create-index.webp", "/Admin/indexing/create/Lucene/Content"),
    new("../guides/implement-fulltext-search/images/search-settings.webp", "/Admin/Settings/search"),
    new("../guides/implement-fulltext-search/images/anonymous-role.webp", "/Admin/Roles/Edit/Anonymous")
    {
        Steps = [Type("#search-box", "index"), Wait(500)],
    },
    new("../guides/implement-fulltext-search/images/search-feature.webp", "/Admin/Features")
    {
        Steps = [Fill("#search-box", "frontend search"), Wait(500)],
    },
    new("../guides/implement-fulltext-search/images/search-page.webp", "/search?Terms=man") { Anonymous = true, Steps = searchResults },
    new("../guides/implement-fulltext-search/images/blog-post-full-text.webp", "/Admin/ContentTypes/Edit/BlogPost")
    {
        Steps = [Check("#ContentTypeDefinition_IncludeFullTextTemplate"), Scroll("#ContentTypeDefinition_IncludeFullTextTemplate")],
    },
    // Guide 'Lucene query syntax'. Needs the search of the guide above, and the blog posts 'Lucenes Lorem' (subtitle
    // 'What is Lorem Ipsum?', the Lorem Ipsum text as body) and 'Getting started with Lucene'.
    new("../guides/lucene-query-syntax/images/operator-and.webp", "/search?Terms=lorem%20and%20man")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    new("../guides/lucene-query-syntax/images/required-operator.webp", "/search?Terms=%2BMan%20explore")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    new("../guides/lucene-query-syntax/images/operator-not.webp", "/search?Terms=Lucene%20NOT%20Lorem")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    new("../guides/lucene-query-syntax/images/prohibition-operator.webp", "/search?Terms=Lucene%20-Lorem")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    new("../guides/lucene-query-syntax/images/match-all.webp", "/search?Terms=*%3A*") { Anonymous = true, Steps = searchResults },
    new("../guides/lucene-query-syntax/images/fuzzy-search.webp", "/search?Terms=Lucen~") { Anonymous = true, Steps = searchResults },
    new("../guides/lucene-query-syntax/images/text-field.webp", "/search?Terms=Subtitle%3AWhat%20is%20Lorem%20Ipsum%3F")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    new("../guides/lucene-query-syntax/images/one-character-wildcard.webp", "/search?Terms=lu%3Fene")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    new("../guides/lucene-query-syntax/images/multi-character-wildcard.webp", "/search?Terms=Lucene*")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    new("../guides/lucene-query-syntax/images/range-searches.webp", "/search?Terms=A%20TO%20P") { Anonymous = true, Steps = searchResults },
    new("../guides/lucene-query-syntax/images/regular-expressions.webp", "/search?Terms=%2Ftype.*ing%3F%2F")
    {
        Anonymous = true,
        Steps = searchResults,
    },
    // Technical Manual: Workflows. Needs the 'Article approval' workflow (Http Request Event 'Article submitted', Notify
    // Task 'Notify the editors', Signal Event 'Wait for approval', Notify Task 'Notify the author', one under the other),
    // run once.
    new("../reference/modules/Workflows/images/workflow-designer.webp", "/Admin/Workflows/Types")
    {
        Steps =
        [
            Follow("a[href*='/Workflows/Types/Edit/']:has-text('Article approval')"),
            Wait(1500),
            Type("#wfd-toolbox-search", "notify"),
            Click(".wfd-node:has(h4:text-is('Notify the author'))"),
            Wait(800),
        ],
    },
    new("../reference/modules/Workflows/images/workflow-instance.webp", "/Admin/Workflows/Types")
    {
        Steps =
        [
            Follow("a[href*='/Instances/Index']:near(a:has-text('Article approval'))"),
            Follow("a[href*='/Workflow/Details/']"),
            Wait(1500),
            Click(".wfd-node:has(h4:text-is('Wait for approval'))"),
            Wait(800),
        ],
    },
    // Technical Manual: Layers. Needs the layer 'This is a Layer', with a Homepage condition.
    new("../reference/modules/Layers/images/create-layer.webp", "/Admin/Layers/Create")
    {
        Steps =
        [
            Fill("input[name='Name']", "This is a Layer"),
            Fill("textarea[name='Description']", "Add a description. Say it is part of an onion or something."),
        ],
    },
    new("../reference/modules/Layers/images/add-widget.webp", "/Admin/Layers")
    {
        Steps = [Click(".layer-zone button.dropdown-toggle"), Wait(300)],
    },
    new("../reference/modules/Layers/images/layer-rules.webp", "/Admin/Layers/Edit?name=This%20is%20a%20Layer")
    {
        Steps = [Scroll("button[data-bs-target='#modalConditions']"), Click("button[data-bs-target='#modalConditions']"), Wait(500)],
    },
    // Technical Manual: Themes. Needs the Project type (Title, a Url text field, Markdown with the Wysiwyg editor), the
    // Portfolio type (Title, Autoroute, a Bag of projects) and the portfolio 'My Projects' at /portfolio with two projects.
    new("../reference/modules/Themes/images/portfolio-page.webp", "/portfolio") { Anonymous = true, FullPage = true },
    new("../reference/modules/Themes/images/new-content-type.webp", "/Admin/ContentTypes/Create")
    {
        Steps = [Type("input[name='DisplayName']", "Project")],
    },
    new("../reference/modules/Themes/images/project-type.webp", "/Admin/ContentTypes/Edit/Project")
    {
        Steps = [Scroll("#fields", "start")],
    },
    new("../reference/modules/Themes/images/portfolio-type.webp", "/Admin/ContentTypes/Edit/Portfolio")
    {
        Steps = [Scroll("#fields", "start")],
    },
    // Topic: Content relationships. Needs the FAQ (a Bag of FAQ items), Product and Bundle (a content picker of products
    // and a price) types, with the items they show, and the 'About us' page with a flow of widgets.
    new("../topics/content-relationships/images/faq-page-editor.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=FAQ")
    {
        Steps = [Follow("a[href*='/Edit']:has-text('Frequently Asked Questions')")],
    },
    new("../topics/content-relationships/images/product-bundle.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=Bundle")
    {
        Steps = [Follow("a[href*='/Edit']:has-text('Space Invaders Christmas Bundle')")],
    },
    new("../topics/content-relationships/images/page-editor-with-flow-part.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=Page")
    {
        FullPage = true,
        Steps = [Follow("a[href*='/Edit']:has-text('About us')")],
    },
    new("../topics/content-relationships/images/blog-posts-list.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=Blog")
    {
        Steps = [Follow("a:has-text('Blog Post Items')")],
    },
    new("../topics/content-relationships/images/blog-post-tags-categories.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=BlogPost")
    {
        Steps = [Follow("a[href*='/Edit']:has-text('Man must explore')"), Scroll("[name$='TagNames'], .tags-editor, [id*='Tags']")],
    },
    new("../topics/content-relationships/images/taxonomy-editor.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=Taxonomy")
    {
        Steps = [Follow("a[href*='/Edit']:has-text('Categories')")],
    },
    // Technical Manual: Forms. Needs the 'Contact Form' page (a Form widget with a validation summary, Name, Email and
    // Message fields, a reCAPTCHA and a Submit! button) and the 'Contact Form Workflow' it posts to.
    new("../reference/modules/Forms/images/contact-form-editor.webp", "/Admin/Contents/ContentItems/?Options.SelectedContentType=Page")
    {
        FullPage = true,
        // The action holds the token of the workflow, shown as a placeholder.
        Steps = [Follow("a[href*='/Edit']:has-text('Contact Form')"), Fill("input[name$='FormPart.Action']", "/workflows/invoke/{token}")],
    },
    new("../reference/modules/Forms/images/contact-form.webp", "/contact-form") { Anonymous = true, Steps = [Scroll("form", "start")] },
    new("../reference/modules/Forms/images/contact-form-workflow.webp", "/Admin/Workflows/Types")
    {
        Steps =
        [
            Follow("a[href*='/Workflows/Types/Edit/']:has-text('Contact Form Workflow')"),
            Wait(1500),
            Click("[data-cy='toolbox-collapse']"),
            Click("[data-cy='panel-collapse']"),
            Click("[data-cy='zoom-fit']"),
            Wait(800),
        ],
    },
    // Guide 'Create a Blazor CMS': the setup screen of a tenant that isn't set up yet, filled in.
    new("../guides/create-blazor-cms/images/setup.webp", "/Admin/Tenants")
    {
        Steps =
        [
            Follow("a:has-text('Setup')"),
            Fill("#SiteName", "BlazorCMS"),
            Click("#recipeButton"),
            Click("a[data-recipe-name='Headless']"),
            Fill("#UserName", "admin"),
            Fill("#Email", "admin@example.com"),
        ],
    },
    // Guides 'Create a CMS application' and 'Decoupled CMS': the setup screen of a tenant that isn't set up yet, filled in.
    new("../guides/create-cms-application/images/setup-screen.webp", "/Admin/Tenants")
    {
        Steps =
        [
            Follow("a:has-text('Setup')"),
            Fill("#SiteName", "MySite"),
            Click("#recipeButton"),
            Click("a[data-recipe-name='Blog']"),
            Fill("#UserName", "admin"),
            Fill("#Email", "admin@example.com"),
        ],
    },
    new("../guides/create-cms-application/images/blog-home-page.webp", "/") { Anonymous = true },
    new("../guides/decoupled-cms/images/setup.webp", "/Admin/Tenants")
    {
        Steps =
        [
            Follow("a:has-text('Setup')"),
            Fill("#SiteName", "My Site"),
            Click("#recipeButton"),
            Click("a[data-recipe-name='Blank']"),
            Fill("#UserName", "admin"),
            Fill("#Email", "admin@example.com"),
        ],
    },
    // Guide 'Decoupled CMS', in a tenant set up with the Blank site recipe, with the Markdown, Alias and Preview features.
    // First with a 'Blog Post' type without parts:
    new("../guides/decoupled-cms/images/new-content-type.webp", "/Admin/ContentTypes/Create")
    {
        Tenant = "Decoupled",
        Steps = [Type("#DisplayName", "Blog Post")],
    },
    new("../guides/decoupled-cms/images/add-content-parts.webp", "/Admin/ContentTypes/AddPartsTo/BlogPost")
    {
        Tenant = "Decoupled",
        Steps =
        [
            Check("li:has(label:text-is('Title')) input[type='checkbox']"),
            Check("li:has(label:text-is('MarkdownBody')) input[type='checkbox']"),
        ],
    },
    // Then with the Title and Markdown Body parts, the Markdown Body using the Wysiwyg editor:
    new("../guides/decoupled-cms/images/edit-content-type.webp", "/Admin/ContentTypes/Edit/BlogPost")
    {
        Tenant = "Decoupled",
        Steps = [Scroll(".ta-content", "end")],
    },
    new("../guides/decoupled-cms/images/edit-markdownbody.webp", "/Admin/ContentTypes/Edit/BlogPost")
    {
        Tenant = "Decoupled",
        Steps = [Follow("a[href*='/ContentParts/MarkdownBodyPart/Edit']")],
    },
    new("../guides/decoupled-cms/images/edit-blogpost.webp", "/Admin/Contents/ContentTypes/BlogPost/Create") { Tenant = "Decoupled" },
    // Then with the Alias part after the Title, the Preview part with the pattern of the guide, and the blog post 'This
    // is a new day' with its generated alias 'this-is-a-new-day':
    new("../guides/decoupled-cms/images/content-items.webp", "/Admin/Contents/ContentItems") { Tenant = "Decoupled" },
    new("../guides/decoupled-cms/images/edit-alias.webp", "/Admin/Contents/ContentItems")
    {
        Tenant = "Decoupled",
        Steps = [Follow("a[href*='/Edit']:has-text('This is a new day')"), Fill("input[name='AliasPart.Alias']", "new-day")],
    },
    new("../guides/decoupled-cms/images/alias-pattern.webp", "/Admin/ContentTypes/Edit/BlogPost")
    {
        Tenant = "Decoupled",
        Steps = [Follow("a[href*='/ContentParts/AliasPart/Edit']")],
    },
    new("../guides/decoupled-cms/images/generated-alias.webp", "/Admin/Contents/ContentItems")
    {
        Tenant = "Decoupled",
        Steps = [Follow("a[href*='/Edit']:has-text('This is a new day')")],
    },
    new("../guides/decoupled-cms/images/preview-pattern.webp", "/Admin/ContentTypes/Edit/BlogPost")
    {
        Tenant = "Decoupled",
        Steps = [Follow("a[href*='/ContentParts/PreviewPart/Edit']")],
    },
    // Guide 'Microsoft Entra ID integration', in a tenant set up with the Blog recipe. Taken before enabling the
    // Microsoft Entra ID Authentication and Users Registration features:
    new("../guides/microsoft-entra-id-integration/images/entra-id-feature.webp", "/Admin/Features")
    {
        Tenant = "EntraId",
        Steps = [Fill("#search-box", "Entra"), Wait(500)],
    },
    new("../guides/microsoft-entra-id-integration/images/users-registration-feature.webp", "/Admin/Features")
    {
        Tenant = "EntraId",
        Steps = [Fill("#search-box", "Registration"), Wait(500)],
    },
    // Then with both features enabled, and the Entra ID settings of the guide, with placeholder ids: the display name
    // 'My Company Microsoft account', the external registration without password, user name or email, and the user name
    // script of the guide.
    new("../guides/microsoft-entra-id-integration/images/entra-id-settings.webp", "/Admin/Settings/OrchardCore.Microsoft.Authentication.AzureAD")
    {
        Tenant = "EntraId",
    },
    new("../guides/microsoft-entra-id-integration/images/registration-settings.webp", "/Admin/Settings/userRegistration")
    {
        Tenant = "EntraId",
    },
    new("../guides/microsoft-entra-id-integration/images/external-registration-settings.webp", "/Admin/Settings/userRegistration")
    {
        Tenant = "EntraId",
        FullPage = true,
        Steps = [Click("[role='tab']:has-text('External Authentication')"), Wait(500)],
    },
    new("../guides/microsoft-entra-id-integration/images/login.webp", "/Login") { Tenant = "EntraId", Anonymous = true },
    new("../reference/modules/Microsoft.Authentication/images/entra-id-login-button.webp", "/Login")
    {
        Tenant = "EntraId",
        Anonymous = true,
    },
    // Technical Manual: Admin theme, in the tenant with the horizontal form layout.
    new("../reference/themes/images/horizontal-form-layout.webp", "/Admin/Contents/ContentTypes/BlogPost/Create")
    {
        Tenant = "Horizontal",
        FullPage = true,
    },
    // Guide 'Integrate Meta plugins'. Needs the Meta Widgets feature.
    new("../guides/integrate-facebook-plugins/images/meta-widgets-feature.webp", "/Admin/Features")
    {
        Steps = [Fill("#search-box", "Meta"), Wait(500)],
    },
    new("../guides/integrate-facebook-plugins/images/meta-app-settings.webp", "/Admin/Settings/OrchardCore.Facebook"),
    new("../guides/integrate-facebook-plugins/images/add-meta-widget.webp", "/Admin/Layers")
    {
        Steps = [Click(":nth-match(.layer-zone button.dropdown-toggle, 2)"), Wait(300)],
    },
    new("../guides/integrate-facebook-plugins/images/meta-quote-widget.webp", "/Admin/Contents/ContentTypes/FacebookQuote/Create?returnUrl=%2FAdmin%2FLayers&LayerMetadata.Zone=Footer&LayerMetadata.Position=11")
    {
        Steps = [Fill("#LayerMetadata_Title", "FB Quote"), Select("#LayerMetadata_LayerMetadata_Layer", "Always")],
    },
    // Guide 'Create a Blazor CMS', on its own site, with the 'Markdown Page' type and the 'ORCHARD CORE' item of the
    // guide. First without the Tenants feature:
    new("../guides/create-blazor-cms/images/content-items.webp", "/Admin/Contents/ContentItems") { Site = "blazor" },
    new("../guides/create-blazor-cms/images/enable-tenants.webp", "/Admin/Features")
    {
        Site = "blazor",
        Steps = [Fill("#search-box", "manage tenants"), Wait(500)],
    },
    // Then with the Tenants feature:
    new("../guides/create-blazor-cms/images/tenants.webp", "/Admin/Tenants") { Site = "blazor" },
    new("../guides/create-blazor-cms/images/first-tenant.webp", "/Admin/Tenants/Create")
    {
        Site = "blazor",
        Steps =
        [
            Fill("#Name", "FirstTenant"),
            Fill("#RequestUrlPrefix", "tenant01"),
            Select("#RecipeName", "Headless"),
            Select("#DatabaseProvider", "Sqlite"),
        ],
    },
    // Then with the tenant FirstTenant, not set up yet:
    new("../guides/create-blazor-cms/images/setup-first-tenant.webp", "/Admin/Tenants") { Site = "blazor" },
    new("../guides/create-blazor-cms/images/setup-screen-first-tenant.webp", "/Admin/Tenants")
    {
        Site = "blazor",
        Steps =
        [
            Follow("a:has-text('Setup')"),
            Fill("#SiteName", "FirstTenant"),
            Fill("#UserName", "admin"),
            Fill("#Email", "admin@example.com"),
        ],
    },
    // Then with FirstTenant set up, with the base url of the guide:
    new("../guides/create-blazor-cms/images/tenant-site-settings.webp", "/Admin/Settings/general")
    {
        Site = "blazor",
        Tenant = "FirstTenant",
    },
    new("../guides/create-blazor-cms/images/import-content-tenant.webp", "/Admin/DeploymentPlan/Import/Json")
    {
        Site = "blazor",
        Tenant = "FirstTenant",
        Steps =
        [
            Editor(".CodeMirror", """
                {
                  "steps": [
                    {
                      "name": "Content",
                      "data": [
                        {
                          "ContentType": "MarkdownPage",
                          "DisplayText": "ORCHARD CORE FOR TENANT 01",
                          "AliasPart": { "Alias": "orchard-core" },
                          "TitlePart": { "Title": "ORCHARD CORE" }
                        }
                      ]
                    }
                  ]
                }
                """),
        ],
    },
];

var url = "http://localhost:5000";
var site = "blog";
var user = "admin";
var password = Environment.GetEnvironmentVariable("OC_DOCS_PASSWORD");
var browserName = "msedge";
List<string> only = [];

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--url":
            url = ReadValue(ref i).TrimEnd('/');
            break;
        case "--site":
            site = ReadValue(ref i);
            break;
        case "--user":
            user = ReadValue(ref i);
            break;
        case "--password":
            password = ReadValue(ref i);
            break;
        case "--browser":
            browserName = ReadValue(ref i);
            break;
        case "--only":
            do
            {
                only.Add(ReadValue(ref i));
            }
            while (HasValue(i));
            break;
        case "--help" or "-h":
            Console.WriteLine(Usage);
            return;
        default:
            throw Exit($"Unknown option '{args[i]}'.\n{Usage}");
    }
}

if (!sites.Contains(site))
{
    throw Exit($"Unknown site '{site}': pass one of {string.Join(", ", sites)} to --site.");
}

if (string.IsNullOrEmpty(password))
{
    throw Exit("Pass --password or set OC_DOCS_PASSWORD.");
}

var selected = shots
    .Where(shot => shot.Site == site && (only.Count == 0 || only.Any(name => shot.File.Contains(name, StringComparison.Ordinal))))
    .ToArray();

if (selected.Length == 0)
{
    throw Exit($"No screenshot of the '{site}' site matches --only {string.Join(' ', only)}.");
}

// Does nothing when the Chromium of this version of Playwright is already there.
if (browserName == "chromium" && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
{
    throw Exit("The Chromium of Playwright couldn't be installed.");
}

using var playwright = await Playwright.CreateAsync();
await using var browser = await LaunchAsync();
var pages = new Dictionary<(string Tenant, bool Anonymous), IPage>();
var failed = 0;

foreach (var shot in selected)
{
    try
    {
        var page = await GetPageAsync(shot.Tenant, shot.Anonymous);
        var size = await CaptureAsync(page, shot);
        Console.WriteLine($"{shot.File}  {size / 1024} KB");
    }
    catch (Exception exception)
    {
        // Report every failing shot, then carry on.
        failed++;
        Console.Error.WriteLine($"{shot.File}  FAILED: {FirstLine(exception)}");
    }
}

if (failed > 0)
{
    throw Exit($"{failed} screenshot(s) failed.");
}

bool HasValue(int index)
    => index + 1 < args.Length && !args[index + 1].StartsWith("--", StringComparison.Ordinal);

string ReadValue(ref int index)
    => HasValue(index) ? args[++index] : throw Exit($"{args[index]} needs a value.\n{Usage}");

string GetUrl(string tenant)
    => tenant == "Default" ? url : $"{url}/{tenants[tenant]}";

async Task<IBrowser> LaunchAsync()
{
    try
    {
        return await playwright.Chromium.LaunchAsync(new() { Channel = browserName == "chromium" ? null : browserName });
    }
    catch (PlaywrightException exception)
    {
        throw Exit($"{FirstLine(exception)}\nPass msedge, chrome or chromium to --browser to use another browser.");
    }
}

// One browser context per tenant, signed in or not, opened the first time a shot needs it.
async Task<IPage> GetPageAsync(string tenant, bool anonymous)
{
    if (pages.TryGetValue((tenant, anonymous), out var page))
    {
        return page;
    }

    var context = await browser.NewContextAsync(new()
    {
        ViewportSize = new() { Width = Width, Height = Height },
        ColorScheme = ColorScheme.Light,
        Locale = "en-US",
    });

    // The admin theme remembers the menu sections opened on earlier pages: start every page afresh.
    await context.AddInitScriptAsync("try { localStorage.clear(); sessionStorage.clear(); } catch (e) {}");
    // The admin theme reads the scheme a user picked from the '{tenant}-TheAdmin-scheme' cookie.
    await context.AddCookiesAsync([new() { Name = $"{tenant}-TheAdmin-scheme", Value = Scheme, Url = url }]);

    if (!anonymous)
    {
        await SignInAsync(await context.NewPageAsync(), GetUrl(tenant));
    }

    return pages[(tenant, anonymous)] = await context.NewPageAsync();
}

async Task SignInAsync(IPage page, string address)
{
    await page.GotoAsync(address + "/Login");
    await page.FillAsync("input[name='LoginForm.UserName']", user);
    await page.FillAsync("input[name='LoginForm.Password']", password);
    await page.ClickAsync("button[type='submit']");
    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    if (page.Url.Contains("/Login", StringComparison.Ordinal))
    {
        throw Exit($"Sign-in failed at {address}: check --user and --password.");
    }
}

// Takes a shot and returns the size of its file.
async Task<long> CaptureAsync(IPage page, Shot shot)
{
    await page.GotoAsync(GetUrl(shot.Tenant) + shot.Path);
    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    foreach (var step in shot.Steps)
    {
        await step(page);
    }

    // Let fonts and scripts settle, keep the mouse away from hover effects, and take the focus off the first box.
    await page.EvaluateAsync("document.activeElement && document.activeElement.blur()");
    await page.Mouse.MoveAsync(0, 0);
    await page.WaitForTimeoutAsync(300);

    byte[] png;

    if (shot.FullPage)
    {
        // The admin menu and the action bar are fixed to the window: make the window as tall as the page (cut at 1600
        // pixels) so they are laid out as on screen, instead of stitching the page together.
        var height = Math.Min(await page.EvaluateAsync<int>("document.documentElement.scrollHeight"), MaxHeight);
        await page.SetViewportSizeAsync(Width, height);
        await page.WaitForTimeoutAsync(300);
        png = await page.ScreenshotAsync();
        await page.SetViewportSizeAsync(Width, Height);
    }
    else
    {
        png = await page.ScreenshotAsync();
    }

    // The folder of this file: the compiled script runs from a temporary folder.
    var folder = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
    var target = Path.GetFullPath(Path.Combine(folder, "..", "..", "src", "docs", "user-manual", shot.File));
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    using var image = Image.NewFromBuffer(png);
    image.Webpsave(target, q: Quality, effort: 6, keep: Enums.ForeignKeep.None);

    return new FileInfo(target).Length;
}

static string FirstLine(Exception exception)
    => exception.Message.Split('\n')[0].TrimEnd();

// Ends the script with an error message. It never returns: its callers only throw its result for the compiler to know.
static Exception Exit(string message)
{
    Console.Error.WriteLine(message);
    Environment.Exit(1);

    return new InvalidOperationException(message);
}

/// <summary>
/// A screenshot to take.
/// </summary>
internal sealed class Shot
{
    public Shot(string file, string path)
    {
        File = file;
        Path = path;
    }

    /// <summary>
    /// The image, relative to src/docs/user-manual/ (an image of the Technical Manual starts with ../).
    /// </summary>
    public string File { get; }

    /// <summary>
    /// The address to open, relative to the site, or to the tenant.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// The site the shot is taken from, one of 'sites'.
    /// </summary>
    public string Site { get; init; } = "blog";

    /// <summary>
    /// The tenant the shot is taken in: the site itself, or one of 'tenants'.
    /// </summary>
    public string Tenant { get; init; } = "Default";

    /// <summary>
    /// Whether to take the shot signed out.
    /// </summary>
    public bool Anonymous { get; init; }

    /// <summary>
    /// Whether to capture the whole page instead of the window (cut at 1600 pixels).
    /// </summary>
    public bool FullPage { get; init; }

    /// <summary>
    /// The actions to run after opening the page.
    /// </summary>
    public Func<IPage, Task>[] Steps { get; init; } = [];
}

/// <summary>
/// The actions that prepare a page before its shot. Steps never save a form.
/// </summary>
internal static class Steps
{
    /// <summary>
    /// Opens the address of the first matching link, even a hidden one.
    /// </summary>
    public static Func<IPage, Task> Follow(string selector) => async page =>
    {
        var href = await page.GetAttributeAsync(selector, "href");
        await page.GotoAsync(new Uri(new Uri(page.Url), href).AbsoluteUri);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    };

    /// <summary>
    /// Clicks the first matching element.
    /// </summary>
    public static Func<IPage, Task> Click(string selector) => async page =>
    {
        await page.ClickAsync(selector);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    };

    /// <summary>
    /// Sets the value of a field.
    /// </summary>
    public static Func<IPage, Task> Fill(string selector, string value)
        => page => page.FillAsync(selector, value);

    /// <summary>
    /// Types a value in a field, key by key.
    /// </summary>
    public static Func<IPage, Task> Type(string selector, string value)
        => page => page.Locator(selector).PressSequentiallyAsync(value);

    /// <summary>
    /// Sets the text of a code editor (CodeMirror).
    /// </summary>
    public static Func<IPage, Task> Editor(string selector, string text)
        => page => page.Locator(selector).First.EvaluateAsync("(element, text) => element.CodeMirror.setValue(text)", text);

    /// <summary>
    /// Selects an option of a list.
    /// </summary>
    public static Func<IPage, Task> Select(string selector, string value)
        => page => page.SelectOptionAsync(selector, value);

    /// <summary>
    /// Checks a box.
    /// </summary>
    public static Func<IPage, Task> Check(string selector)
        => page => page.CheckAsync(selector, new() { Force = true });

    /// <summary>
    /// Unchecks a box.
    /// </summary>
    public static Func<IPage, Task> Uncheck(string selector)
        => page => page.UncheckAsync(selector, new() { Force = true });

    /// <summary>
    /// Scrolls the first matching element to the middle ("center"), the top ("start") or the bottom ("end") of its container.
    /// </summary>
    public static Func<IPage, Task> Scroll(string selector, string block = "center")
        // Scroll at once: the admin theme scrolls smoothly, which would still be moving when the shot is taken.
        => page => page.Locator(selector).First.EvaluateAsync(
            "(element, block) => element.scrollIntoView({ block, behavior: 'instant' })", block);

    /// <summary>
    /// Waits, in milliseconds.
    /// </summary>
    public static Func<IPage, Task> Wait(int milliseconds)
        => page => page.WaitForTimeoutAsync(milliseconds);
}
