---
title: Taxonomies
description: Create taxonomies such as categories and tags, organize their terms in a tree, let editors pick terms on content items, and filter the content list by term.
technical_manual:
  - reference/modules/Taxonomies/README.md
  - topics/content-relationships/README.md
---

# Taxonomies

A **taxonomy** is a list of words used to classify content: *Categories* (*News*, *Events*, *Tutorials*), *Tags* (*space*, *earth*, *exploration*), *Regions*, *Departments*. Each word is a **term**, and terms can have child terms to form a tree (**Europe → France → Paris**). Editors then pick terms on their content items with a **Taxonomy Field**, and each term gets a page on the site that lists the content items classified with it.

| | |
| --- | --- |
| **Menu** | **Content → Content Items** (taxonomies are content items of the **Taxonomy** type), **Settings → Taxonomy filters** |
| **Permission** | *Manage taxonomies* (add, edit, delete terms; settings) and the usual content permissions on the **Taxonomy** type |
| **Feature** | **Taxonomies** (`OrchardCore.Taxonomies`), **Taxonomies Contents List Filters** (`OrchardCore.Taxonomies.ContentsAdminList`) |

A site set up with the **Blog** recipe already has two taxonomies, **Tags** and **Categories**, used by the **Tags** and **Category** fields of blog posts. On that site, **Content → Taxonomy** lists them.

## Prepare a term content type

Each term is a small content item. Before you create a taxonomy, you need a content type for its terms (the Blog recipe has **Tag** and **Category**).

1. Open **Design → Content definition → Content types** and click **Create new type**, for example *Region*.
2. Add the **Title** part, and the **Autoroute** part if each term should have its own page on the site.
3. On the type, untick **Creatable** and **Listable**: terms are created only inside their taxonomy.
4. Click **Save**.

To give each term a page, open the **Autoroute** part settings on the term type and tick **Manage contained item routes**. See [Content types](content-types.md) and [URLs and homepage](urls-and-homepage.md).

## Create a taxonomy

1. Open **Content → Content Items**, click **New** (or the create button) and choose **Taxonomy**.
2. Type the **Title**, for example *Regions*.
3. Pick the **Term content type**, for example **Region**. This field is required. Only content types without a stereotype are offered.
4. Tick **Route contained items** if the terms should have their own pages (the term type also needs **Autoroute**).
5. Click **Publish**.

The taxonomy also has an **Alias** and a **Permalink**, both generated from the title when you leave them empty.

!!! note
    You can add terms only after the taxonomy is saved once. Until then the **Add ...** button doesn't show.

## Add terms

![The editor of a taxonomy, with its terms](images/taxonomy.webp)

1. Open the taxonomy's editor (**Content → Content Items**, then **Edit** on the taxonomy).
2. Click **Add ...** (for example **Add Region**) above the list of terms.
3. Fill in the term's editor (**New ...**), at least its **Title**, and click **Save term**.
4. You are back in the taxonomy editor. Click **Publish** on the taxonomy to make the new terms live.

To add a child term, click **Add** on the row of the parent term instead.

!!! warning "Publish the taxonomy after changing terms"
    The **Taxonomy** type is draftable: adding, editing or deleting a term changes a draft of the taxonomy. The Taxonomy fields in editors already offer the draft terms, but the site keeps showing the published taxonomy until you click **Publish** on it. While the taxonomy has unpublished changes, the editor of a term shows a warning saying so.

## Edit, move and delete terms

Each term row has three buttons:

- **Edit** opens the term's editor, where **Save term** saves your changes in the taxonomy.
- **Add** adds a child term under it.
- **Delete** removes the term and its child terms, after you confirm.

To reorder terms or change their parent, drag a term up, down, or to the right under another term in the tree. Then click **Publish** (or **Save draft**) on the taxonomy. If you leave the page without saving, the screen warns you that you reordered the taxonomy.

## Add a Taxonomy field to a content type

1. Open **Design → Content definition → Content types** and click **Edit** on the type, for example **Article**.
2. Click **Add field**, type a **Display name** (for example *Region*), pick **Taxonomy Field** and click **Save and configure**.
3. Fill in the settings below and click **Save**.

| Setting | What it does |
| --- | --- |
| **Placeholder** | The text shown in an empty tags box. |
| **Hint** | Help text shown under the field in the editor. |
| **Taxonomy** | The taxonomy whose terms editors pick from. |
| **Required** | At least one term must be selected. |
| **Unique** | Only one term can be selected (radio buttons instead of check boxes). |
| **Leaves only** | Only terms without child terms can be selected. |
| **What type of editor should be used?** | **Standard** shows the whole tree with a check box (or radio button) per term. **Tags** shows a drop-down list with a search box where editors type to find terms. |
| **Open** | Only for the **Tags** editor. Editors can create a tag by typing it and pressing Enter. Only the tag's title is set. |
| **What type of display mode should be used?** | **Standard** or **Tags** (the selected terms shown as tags on the site). |

The Blog recipe uses the **Tags** editor for the **Tags** field and **Standard** with **Unique** and **Leaves only** for the **Category** field.

## Pick terms on a content item

- With the **Standard** editor, tick the terms you want (or pick one radio button when only one is allowed). Grayed-out terms are parents that can't be picked because only leaves are allowed.
- With the **Tags** editor, click the list (*Type to search*, or the field's placeholder), type in its search box, and pick a term. The picked terms are shown as tags under the list; click a tag to take it off. When the field is **Unique**, the list holds the picked term, and its **×** button clears it. When the field is **Open**, type a new word and press Enter, or click **Create the tag: ...**, to create it.

A tag created this way is added at the top level of the taxonomy, and the taxonomy is published for you so the new tag can be used straight away. Creating tags needs the *Manage taxonomies* permission.

If the field shows *The taxonomy could not be found. Please check the settings for this field.*, the taxonomy picked in the field settings was deleted. Ask your site builder to choose another one.

## Term pages on the site

When the taxonomy has **Route contained items** ticked and the term type has an **Autoroute** part with **Manage contained item routes**, each term has its own address, for example `/categories/news`. The term's page lists the published content items classified with that term, a page at a time.

## Filter the content list by term

With the **Taxonomies Contents List Filters** feature on, you can filter **Content → Content Items** by term.

1. Open **Settings → Taxonomy filters**.
2. Under **Taxonomies**, tick the taxonomies to offer as filters, for example **Tags** and **Categories**.
3. Click **Save**.

The content items list now has one drop-down per taxonomy. Pick a term to show the items classified with it, **Show all** to show every item that has any term of that taxonomy, or **Clear filter** to remove the filter. When you filter the list by a content type, only the taxonomies used by a field of that type are offered.

!!! example "See it in practice"
    [Build a blog](../use-cases/build-a-blog.md) walks through this step by step.

## Videos

This video explains how taxonomies categorize your content.

<!-- video:taxonomies-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ZamtKKu53Lo" title="Taxonomies: Categorize Your Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates a taxonomy and organizes its terms.

<!-- video:taxonomies-create-terms -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/3VE0pO491kw" title="Taxonomies: Create a Taxonomy and Organize Its Terms" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video adds categories and tags to content items with the Taxonomy field.

<!-- video:taxonomies-field-and-tags -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Ev9Ie1MVrhM" title="Taxonomy Field: Categories and Tags on Your Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video shows the term pages that list the content items of a term.

<!-- video:taxonomies-term-pages -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/NmtoLt7F65o" title="Taxonomies: Term Pages That List Their Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video filters the content items list by term.

<!-- video:taxonomies-contents-list-filters -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/YthQGl_C0B0" title="Taxonomies: Filter the Content Items List by Term" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
