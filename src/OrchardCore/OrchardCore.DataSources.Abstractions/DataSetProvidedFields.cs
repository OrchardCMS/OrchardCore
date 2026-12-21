namespace OrchardCore.DataSources;

/// <summary>
/// The fields that <see cref="IDataSetFieldProvider"/>s add to one data set of a data source, ready for the source to
/// list in its schema and fill as it reads. A data source loads them once per schema or read.
/// </summary>
public sealed class DataSetProvidedFields
{
    private readonly string _source;
    private readonly string _dataSet;
    private readonly IReadOnlyList<(IDataSetFieldProvider Provider, DataField[] Fields)> _providers;

    private DataSetProvidedFields(string source, string dataSet, IReadOnlyList<(IDataSetFieldProvider Provider, DataField[] Fields)> providers)
    {
        _source = source;
        _dataSet = dataSet;
        _providers = providers;
        Fields = providers.SelectMany(entry => entry.Fields).ToArray();
    }

    /// <summary>
    /// Gets the fields the providers add, in the order of the providers, after the source's own.
    /// </summary>
    public IReadOnlyList<DataField> Fields { get; }

    /// <summary>
    /// Lists the fields the providers add to a data set. A field whose name the source or an earlier provider uses is
    /// left out.
    /// </summary>
    /// <param name="providers">The registered providers.</param>
    /// <param name="source">The technical name of the data source.</param>
    /// <param name="dataSet">The technical name of the data set.</param>
    /// <param name="ownFields">The names of the fields the source provides itself.</param>
    /// <param name="context">The caller context.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The provided fields.</returns>
    public static async Task<DataSetProvidedFields> LoadAsync(
        IEnumerable<IDataSetFieldProvider> providers,
        string source,
        string dataSet,
        IEnumerable<string> ownFields,
        DataSourceContext context,
        CancellationToken cancellationToken = default)
    {
        var names = new HashSet<string>(ownFields ?? [], StringComparer.OrdinalIgnoreCase);
        var entries = new List<(IDataSetFieldProvider, DataField[])>();

        foreach (var provider in providers ?? [])
        {
            var fields = (await provider.GetFieldsAsync(source, dataSet, context, cancellationToken) ?? [])
                .Where(field => !string.IsNullOrEmpty(field?.Name) && names.Add(field.Name))
                .ToArray();

            if (fields.Length > 0)
            {
                entries.Add((provider, fields));
            }
        }

        return new DataSetProvidedFields(source, dataSet, entries);
    }

    /// <summary>
    /// Reads the values of the provided fields for a batch of records, asking only the providers whose fields the
    /// consumer uses.
    /// </summary>
    /// <param name="records">The records the source read.</param>
    /// <param name="usedFields">The fields the consumer uses, or an empty set when it uses every field.</param>
    /// <param name="context">The caller context.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>For each record, the values of <see cref="Fields"/> in their order; a field nobody uses is left
    /// <see langword="null"/>.</returns>
    public async Task<object[][]> ReadAsync(
        IReadOnlyList<object> records,
        ISet<string> usedFields,
        DataSourceContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(records);

        var values = new object[records.Count][];

        for (var index = 0; index < records.Count; index++)
        {
            values[index] = new object[Fields.Count];
        }

        if (records.Count == 0 || Fields.Count == 0)
        {
            return values;
        }

        var offset = 0;

        foreach (var (provider, fields) in _providers)
        {
            var used = fields
                .Where(field => usedFields is null || usedFields.Count == 0 || usedFields.Contains(field.Name))
                .Select(field => field.Name)
                .ToArray();

            if (used.Length > 0)
            {
                var batch = new DataSetFieldBatch(_source, _dataSet, context, records, used);

                await provider.FillAsync(batch, cancellationToken);

                for (var record = 0; record < records.Count; record++)
                {
                    for (var position = 0; position < fields.Length; position++)
                    {
                        values[record][offset + position] = batch.GetValue(record, fields[position].Name);
                    }
                }
            }

            offset += fields.Length;
        }

        return values;
    }
}
