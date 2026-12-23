namespace OrchardCore.DisplayManagement.Descriptors;

/// <summary>
/// Describes the shapes of all the enabled features, for instance from their files.
/// </summary>
/// <remarks>
/// What it finds in a feature is shared by all the tenants, so it is asked once for the shapes of a feature: it must skip
/// the ones of <see cref="ShapeTableBuilder.ExcludedFeatureIds"/>.
/// </remarks>
public interface IShapeTableHarvester : IShapeTableProvider;
