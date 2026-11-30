using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Lists",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Lists",
    Name = "Lists",
    Description = "Introduces a preconfigured container-enabled content type.",
    Dependencies = ["OrchardCore.ContentTypes"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Lists", "Lists: Group Content Items in a Container", "https://www.youtube.com/watch?v=vkE32ZCRHXE")]
[assembly: FeatureVideo("OrchardCore.Lists", "Lists: Ordering, Paging and Contained Types", "https://www.youtube.com/watch?v=qOUnxBy9_Tw")]
[assembly: FeatureVideo("OrchardCore.Lists", "Lists in Templates: Liquid Filters for Containers and Their Items", "https://www.youtube.com/watch?v=IXGsED-FvrA")]
