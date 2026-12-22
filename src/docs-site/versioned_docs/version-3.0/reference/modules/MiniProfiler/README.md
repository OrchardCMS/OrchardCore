---
last_update:
  date: 2024-12-17
page_authors:
  - "Zoltán Lehóczky"
  - "James Pretorius"
  - "Gábor Pór"
  - "Hisham Bin Ateya"
---

# Mini Profiler (`OrchardCore.MiniProfiler`)

The module lets you use [Mini Profiler](https://miniprofiler.com/) to troubleshoot performance issues and generally to profile the performance of the application. Just enable the corresponding feature.

By default, the module will display the Mini Profiler performance widget on the frontend only. If you want to enable it for the admin too then use the `AllowMiniProfilerOnAdmin()` extension method to set the `MiniProfilerOptions.EnableOnAdmin` option (see the [documentation on configuration](../Configuration/README.md)).

## Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/tFLZ4Ha7PZE" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
