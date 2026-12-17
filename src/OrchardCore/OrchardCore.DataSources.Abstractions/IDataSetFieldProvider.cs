namespace OrchardCore.DataSources;

/// <summary>
/// Adds fields to a data set that another feature's data source describes and reads, such as a user's display name on
/// the users data set. The data source still decides who may read the data set: a provider only fills its fields for
/// the records the source has already read for the caller.
/// </summary>
/// <remarks>
/// A data source that accepts providers lists their fields after its own in the schema, and asks them to fill their
/// fields once per batch of records it reads, only when the consumer uses one of them. A provider field whose name the
/// source or an earlier provider already uses is ignored.
/// </remarks>
public interface IDataSetFieldProvider
{
    /// <summary>
    /// Lists the fields the provider adds to a data set.
    /// </summary>
    /// <param name="source">The technical name of the data source.</param>
    /// <param name="dataSet">The technical name of the data set.</param>
    /// <param name="context">The caller context.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The fields added, or an empty list when the provider adds nothing to this data set.</returns>
    ValueTask<IReadOnlyList<DataField>> GetFieldsAsync(string source, string dataSet, DataSourceContext context, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fills the values of the provider's fields for a batch of records.
    /// </summary>
    /// <param name="batch">The records read and the fields to fill.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task that completes when the values are set.</returns>
    ValueTask FillAsync(DataSetFieldBatch batch, CancellationToken cancellationToken = default);
}
