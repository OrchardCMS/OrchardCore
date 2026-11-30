using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Workflows",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Workflows module provides tools and APIs to create custom workflows",
    Category = "Workflows"
)]

[assembly: Feature(
    Id = "OrchardCore.Workflows",
    Name = "Workflows",
    Description = "The Workflows module provides tools and APIs to create custom workflows",
    Dependencies = ["OrchardCore.Liquid", "OrchardCore.Scripting"],
    Category = "Workflows"
)]

[assembly: Feature(
    Id = "OrchardCore.Workflows.Http",
    Name = "HTTP Workflows Activities",
    Description = "Provides HTTP-related services and activities.",
    Dependencies = ["OrchardCore.Workflows"],
    Category = "Workflows"
)]

[assembly: Feature(
    Id = "OrchardCore.Workflows.Timers",
    Name = "Timer Workflows Activities",
    Description = "Provides timer-based services and activities.",
    Dependencies = ["OrchardCore.Workflows"],
    Category = "Workflows"
)]

[assembly: Feature(
    Id = "OrchardCore.Workflows.Session",
    Name = "Session Workflows Activities",
    Description = "Provides 'YesSql' Session-related activities.",
    Dependencies = ["OrchardCore.Workflows"],
    Category = "Workflows"
)]

[assembly: FeatureVideo("OrchardCore.Workflows", "Workflows: Automate Tasks Without Writing Code", "https://www.youtube.com/watch?v=_nlyO00Cusc")]
[assembly: FeatureVideo("OrchardCore.Workflows", "Workflows: Events, Tasks and Outcomes", "https://www.youtube.com/watch?v=0Nu728nj938")]
[assembly: FeatureVideo("OrchardCore.Workflows", "Workflow Instances: Follow and Troubleshoot Each Run", "https://www.youtube.com/watch?v=SoduJoUp6Rs")]
[assembly: FeatureVideo("OrchardCore.Workflows", "Workflows in Depth: Expressions, Variables, Branches and Loops", "https://www.youtube.com/watch?v=jcUHIQeiUR0")]
[assembly: FeatureVideo("OrchardCore.Workflows", "Workflows: Create, Update and Publish Content Automatically", "https://www.youtube.com/watch?v=d8eJUVHGMHI")]
[assembly: FeatureVideo("OrchardCore.Workflows", "Workflows: Send an Email When Content Is Published", "https://www.youtube.com/watch?v=1VGSI2vwPqg")]
[assembly: FeatureVideo("OrchardCore.Workflows", "Workflows: React to Registrations, Sign-Ins and Role Changes", "https://www.youtube.com/watch?v=5OSh78XTbI4")]
[assembly: FeatureVideo("OrchardCore.Workflows.Http", "HTTP Workflows: Handle Requests and Call Web APIs", "https://www.youtube.com/watch?v=iJ1bmOI-bvg")]
[assembly: FeatureVideo("OrchardCore.Workflows.Timers", "Timer Workflows: Run Tasks on a Schedule", "https://www.youtube.com/watch?v=afsRRLc6MW0")]
[assembly: FeatureVideo("OrchardCore.Workflows.Session", "Workflows and the Database Session: Commit, Fork and Join", "https://www.youtube.com/watch?v=qGmjXRYENVI")]
