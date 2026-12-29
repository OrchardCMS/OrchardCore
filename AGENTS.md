# Orchard Core - Agent Guidelines

This document provides instructions for LLM agents working with the Orchard Core codebase. It covers building, testing, and creating new features.

## Project Overview

Orchard Core is an open-source, modular, multi-tenant application framework and CMS for ASP.NET Core. It consists of:

- **Orchard Core Framework**: An application framework for building modular, multi-tenant applications
- **Orchard Core CMS**: A Web Content Management System built on top of the framework

**Repository**: <https://github.com/OrchardCMS/OrchardCore>  
**Documentation**: <https://docs.orchardcore.net/>

## Prerequisites

- **.NET SDK**: Version 11.0+ (see `global.json` for exact version requirements)
- **Node.js**: Version 24.x LTS (for asset compilation)
- **Yarn**: Version 4.x (package manager for frontend assets)

## Building the Project

### Command Line

```bash
# Navigate to the web project
cd src/OrchardCore.Cms.Web

# Run the application
dotnet run

# Or build with specific configuration
dotnet build -c Debug -f net11.0
```

### Full Solution Build

```bash
# From repository root
dotnet build OrchardCore.sln

# Build with Release configuration
dotnet build OrchardCore.sln -c Release
```

### Target Framework

The default target framework is `net11.0` as defined in `src/OrchardCore.Build/TargetFrameworks.props`.

## Running the Application

```bash
cd src/OrchardCore.Cms.Web
dotnet run -f net11.0
```

The application will be available at `http://localhost:5000` (and `https://localhost:5001`).

## Running Tests

### Unit Tests

Unit tests are located in the `test/` directory and use xUnit v3.

```bash
# Run all tests
dotnet test

# Run tests for a specific project
dotnet test test/OrchardCore.Tests/OrchardCore.Tests.csproj

# Run tests with a filter
dotnet test --filter-method "*.YourTest"
```

Arguments for tests:

```bash
--filter-class
```

Run all methods in a given test class. Pass one or more fully qualified type names (i.e.,
'MyNamespace.MyClass' or 'MyNamespace.MyClass+InnerClass'). Wildcard '*' is supported at
the beginning and/or end of each filter.
    Note: Specifying more than one is an OR operation.
        This is categorized as a simple filter. You cannot use both simple filters and query filters.

```bash        
--filter-method
```

Run a given test method. Pass one or more fully qualified method names (i.e.,
'MyNamespace.MyClass.MyTestMethod'). Wildcard '*' is supported at the beginning and/or end
of each filter.
    Note: Specifying more than one is an OR operation.
        This is categorized as a simple filter. You cannot use both simple filters and query filters.


### Functional Tests (Playwright)

End-to-end tests are located in `test/OrchardCore.Tests.Functional/`.

```bash
# Run CMS functional tests
dotnet test test/OrchardCore.Tests.Functional/OrchardCore.Tests.Functional.csproj --filter-class "*Cms*"

# Run MVC functional tests
dotnet test test/OrchardCore.Tests.Functional/OrchardCore.Tests.Functional.csproj --filter-class "*Mvc*"
```

### Automated Browser Testing (Playwright MCP)

For AI agents, the Playwright MCP (Model Context Protocol) provides automated browser testing capabilities:

- **Setup**: Ensure the application is running at `http://localhost:5000`
- **Navigation**: Use `mcp_playwright_browser_navigate` to navigate to pages
- **Interactions**: Use tools like `mcp_playwright_browser_click`, `mcp_playwright_browser_type` for user actions
- **Verification**: Use `mcp_playwright_browser_snapshot` to capture page state
- **Console**: Use `mcp_playwright_browser_console_messages` to check for JavaScript errors

**Example workflow:**
1. Navigate to the application
2. Complete setup wizard if needed
3. Navigate to specific features (e.g., `/Admin/Media`)
4. Interact with UI elements
5. Verify console has no errors
6. Capture screenshots or snapshots for validation

### Test Organization

- `test/OrchardCore.Tests/` - Main unit test project
- `test/OrchardCore.Abstractions.Tests/` - Tests for abstractions
- `test/OrchardCore.Tests.Functional/` - Playwright E2E functional tests
- `test/OrchardCore.Tests.Modules/` - Test modules used by tests

## Project Structure

```
OrchardCore/
├── src/
│   ├── OrchardCore/                    # Core framework libraries
│   │   ├── OrchardCore/                # Main framework
│   │   ├── OrchardCore.Abstractions/   # Core interfaces
│   │   └── ...                         # Other abstractions
│   ├── OrchardCore.Modules/            # Built-in modules
│   ├── OrchardCore.Themes/             # Built-in themes
│   ├── OrchardCore.Cms.Web/            # Main CMS web application
│   └── docs/                           # Documentation source
├── test/                               # Test projects
└── .scripts/                           # Build and asset scripts
```

## Available Skills

The following skills are available in `.agents/skills/` for guided workflows:

| Skill | Description | Use When |
|-------|-------------|----------|
| `orchardcore-module-creator` | Create new modules | Adding modules, content parts, fields, handlers |
| `orchardcore-theme-creator` | Create new themes | Adding themes, layouts, frontend assets |
| `orchardcore-recipe-creator` | Create setup recipes | Provisioning a tenant: features, themes, content, roles, settings |
| `orchardcore-asset-manager` | Build/manage frontend assets | Modifying SCSS, JS, TS, Vue or troubleshooting the asset pipeline |
| `orchardcore-admin-edit-views` | Build admin edit views | Creating/updating `*.Edit.cshtml` with `ocat-*` classes |
| `orchardcore-admin-index-views` | Build admin index (list) pages | Any admin page listing items: the `AdminList` shape, `<admin-list>` columns, `SummaryAdmin`/`SummaryAdminGrid` rows, column providers, row actions |
| `orchardcore-data-migration` | Write data migrations | Altering content definitions, index tables, patching content items |
| `orchardcore-display-management` | Control rendering | placement.json, drivers, shapes, zones, alternates, editor layouts |
| `orchardcore-workflow-activity` | Custom workflow activities | New workflow task/event, outcomes, activity editor, input/output |
| `orchardcore-query-indexing` | Queries & search indexing | SQL/Lucene queries, index profiles, index handlers, search |
| `orchardcore-localization` | Localize apps & content | IStringLocalizer S/T/H, PO files, content translation, cultures |
| `orchardcore-tenants` | Multi-tenancy | Shells, creating tenants, tenant scopes, feature profiles, isolation |
| `orchardcore-unit-test` | Write & run tests | xUnit, SiteContext integration, Moq, Playwright functional |
| `orchardcore-docs-writer` | Author docs | User Manual and Technical Manual pages, module README, nav, admonitions, redirects |
| `orchardcore-tester` | Browser-based testing | Testing features via Playwright automation |
| `orchardcore-nswag-regenerate` | Regenerate NSwag API clients | Updating `Services/OpenApiClient.cs`/`OpenApiClient.ts`, noisy NSwag regeneration diffs |
| `orchardcore-video-producer` | Produce narrated videos | Feature walkthroughs, module overviews, PR demos, videos in the docs |

These skills provide step-by-step guidance, code templates, and references for common tasks.

## Videos

Every video of Orchard Core (documentation, pull requests, walkthroughs) follows one specification: 1920x1080 at 30 fps, the Orchard Core logo, colors and Open Sans font on a dark background, recordings at 1536x864 in a green frame, the `en-US-AndrewMultilingualNeural` voice, WebVTT captions, and an H.264 encode under 10 MB. Always produce videos with the `orchardcore-video-producer` skill, and don't change its specification for a single video. Narration describes the current behavior, with no "new", "now", or version wording, so videos stay accurate. Never commit a video or its assets, such as captions or a poster, to the repository. Publish the video on the Orchard Core YouTube channel, with its captions, and embed it in the docs from `https://www.youtube-nocookie.com/embed/<id>`.

## Screenshots

Every screenshot in the docs follows one specification, so they look the same on every page:

- **Taken by the script.** Add the screen to `shots` in `.scripts/docs/screenshots.cs` and run it against a local site with `dotnet run .scripts/docs/screenshots.cs -- --url <site address> --password <admin password>`; never take or edit a screenshot by hand.
- **Window:** 1280x800 at a device scale of 1, the whole browser window with the admin menu, light mode with the Gray admin scheme, `en-US`. A long editor or form may capture the whole page, cut at 1600 pixels.
- **Site:** set up with the Blog recipe, with **Display titles in top bar** checked and the **Menu** actions layout in **Settings → Admin**, signed in as `admin`, with the features the page describes turned on and sample data so lists aren't empty. A guide that sets up a site of its own (another recipe, several steps) is taken in a tenant, or on a second site with `--site`, as the comments of its shots in `shots` describe. No personal data, real credentials or secrets on screen.
- **State:** the admin menu as on a fresh visit (the script clears the menu the admin theme remembers), nothing focused or hovered, no open dropdown unless the page is about it.
- **File:** WebP at quality 82, under 150 KB, named in lowercase kebab case after the screen (`create-tenant.webp`), in the `images` folder next to the page that shows it.
- **On the page:** right after the paragraph that introduces the screen, at most one per task, with alt text that says which screen it is and what it shows. No arrows, highlights, crops or annotations.
- **Kept current:** when a change alters a screen that has a screenshot, run the script for it (`--only <name>`) and commit the new image in the same pull request.

## Frontend Assets

### Asset Management

Orchard Core uses an asset manager for compiling SCSS, TypeScript, and JavaScript.

```bash
# Install Yarn

# Install dependencies (from repository root)
corepack enable
yarn

# Build all assets including gulp
yarn build
```

### Assets.json Configuration

Each module with frontend assets needs an `Assets.json` file:

```json
[
  {
    "action": "vite",
    "name": "your-module",
    "source": "Assets/",
    "tags": ["js", "css"]
  }
]
```

### Asset Dependencies (package.json)

```json
{
  "name": "@orchardcore/your-module",
  "version": "1.0.0",
  "dependencies": {
    "vue": "3.5.13",
    "bootstrap": "5.3.8"
  }
}
```

## Content Management Patterns

For detailed patterns including Content Parts, Content Part Drivers, Content Fields, and more, see the `orchardcore-module-creator` skill in `.agents/skills/`.

## Coding Conventions

### General Guidelines

- Follow [ASP.NET Core Engineering guidelines](https://github.com/dotnet/aspnetcore/wiki/Engineering-guidelines)
- Use `sealed` for classes that should not be inherited
- Declare display drivers `internal sealed` by default. Make a driver `public` only when another assembly has to reference its type, for example to remove or replace the driver, or to use it in a test
- Use file-scoped namespaces
- Prefer collection expressions (`[]`) over `new List<T>()`
- Avoid use of primary constructors

### Naming Conventions

- Classes: `PascalCase`
- Interfaces: `IPascalCase`
- Methods: `PascalCase`
- Properties: `PascalCase`
- Private fields: `_camelCase`
- Local variables: `camelCase`
- Constants: `PascalCase`

### UI Text Casing

Every localized string (`S["..."]`, `T["..."]`, `H["..."]`, `LocalizationSource.Create(...)`, Razor views, Liquid templates) follows one of two casings, chosen by where the text is displayed. The full standard is the docs page `src/docs/contributing/writing-ui-text.md`.

| Casing | Use it for |
|---|---|
| **Title Case** (first and last word and every other word capitalized, except *a, an, the, and, but, or, nor, as, at, by, for, from, in, of, on, to, with, vs*) | Names of workflow activities and events, the only strings left in Title Case |
| **Sentence case** (only the first word, proper nouns, product names and acronyms capitalized) | Admin menu items, breadcrumb items, page titles and headings (including modal and dialog titles), buttons, links and dropdown actions, field, checkbox and radio labels, select options, tab names and card titles, table column headers, tooltips, placeholders, hints, descriptions, messages, validation errors and permission descriptions |

- Keep the casing of acronyms and product names in both casings: `URL`, `API`, `HTML`, `JSON`, `ID`, `SQL`, `OpenID Connect`, `JavaScript`, `Elasticsearch`. Write "API key" and "Client ID", never "Api key" or "Client Id".
- When a text names another part of the screen (a menu, tab, button, page, card, field, option, outcome or feature), write its exact on-screen text in single quotes, as `Display 'New' menu` or `Enable it on the 'Workflow' tab`, so a word like *New* isn't read as ordinary text. Quote only a name that appears on screen; a generic noun stays lowercase and unquoted (`the admin menu`, `the display name can't be empty`), and capitalizing it mid-sentence is wrong.
- A whole sentence (hint, description, message) is always in sentence case and ends with a period. Labels, buttons, menu items and titles don't end with a period.
- A menu item, its breadcrumb and the title of the page it opens use the same words.
- Write "and", never an ampersand: `Save and configure`, not `Save & Configure` or `Save &amp; configure`. A product or proper name that contains one (`Q&A`) is the only exception.
- Leave placeholders (`{0}`) and HTML in place.
- Quote labels in the docs exactly as they appear on screen, e.g. **Add widget**, never "Add Widget". When you change the casing of a string, update the docs, tests and Playwright selectors that quote it, and regenerate the `.pot` files.

### Configuration Sections

- Name configuration sections without the redundant `OrchardCore_` prefix, and group them by service with a nested section per provider, e.g. `_shellConfiguration.GetSection("Email:Smtp")` for the `OrchardCore:Email:Smtp` section, next to `OrchardCore:Email:Azure`.
- When renaming a section that has been released, keep supporting its legacy name by binding `GetSectionCompat("New:Name", "OrchardCore_Legacy")`, with a `// The 'OrchardCore_Legacy' section is deprecated and will be removed in a future major version, use 'New:Name' instead.` comment above it. The values of the new section win, and its arrays replace the legacy ones. Don't bind the two sections one after the other, as arrays would be appended.
- Describe the sections read by a project in a `ConfigurationSchema.json` file at the project root, which is packed with a `JsonSchemaSegment` to provide IntelliSense in `appsettings.json` files.

### Extensibility Points: Options or Dependency Injection

When adding a customizable service or an extensibility point (types, providers, strategies a module can plug in), choose how implementations are registered from their scope, lifetime and dependencies. Dependency injection is for services with a global scope, not for services local to a module or feature. Apply this to new features, refactorings and reviews.

- **Options** by default for a service local to a module or feature, or to one named instance of it. A service whose interface isn't defined in an abstractions project is likely local to its module. Store the instances in the feature's options, e.g. `services.Configure<FeatureOptions>(o => o.Add<TType>())` behind an `AddFeatureType<TType>()` extension, and read them through `IOptions<FeatureOptions>`, or `IOptionsMonitor<FeatureOptions>.Get(name)` for a named instance. Options also let different instances of the same feature use different implementations, and suit simple implementations supplied directly by the consumer. ASP.NET Core does the same with `CookieAuthenticationOptions.SessionStore`.
- **Dependency injection** only when the service can't be in options:
  - It has a global scope: it's used across modules, and its interface belongs in an abstractions project.
  - It depends on other services through DI.
  - It can't be a singleton, because it's scoped or transient, or keeps state.
- Options don't add services to the container or resolve them from the scope every time they are used. Don't register a type in DI only to list or create it.
- Document an options-based extension point as having no dependencies and keeping no state, since one instance is shared.

### Async Conventions

- Suffix async methods with `Async`
- Use `Task` or `ValueTask` return types

### Code Analysis

The project uses:
- StyleCop.Analyzers for style enforcement
- `AnalysisLevel` set to `latest-Recommended`
- Specific CA rules are suppressed (see `Directory.Build.props`)

### Documentation

- Update the canonical page under `src\docs` whenever a change affects user-facing behavior, configuration, setup, public APIs, stereotypes, or extension points. The docs have two manuals, and a change often needs both: see [User Manual and Technical Manual](#user-manual-and-technical-manual).
- Add or update XML `<summary>` documentation for new or modified public interfaces, domain models, enums, and other public members that are part of the change.
- Document each enum member individually when its behavior is relevant to users or downstream developers.
- When XML documentation already exists, revise the existing block in place and keep `<param>` tags accurate and in signature order.

### User Manual and Technical Manual

The documentation site has two manuals, and both must stay accurate as the code changes. Update them in the same pull request as the code, never later.

| Manual | Folder | Reader | Update it when a change affects |
|---|---|---|---|
| User Manual | `src/docs/user-manual/` | Editors, site builders and administrators working in the admin, no code | Admin menus, screens, buttons, field labels, options, defaults, validation, permissions, features, or what a user sees on the site |
| Technical Manual | every other folder under `src/docs/` | Developers and IT teams | Configuration, recipes and recipe steps, APIs, extension points, stereotypes, services, deployment and hosting |

- **Keep it honest.** Write only what the code does. Take menu paths from `AdminMenu.cs`, labels from the Razor views (`T["..."]`, copied exactly), permission descriptions from the permission provider, and feature names and ids from `Manifest.cs`. Check defaults, required fields and behavior in drivers, controllers and settings classes, and on a running site when in doubt. Never describe a screen from memory or from older docs.
- **When a screen, label, menu, setting, permission or feature changes**, search `src/docs/user-manual/` for the old menu path, label and feature name, and fix every page that mentions it. When a feature is added, give it a row in `user-manual/getting-started/features.md` and document its admin screens on the matching User Manual page, adding a page and a `nav` entry in `mkdocs.yml` when no page fits.
- **User Manual pages** follow the template in `src/docs/contributing/contributing-documentation.md`: front matter with `title`, `description` and `technical_manual` (the related Technical Manual pages, relative to `src/docs/`), a title equal to `title`, a **Menu / Permission / Feature** table, task headings in sentence case, and numbered steps with one action each and the exact labels in bold. No code, JSON, `appsettings.json` or recipes: when a task needs a developer, say so and list the technical page in `technical_manual`.
- **Don't hand-write the links between the manuals.** The build hook `.scripts/docs/manuals.py` reads `technical_manual` and adds the boxes that link the two manuals.
- **Don't move or rename existing pages.** Their URLs are public; add a `redirect_maps` entry in `mkdocs.yml` when a move can't be avoided.
- Describe the current behavior, without "new", "now" or version wording; changes between versions go in the release notes.
- **Changing the docs theme** (`src/docs/theme/`, `src/docs/assets/`)? Take colors and radii from the tokens in `assets/css/theme.css`, and follow the design rules in the `orchardcore-docs-writer` skill: no thick colored borders for emphasis, no emoji, icons or ALL-CAPS labels on every item, no hover effects that move the layout.
- **Screenshots** follow the specification in [Screenshots](#screenshots): taken by `.scripts/docs/screenshots.cs`, never by hand.
- Build the docs before pushing (`pip install -r src/docs/requirements.txt`, then `python -m mkdocs build`) and fix every warning: broken links and anchors are reported there.

### Translation Templates

Each project commits a `.pot` translation template of its localized strings. Whenever a change adds, edits, moves or removes a localized string (`S["..."]`, `T["..."]`, `H["..."]`, `LocalizationSource.Create(...)`, a localized attribute, or a string in a Razor view or Liquid template), regenerate the templates and commit the `.pot` files that change:

```bash
dotnet build OrchardCore.slnx -p:UpdateLocalizationCatalogs=true
```

- Build the whole solution, not a single project: moving a string between projects changes the templates of both.
- Regenerate after merging the base branch too, since strings merged from either side can leave a template out of date.
- The `Localization` CI job runs the same build in Release and fails when a `.pot` file changes, so run it before pushing.
- When a change adds, renames or removes a content type, a content field or an admin menu item that a setup recipe creates, or another data string a fresh site lists in Data Localization, regenerate the `<Project>.DataTranslations.pot` templates of the default translations of data strings, each in the module or theme whose recipes or migrations create them: run `dotnet test test/OrchardCore.Tests/OrchardCore.Tests.csproj --filter-method "*.Templates_SetupRecipes_ListTheirDataStrings"` with `ORCHARDCORE_UPDATE_DATA_TRANSLATIONS=true`, and commit the templates. Add the strings that the migrations or the content parts of a module create to `s_moduleStrings` in the test. The same test fails in CI when a template is out of date.

## Database Patterns

### YesSql Usage

Orchard Core uses YesSql as its document database abstraction:

```csharp
public class YourService
{
    private readonly ISession _session;

    public YourService(ISession session)
    {
        _session = session;
    }

    public async Task<YourDocument> GetAsync(string id)
    {
        return await _session.Query<YourDocument, YourIndex>()
            .Where(x => x.DocumentId == id)
            .FirstOrDefaultAsync();
    }

    public async Task SaveAsync(YourDocument document)
    {
        await _session.SaveAsync(document);
    }
}
```

### Index Definition

```csharp
public class YourIndex : MapIndex
{
    public string DocumentId { get; set; }
    public string Name { get; set; }
}

public class YourIndexProvider : IndexProvider<YourDocument>
{
    public override void Describe(DescribeContext<YourDocument> context)
    {
        context.For<YourIndex>()
            .Map(doc => new YourIndex
            {
                DocumentId = doc.Id,
                Name = doc.Name,
            });
    }
}
```

## Testing Patterns

### Unit Test Structure

Name test methods with the `{Action}_{Condition}_{ExpectedResult}` format, for example `Write_WithinLimit_Succeeds`.

```csharp
using Xunit;

namespace OrchardCore.Tests.Modules.OrchardCore.YourModule;

public class YourServiceTests
{
    [Fact]
    public async Task YourMethod_Condition_DoesSomething()
    {
        // Arrange
        var service = new YourService();

        // Act
        var result = await service.YourMethodAsync();

        // Assert
        Assert.NotNull(result);
    }

    [Theory]
    [InlineData("input1", "expected1")]
    [InlineData("input2", "expected2")]
    public void YourMethod_Input_ReturnsExpected(string input, string expected)
    {
        // Test implementation
    }
}
```

### Integration Test with Host

```csharp
public class YourIntegrationTests : IClassFixture<OrchardTestFixture>
{
    private readonly OrchardTestFixture _fixture;

    public YourIntegrationTests(OrchardTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Feature_DefaultRecipe_Works()
    {
        // Use _fixture to create test scenarios
    }
}
```

### Manual Testing

For browser-based manual testing using Playwright, see the `orchardcore-tester` skill in `.agents/skills/`.

**Quick start:**
```powershell
# Build
dotnet build src/OrchardCore.Cms.Web -c Debug -f net11.0

# Generate/get port and start in background
$port = if (Test-Path .orchardcore-port) { Get-Content .orchardcore-port } else { $p = Get-Random -Min 5000 -Max 6000; $p | Out-File .orchardcore-port -NoNewline; $p }
$proc = Start-Process dotnet -ArgumentList "run","-f","net11.0","--no-build","--urls","http://localhost:$port" -WorkingDirectory "src/OrchardCore.Cms.Web" -PassThru -NoNewWindow
$proc.Id | Out-File .orchardcore-pid -NoNewline

# URL: http://localhost:$port
# Test credentials: admin / admin@test.com / Password1!

# Stop when done
Stop-Process -Id (Get-Content .orchardcore-pid) -Force; Remove-Item .orchardcore-pid

# Reset state: Remove-Item -Recurse -Force src/OrchardCore.Cms.Web/App_Data
```

**Debugging**: Check `src/OrchardCore.Cms.Web/App_Data/logs/orchard-log-{date}.log`

### Functional Testing with Playwright

Create new functional tests under `test/OrchardCore.Tests.Functional/Tests/` following the existing C# test class patterns.

Run the Playwright functional tests:

```bash
# Run CMS functional tests
dotnet test test/OrchardCore.Tests.Functional/OrchardCore.Tests.Functional.csproj --filter-class "*Cms*"

# Run MVC functional tests
dotnet test test/OrchardCore.Tests.Functional/OrchardCore.Tests.Functional.csproj --filter-class "*Mvc*"
```

## Common Extension Points

### Registering Services

```csharp
// In Startup.cs
services.AddScoped<IYourService, YourService>();
services.AddSingleton<IYourSingleton, YourSingleton>();
services.AddTransient<IYourTransient, YourTransient>();
```

Register a service in DI only when its scope is global. For a service local to a module or feature, without dependencies and that can be a singleton, use the feature's options instead, see [Extensibility Points: Options or Dependency Injection](#extensibility-points-options-or-dependency-injection).

### Services Used by Optional Features

Don't register a service that nothing can use. Recipe steps, recipe event handlers and recipe environment providers are only used by `OrchardCore.Recipes.Core`, and deployment services only by `OrchardCore.Deployment`, so register them only when that feature is enabled too:

| Registration | Feature that must be enabled |
|---|---|
| `AddRecipeExecutionStep`, any implementation of `IRecipeEventHandler` or `IRecipeEnvironmentProvider` | `OrchardCore.Recipes.Core` |
| `AddDeployment`, `AddDeploymentWithoutSource`, `AddDeploymentTargetHandler`, `AddSiteSettingsPropertyDeploymentStep` | `OrchardCore.Deployment` |

- When the feature of the startup already depends on that feature in its manifest, directly or through another dependency, register in the feature's startup. A `[RequireFeatures]` would repeat what the dependency enforces.
- Otherwise, register in a separate startup decorated with `[RequireFeatures]`, naming the missing feature only.
- A startup without a `[Feature]` attribute belongs to the main feature of its module, the one whose ID is the module ID, and only runs when that feature is enabled. Don't list it in `[RequireFeatures]`.
- A startup for any other feature of the module keeps its `[Feature]` attribute. Without it, the startup belongs to the main feature, and then has to list the feature it serves in `[RequireFeatures]`.

```csharp
[RequireFeatures("OrchardCore.Recipes.Core")]
public sealed class RecipesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddRecipeExecutionStep<YourStep>();
    }
}

[Feature("YourModule.YourFeature")]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class YourFeatureDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<YourDeploymentSource, YourDeploymentStep, YourDeploymentStepDriver>();
    }
}
```

The same applies to any other service that only an optional feature consumes. `OptionalServiceRegistrationTests` fails when a module startup registers a recipe step, a recipe event handler, a recipe environment provider or a deployment service without its feature.

### Event Handlers

```csharp
public class YourContentHandler : ContentHandlerBase
{
    public override Task PublishedAsync(PublishContentContext context)
    {
        // Handle content published event
        return Task.CompletedTask;
    }
}
```

### Background Tasks

```csharp
public class YourBackgroundTask : IBackgroundTask
{
    public Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        // Background work implementation
        return Task.CompletedTask;
    }
}
```

### Navigation/Admin Menu

```csharp
public sealed class AdminMenu : AdminNavigationProvider
{
    private readonly IStringLocalizer S;

    public AdminMenu(IStringLocalizer<AdminMenu> localizer)
    {
        S = localizer;
    }

    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder
            .Add(S["Your Menu"], menu => menu
                .Add(S["Your Item"], S["Your Item"], item => item
                    .Action("Index", "Admin", "OrchardCore.YourModule")
                    .Permission(YourPermissions.ManageYourFeature)
                    .LocalNav()
                )
            );

        return ValueTask.CompletedTask;
    }
}
```

## Debugging Tips

1. **Enable detailed errors** in development by setting `ASPNETCORE_ENVIRONMENT=Development`
2. **Check tenant logs** in `App_Data/Sites/{TenantName}/logs/`
3. **Use MiniProfiler** module for performance analysis
4. **Enable SQL logging** by configuring YesSql logging

## Pull Request Guidelines

1. Follow existing code style and conventions
2. Write UI text in the casing of the place it is displayed (see [UI Text Casing](#ui-text-casing))
3. Include unit tests for new functionality
4. Update the canonical documentation page when adding or changing user-facing features, public APIs, configuration, stereotypes, or extension points, and keep the docs aligned with the shipped code and behavior: the User Manual for admin screens, menus, labels, settings, permissions and features, and the Technical Manual for configuration, APIs and extension points (see [User Manual and Technical Manual](#user-manual-and-technical-manual))
5. Run asset build if modifying CSS/JS: `yarn build`
6. Regenerate the translation templates if localized strings changed: `dotnet build OrchardCore.slnx -p:UpdateLocalizationCatalogs=true` (see [Translation Templates](#translation-templates))
7. Ensure all tests pass: `dotnet test`
8. Link related GitHub issues using `Fixes #IssueId`
9. Add release notes for significant changes in `src/docs/releases/`, but do not rely on release notes as the only documentation for a feature; release notes describe what changed, while the canonical docs describe the current behavior without transitional or versioned wording

## Useful Commands

```bash
# Restore packages
dotnet restore

# Clean build artifacts
dotnet clean

# Run
dotnet run --project src/OrchardCore.Cms.Web

# Build assets
yarn build

# Lint JavaScript/TypeScript
yarn lint

# Type check Vue/TypeScript
yarn check
```

## Resources

- [Documentation](https://docs.orchardcore.net/)
- [Contributing Guide](https://docs.orchardcore.net/en/latest/contributing/)
- [Discord Community](https://orchardcore.net/discord)
- [Issue Tracker](https://github.com/OrchardCMS/OrchardCore/issues)
- [API Reference](https://docs.orchardcore.net/en/latest/reference/)

## Admin Edit View Conventions

When creating or updating Orchard Core admin edit views, always use the `ocat-*` admin theme classes so the UI stays consistent across the site and works with custom admin theme overrides.

This applies to admin-facing Razor edit views such as:

- `*.Edit.cshtml`
- `*.Fields.Edit.cshtml`
- Admin editor templates rendered in the admin theme

### Required patterns

| Scenario | Required structure |
|---|---|
| Standard admin field row (default for all inputs) | `ocat-wrapper` + `ocat-label` + `ocat-end` |
| Required field label | `ocat-label ocat-label-required` |
| Checkbox or toggle with no left-column label | `ocat-wrapper` + `ocat-end-offset` |
| Standalone alert or notice inside an edit form | `ocat-wrapper` + `ocat-end-offset` |
| A group of fields (a section of the form) | A card declared by the placement of the shapes of display drivers, see [Cards](#cards) |
| Caption of several controls (checkbox or radio list) or of a script-rendered widget | `<span id="..._Label" class="ocat-label">` + `ocat-end` with `role="group"` (`radiogroup`) and `aria-labelledby` |
| Read-only value without a control | `<span class="ocat-label">` + `ocat-end` |
| Limited-width row **only** for `type="number"` inputs or when the user explicitly requests compact width | `ocat-limited-wrapper` + `ocat-label` + `ocat-limited` |

> **Default rule:** Always use the standard `ocat-wrapper` + `ocat-label` + `ocat-end` pattern unless the input is a `type="number"` field or the user explicitly asks for limited/compact width.

> **Cards:** Every admin screen with a form, except a content item editor, groups its fields in cards declared by placement, see [Cards](#cards).

> **Test the horizontal layout too:** when you add or change an admin view, check it in the stacked layout and again with **Horizontal form layout** checked on the scheme of the admin (**Design → Themes → Schemes**, or `"HorizontalFormLayout": true` on the scheme in the `AdminSchemes` recipe step). TheAdmin writes its rules into `schemes.css`, overriding the `ocat-*` classes. Every label must sit beside its editor, checkboxes and alerts must line up under the editors, and nothing may overflow. A row that stays stacked, or looks broken, isn't built with the `ocat-*` classes: fix the view, never the stylesheet.

### Standard field example

```cshtml
<div class="ocat-wrapper" asp-validation-class-for="DisplayText">
    <label asp-for="DisplayText" class="ocat-label">@T["Display text"]</label>
    <div class="ocat-end">
        <input asp-for="DisplayText" class="form-control" />
        <span asp-validation-for="DisplayText"></span>
        <span class="hint">@T["Shown to editors in the admin UI."]</span>
    </div>
</div>
```

### Required fields

Every field that is validated as required carries `ocat-label-required` on its label, next to `ocat-label`. A field is required when its editor rejects an empty value: a `[Required]` attribute on the bound property, a model error added by the driver, controller or validator when the value is null or empty, or an HTML `required` attribute. When you add or change such validation, update the label in the same change.

- When the field is only required in some states, add the class conditionally, from the same condition as the validation: `class="ocat-label @(settings.Required ? "ocat-label-required" : null)"`, `@(Model.IsNew ? "ocat-label-required" : null)`.
- When the row is only visible while the field is required, for example a section shown for one option, add the class unconditionally.
- Don't mark a field whose empty value is accepted, even when it gets generated or defaulted (e.g. the Autoroute permalink), a read-only input, or a checkbox.

```cshtml
<div class="ocat-wrapper" asp-validation-class-for="Name">
    <label asp-for="Name" class="ocat-label ocat-label-required">@T["Name"]</label>
    <div class="ocat-end">
        <input asp-for="Name" class="form-control" />
        <span asp-validation-for="Name"></span>
    </div>
</div>
```

### Limited-width field example (number inputs)

```cshtml
<div class="ocat-limited-wrapper" asp-validation-class-for="PageSize">
    <label asp-for="PageSize" class="ocat-label">@T["Page size"]</label>
    <div class="ocat-limited">
        <input asp-for="PageSize" type="number" class="form-control" />
        <span asp-validation-for="PageSize"></span>
        <span class="hint">@T["The default page size."]</span>
    </div>
</div>
```

### Limited-width field inside a content field or content part wrapper

If the row also needs Orchard-specific wrapper classes such as `field-wrapper-*` or `content-part-wrapper-*`, keep the outer `ocat-wrapper` and place the compact control inside `ocat-end`:

```cshtml
<div class="ocat-wrapper field-wrapper @($"field-wrapper-{Model.PartFieldDefinition.PartDefinition.Name.HtmlClassify()}-{Model.PartFieldDefinition.Name.HtmlClassify()}")">
    <label asp-for="Value" class="ocat-label">@T["Value"]</label>
    <div class="ocat-end">
        <div class="ocat-limited-wrapper">
            <div class="ocat-limited">
                <input asp-for="Value" class="form-control" />
                <span asp-validation-for="Value"></span>
            </div>
        </div>
        <span class="hint">@T["Keeps a compact editor width without losing the field wrapper row."]</span>
    </div>
</div>
```

### Standalone alert row

Use `ocat-end-offset` for alerts and notices that belong to the form but do not have a left-column label. A heading starting a new section of the form is a card instead, see [Cards](#cards):

```cshtml
<div class="ocat-wrapper">
    <div class="ocat-end-offset">
        <div class="alert alert-warning" role="alert">
            @T["Important guidance for this form section."]
        </div>
    </div>
</div>
```

### Cards

**Always group the fields of a new or changed admin screen in cards: site settings, settings of a feature, create and edit pages, content type, part and field settings, workflow activities, deployment steps, and any other admin page with a form.** The only exception is the editor of a content item, whose parts and fields are never grouped in cards. Cards give the whole admin panel one consistent, continuous look: each card is a logical section of the form with a short title (e.g. "Server", "Authentication", "Sender"), so that a long form is easy to follow. Read the `orchardcore-admin-edit-views` skill in `.agents/skills/` before adding or changing an admin form.

- **Screens built by display drivers** (site settings, users, content definition settings, workflow activities, deployment steps, ...): declare the card in the placement location of each editor shape, with a name localized by the driver, e.g. `.Location(l => l.Zone("Content", "1").Card(S["Server"], "10"))`. Shapes placed in the same card share it. Split a view holding several sections into one shape per card. Their views hold no card markup.
- **Content item editors** are not grouped in cards: the editor shapes of content parts and content fields don't declare cards.
- **Admin pages with a form** (a controller editing a view model, e.g. a template or an OpenID application): the page renders an editor built by the display drivers of its view model, `@await DisplayAsync(Model.Editor)`, and the drivers place its shapes in cards. Follow `OrchardCore.Templates` (`TemplateController`, `TemplateDisplayDriver`) and the skill.
- The admin theme renders cards as fieldsets styled as Bootstrap cards (`card`, a `card-header` legend, `card-body`), and as plain fieldsets titled by their legends in a tab (e.g. the general, email and SMS settings), unless they hold a table, always expanded: never group fields in accordions, collapses or `<details>`.

### Action bar

Render the submit buttons in a `<div class="action-bar-bottom">` at the end of the form, ordered from the least to the most important action on every page: **Cancel** first, then the secondary actions marked with `action-bar-secondary` (such as **Delete** or **Preview**), and the main action (**Save**, **Create**, **Publish**) last. Keep that order in the markup, not with CSS, and give shapes placed in an `Actions` zone positions that follow it. Style **Cancel** and alternative actions with `btn-secondary`, destructive ones with `btn-danger`, and the main action with `btn-primary` (only the content item **Publish** uses `btn-success`). Modal dialog footers follow the same order: **Cancel** or **Close** first, the confirming action (**OK**, **Save**, **Delete**) last. See the `orchardcore-admin-edit-views` skill.

```cshtml
<div class="action-bar-bottom">
    <a class="btn btn-secondary cancel" role="button" asp-action="Index">@T["Cancel"]</a>
    <a class="btn btn-danger action-bar-secondary" asp-action="Delete" data-url-af="RemoveUrl UnsafeUrl">@T["Delete"]</a>
    <button class="btn btn-primary save" type="submit">@T["Save"]</button>
</div>
```

### Avoid

- A form, or a section of a form, outside of a card, card markup written in a view instead of a placement card, a heading row (`<h5>`, `<legend>`) starting a section, or fields grouped in an accordion or a collapse
- A hand-written list of content type checkboxes: render `@await Component.InvokeAsync("SelectContentTypes", new { selectedContentTypes, htmlName })`, a searchable picker showing the selection as tags, with select all
- The main action before **Cancel** or the secondary actions in the action bar or a modal dialog footer
- `mb-3`, `form-group`, or `form-label` as the row layout pattern
- Legacy helper methods such as `@Orchard.GetWrapperClasses()` or `@Orchard.GetLimitedWidthWrapperClasses()`
- Using `ocat-limited-wrapper` for text inputs, selects, paths, IDs, or other non-number fields unless the user explicitly requests compact width
- Mixing `ocat-end` and `ocat-end-offset` in the same row; choose exactly one based on whether the row has a left-column label
- A required field without `ocat-label-required` on its label, or an asterisk typed into the label text
- A `<label>` whose `for` doesn't match the id of a rendered, labelable control, e.g. `asp-for` on a property rendered as a hidden input or by a script, or a label captioning several controls or a read-only value
- Duplicate ids: when `asp-for` renders the same property twice, keep `asp-for` and give the copy a unique `id`, e.g. `id="@Html.IdFor(m => m.Scope)_Hidden"`
- An `input`, `select` or `textarea` with neither a `name` nor an `id`, including search boxes and controls generated by scripts

## Admin Index View Conventions

Every admin page that lists items (an index page, e.g. the content items, users, queries or workflows) renders them through the shared `AdminList` shape, following the `orchardcore-admin-index-views` skill in `.agents/skills/`. Read that skill before creating or changing an admin listing, so every list renders the same way, in the `List` and `Grid` layouts the site and the user choose.

### Required patterns

| Layer | Required pattern |
|---|---|
| Controller | Query the raw items and pass them in an `AdminListContext<TModel>` (`Source`, `Pager`, `Header` or `BulkActions`, ...). Never build the list shape or the row shapes. |
| View | Render the list with `<admin-list name="..." context="Model.List">` inside the page form, declaring the grid columns with `<admin-list-grid>` and `<admin-list-column>`. Import the tag helpers in the module's `_ViewImports.cshtml` with `@addTagHelper *, OrchardCore.Admin.Abstractions`. |
| Row display driver | Place every shape for both display types: `.Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")` for the `List` layout and `.Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Name:1")` for the column of the `Grid` layout. Register it in the feature owning the list. |
| Row template | `{Model}.SummaryAdmin.cshtml` renders the zones of the row, and its actions with `@await DisplayAsync(await Factory.CreateAdminListActionsAsync((IShape)Model))`. |
| Other modules | Add or change the columns of a list with an `IAdminListColumnsProvider` registered with `services.AddAdminListColumnsProvider<T>(listName)`, and fill them from their display driver with a `SummaryAdminGrid` location. |
| Tests | Add the page to `_lists` in `AdminListLayoutTests`, which renders every list as a grid and fails on a column that renders nothing. |

### Avoid

- A hand-written `<ul class="list-group">`, `<table>`, item count, select-all checkbox, bulk-action dropdown, empty state or pager for an admin listing
- Building row shapes in the controller, or passing prebuilt rows to the list
- A shape location without a display type, e.g. `.Location("Tags:5")`, or only a `SummaryAdmin` one: the shape is missing from its grid column
- A layout or actions layout of your own: the layouts are `List` and `Grid`, the actions layouts `Buttons` and `Menu`; customize them with templates and alternates such as `AdminList-{Name}.cshtml` and `AdminListCell-{Name}-{Column}.cshtml`
