using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "CORS Configuration",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Enables configuration of CORS settings.",
    Category = "Security")]

[assembly: FeatureVideo("OrchardCore.Cors", "CORS: Allow Other Sites to Call Your APIs", "https://www.youtube.com/watch?v=jkep9BfFLXM")]
