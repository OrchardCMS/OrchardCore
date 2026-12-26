---
aliases:
  - samples/snippet1/
  - samples/snippet2/
  - samples/snippet3/
---

# Samples

The Markdown these docs support, to check how it looks. Pages are plain Markdown: Liquid's `{{ }}` and generics such as `List<T>` need no escaping.

## Notes

:::note

A neutral aside.

:::

:::tip[A title of its own]

A helpful suggestion.

:::

:::info

More information.

:::

:::warning

Something that can bite.

:::

:::danger

Something that can't be undone.

:::

## Details

<details>
<summary>Open details</summary>

Content with **Markdown**.

</details>

## Tabs

::::tabs

:::tab[Liquid]

```liquid
{{ Model.ContentItem | display_text }}
```

:::

:::tab[Razor]

```cshtml
@Model.ContentItem.DisplayText
```

:::

::::

A tab can hold more than code. It needs one more colon outside for each level of blocks inside:

:::::tabs

::::tab[Windows]

:::note

A note in a tab.

:::

::::

::::tab[Linux]

- List item a
- List item b

::::

:::::

## Code

```csharp title="Startup.cs" {3}
public override void ConfigureServices(IServiceCollection services)
{
    services.AddScoped<IMyService, MyService>();
}
```

## Label table

| | |
| --- | --- |
| **Menu** | **Tools → Features** |
| **Feature** | **Features** (`OrchardCore.Features`) |

## Task list

- [x] Item 1
  - [x] Item A
  - [ ] Item B
- [ ] Item 2

## Emoji

😄 ❤️ 👍

## Links

- Just paste links directly in the document like this: https://orchardcore.net.
- Link to another page by its file, so the link is checked: [Writing docs](../contributing/contributing-documentation.md).

## Strikethrough

~~Delete me~~
