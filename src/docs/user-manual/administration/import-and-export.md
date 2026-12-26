---
title: Import and export
description: Build deployment plans that export content, settings and configuration, download or send them, import packages and JSON, and export content items from the content list.
technical_manual:
  - reference/modules/Deployment/README.md
  - reference/modules/Deployment.Remote/README.md
  - reference/modules/Recipes/README.md
  - reference/modules/Contents/README.md
---

# Import and export

Import and export moves content and configuration from one site to another: from a test site to the live site, between tenants, or into a backup file. You describe what to export in a **deployment plan**, a list of **steps** such as "all content of these types", "the site settings" or "all roles". When you run the plan, Orchard Core writes a **package**, a `.zip` file with a `Recipe.json` file inside, that another site can import.

| | |
| --- | --- |
| **Menu** | **Tools → Deployments → Plans**, **Package import** and **JSON import**; **Settings → Deployment targets** |
| **Permission** | *Manage deployment plans* and *Export Data*, both, to open **Plans**, create and change plans and run them. *Import Data* to import. Administrators have them by default. |
| **Feature** | **Deployment** (`OrchardCore.Deployment`) |

!!! warning "Importing changes the site right away"
    An import runs the package as a [recipe](recipes.md): it adds or replaces content, settings and configuration as soon as you click **Import**, with no preview and no undo. *Import Data* is marked as a security-critical permission. Import only packages you trust, and try them on a test site first.

To send a plan straight to another site instead of downloading a file, see [Remote deployment](remote-deployment.md). For a step-by-step example, see [Copy content between sites](../use-cases/copy-content-between-sites.md).

## Create a deployment plan

![The Deployment Plans list](images/deployment-plans.webp)

1. Open **Tools → Deployments → Plans** and click **Add deployment plan**.
2. Type a **Name**. It is required and must be unique.
3. Click **Create**.
4. Click **Manage steps** in the plan's row.
5. Click **Add step**. The **Available Steps** window lists every step, grouped by category on the left. Type in **Filter** to find one.
6. Click **Add** on the step you want, fill in its options if it has any, and click **Create**.
7. Repeat for each step.

On the plan's screen, each step shows a summary with **Edit** and **Delete** buttons. Drag a step by its handle to change the order: steps run in that order on import, so put content type definitions before the content that uses them.

## Steps you can add

The steps offered depend on the features turned on in your site; each feature adds the steps for its own data. These are the steps of the main features:

### Content

| Step | What it exports |
| --- | --- |
| **All content** | The published version of every content item. Option: **Export as setup recipe**. |
| **Content** | The content items of the content types you tick. Option: **Export as setup recipe**. |
| **Content Item** | One content item, by its **Content item ID**. The **Add to deployment plan** action of the content list adds this step for you. |
| **Queried content items** | The content items returned by a saved **Query**, with optional **Parameters** as JSON. The query must be set to return documents. Option: **Export as setup recipe**. See [Queries](../search/queries.md). |
| **Update content definitions** | The content types and parts you tick (or all of them with **Include all content types and parts definitions.**), merged into the target site's definitions. |
| **Replace content definitions** | The same, but replacing the target site's definitions of those types and parts. |
| **Delete content definitions** | Deletes the content types and parts you tick on the target site. |
| **Media** | The media files you tick, or all of them with **Include all media.**. The files are added to the package. |
| **All media profiles** | Every media profile. |
| **All layers** | Every layer and its rules. |
| **All queries** | Every saved query. |
| **All sitemaps** | Every sitemap. |
| **Admin menus** | Every custom admin menu. |
| **All shortcode templates** | Every shortcode template. |
| **Export content to deployment target** | The content items chosen in the content list, see [Export content items from the content list](#export-content-items-from-the-content-list). |

**Export as setup recipe** writes the content so it can be used in a setup recipe. Links between content items, such as Content Picker, Taxonomy and Tags fields and list items, are lost and a developer has to fix them by hand, so leave it unticked for an ordinary copy.

### Design and development

| Step | What it exports |
| --- | --- |
| **Themes** | The selected site theme and admin theme. |
| **All templates** | Every template. |
| **All admin templates** | Every admin template. |
| **All placements** | Every placement defined in **Design → Placements**. |

### Users, security and settings

| Step | What it exports |
| --- | --- |
| **All roles** | Every role and its permissions. |
| **All users** | Every user account. |
| **Custom user settings** | All or some custom user settings. |
| **Site settings** | The general site settings you tick, such as the site name, time zone, page size or home page. |
| **Custom settings** | All or some custom settings. |
| **All features** | Which features are on and off. Option: **Ignore disabled features**, to export only the features that are on. |
| **All feature profiles** | Every tenant feature profile. |
| **All rate limit policies** | Every rate limit policy. |
| **Secrets** | Every secret. Without an **Encryption key**, only the names and details of the secrets are exported; with one, their values are exported encrypted, and the target site needs the same key to read them. |
| **... settings** | One step for each settings page, for example **Admin settings**, **Audit Trail settings**, **CORS settings**, **Culture settings**, **Login settings**, **Phone login settings**, **Registration settings**, **Reset password settings**, **Security settings**, **Reverse proxy settings**, **ReCaptcha settings**, **Google Analytics settings**, **Microsoft Entra ID settings**, **OpenID server settings** and others. |

### Search, languages, workflows and data

| Step | What it exports or does |
| --- | --- |
| **Index profiles** | All or some search index definitions. |
| **Lucene search indexes**, **Elasticsearch search indexes**, **Azure AI Search indexes** | All or some indexes of that search engine. |
| **Rebuild indexes**, **Reset indexes** and their Lucene, Elasticsearch and Azure AI Search versions | Rebuilds or resets the chosen indexes on the target site after the import, see [Site search](../search/site-search.md). |
| **Search settings** | The site search settings. |
| **Translations** | The translations of the cultures and categories you choose, see [Localization](../content/localization.md). |
| **Dynamic data translations** | Every dynamic data translation. |
| **All workflows** | Every workflow. |
| **Data pipelines** | All or some data pipelines, without the secrets of their steps. |

### Deployment

| Step | What it does |
| --- | --- |
| **Deployment plans** | All or some deployment plans, so the target site gets the same plans. |
| **Recipe file** | Sets the name, description, author and other details written at the top of `Recipe.json`. Tick **Setup recipe** when a developer will use the package as a setup recipe. |
| **JSON recipe** | Adds recipe steps that you paste as JSON. Ask a developer for the JSON. |
| **Custom file** | Adds a file to the package: type its **File name** and **File content**. |

## Run a plan and download the package

1. Open **Tools → Deployments → Plans**.
2. Click **Manage steps** in the plan's row.
3. Click **Execute**.
4. In **Available Targets**, click **Select** under **File Download**.

Your browser downloads a `.zip` file named after the plan. It contains `Recipe.json` and any files the steps added, such as media. The other targets in the window are remote sites, see [Remote deployment](remote-deployment.md).

## Manage plans

In **Tools → Deployments → Plans**, each row has **Manage steps**, **Edit** (to rename the plan) and **Delete**. Type in **Search** to filter the list. To delete several plans, tick them and choose **Delete** in the **Actions** menu above the list.

## Import a package

![The Package Import screen](images/package-import.webp)

1. Open **Tools → Deployments → Package import** on the site that receives the data.
2. Click **Select a file** and choose the `.zip` package, or a single `.json` recipe file.
3. Click **Import**.

With the [Jobs](../settings/jobs.md) feature on, the package is imported in the background: you see *The deployment package is imported in the background. View its run.* Click **View its run** to follow it. Its status tells whether it **Succeeded** or **Failed**, with the errors.

Without the Jobs feature, you wait for the import. You see *Deployment package imported.* when it worked. If a step fails, you see *The import failed with the following errors: ...*.

If a `.json` file isn't valid JSON, you see *The recipe is written in an incorrect JSON format.* and nothing is imported. A step that needs a feature that isn't turned on in this site is skipped without a message, so turn on the same features as the source site first, or include the **All features** step.

## Import JSON

![The JSON Import screen](images/json-import.webp)

To import a recipe without a file, for example steps a developer sent you:

1. Open **Tools → Deployments → JSON import**.
2. Paste the recipe into **JSON**. It is required.
3. Click **Import**.

If the text isn't valid JSON, you see *The recipe is written in an incorrect JSON format.* and nothing is imported. The page keeps the text you pasted, so you can correct it and import again.

With the Jobs feature on, you see *The recipe is imported in the background. View its run.*, as for a package. If a step fails, the errors are on the page of the run, and you have to paste the corrected text again.

Without the Jobs feature, you see *Recipe imported successfully!* when it worked. If a step fails, you see *The import failed with the following errors: ...*, and the page keeps the text you pasted.

## Export content items from the content list

Three features add export actions to **Content → Content Items**, see [Content items](../content/content-items.md):

| Feature | Actions it adds |
| --- | --- |
| **Add Content To Deployment Plan** (`OrchardCore.Contents.Deployment.AddToDeploymentPlan`) | **Add to deployment plan** in a row's **Actions** menu, and **Add to deployment plan** in the bulk **Actions** menu. Pick the plan in **Available Deployment Plans** and click **Select**. A **Content Item** step is added to the plan for each item. Needs *Manage deployment plans* and *Export Data*, and permission to edit the items. |
| **View Or Download Content As JSON** (`OrchardCore.Contents.Deployment.Download`) | **View as JSON** and **Download as JSON** in a row's **Actions** menu. When the item has a draft, you get **View draft as JSON**, **Download draft as JSON**, **View published as JSON** and **Download published as JSON**. The view page has a **Download** button. Needs *Export Data* and permission to edit the item. |
| **Export Content To Deployment Target** (`OrchardCore.Contents.Deployment.ExportContentToDeploymentTarget`) | **Export to deployment target** in a row's **Actions** menu (**Export draft to deployment target** and **Export published to deployment target** when the item has a draft), and **Export to deployment target** in the bulk **Actions** menu. Pick a target in **Available Targets** and click **Select**: **File Download** downloads a package, a remote instance receives it directly. The bulk action exports the published versions only. Needs *Export Data*. |

### Choose the plan used by Export to Deployment Target

**Export to deployment target** runs a deployment plan that contains the **Export content to deployment target** step, with the items you chose. Turning the feature on creates a plan named **Export content to deployment plan target** for this. You can add other steps to that plan, for example the content definitions.

To use another plan:

1. Create the plan and add the **Export content to deployment target** step to it.
2. Open **Settings → Deployment targets**.
3. Pick the plan in **Deployment Plan**.
4. Click **Save**.

If the page says *No export content to deployment target plans found. Create a deployment plan and add an 'Export content to deployment target' step to it.*, add that step to a plan first. The page needs *Manage deployment plans*.

!!! example "See it in practice"
    [Copy content between sites](../use-cases/copy-content-between-sites.md) walks through this step by step.

## Videos

This video moves configuration and content between sites with deployment.

<!-- video:deployment-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FdvZOOeoi9A" title="Deployment: Move Configuration and Content Between Sites" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video chooses what to export with a deployment plan.

<!-- video:deployment-plans -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/IdScRa614tg" title="Deployment Plans: Choose What to Export" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video imports a package or JSON into a site.

<!-- video:deployment-import -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/8NVMg07NQwU" title="Import: Package and JSON Import" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video exports content from the content list: download it, add it to a plan or send it.

<!-- video:deployment-content-actions -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/WifB7PNJ8v4" title="Export Content From the List: Download, Add to Plan, Send" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
