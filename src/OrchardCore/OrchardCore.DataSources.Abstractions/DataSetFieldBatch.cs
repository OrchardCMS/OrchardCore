namespace OrchardCore.DataSources;

/// <summary>
/// A batch of records a data source read, whose values an <see cref="IDataSetFieldProvider"/> fills for its fields.
/// </summary>
public sealed class DataSetFieldBatch
{
    private readonly Dictionary<string, int> _positions;
    private readonly object[][] _values;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataSetFieldBatch"/> class.
    /// </summary>
    /// <param name="source">The technical name of the data source.</param>
    /// <param name="dataSet">The technical name of the data set.</param>
    /// <param name="context">The caller context.</param>
    /// <param name="records">The records the source read, such as users or content items.</param>
    /// <param name="fields">The names of the provider's fields to fill.</param>
    public DataSetFieldBatch(string source, string dataSet, DataSourceContext context, IReadOnlyList<object> records, IReadOnlyList<string> fields)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(fields);

        Source = source;
        DataSet = dataSet;
        Context = context;
        Records = records;
        Fields = fields;
        _positions = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var index = 0; index < fields.Count; index++)
        {
            _positions.TryAdd(fields[index], index);
        }

        _values = new object[records.Count][];

        for (var index = 0; index < records.Count; index++)
        {
            _values[index] = new object[fields.Count];
        }
    }

    /// <summary>
    /// Gets the technical name of the data source.
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// Gets the technical name of the data set.
    /// </summary>
    public string DataSet { get; }

    /// <summary>
    /// Gets the caller context.
    /// </summary>
    public DataSourceContext Context { get; }

    /// <summary>
    /// Gets the records the source read. Their type is the source's own, such as <c>User</c> for the users data set.
    /// </summary>
    public IReadOnlyList<object> Records { get; }

    /// <summary>
    /// Gets the names of the provider's fields the consumer uses, which the provider fills.
    /// </summary>
    public IReadOnlyList<string> Fields { get; }

    /// <summary>
    /// Sets the value of a field for a record.
    /// </summary>
    /// <param name="record">The position of the record in <see cref="Records"/>.</param>
    /// <param name="field">The name of the field, one of <see cref="Fields"/>; any other name is ignored.</param>
    /// <param name="value">The value, of a type that suits the field's <see cref="DataFieldType"/>.</param>
    public void SetValue(int record, string field, object value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(record);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(record, Records.Count);

        if (field is not null && _positions.TryGetValue(field, out var position))
        {
            _values[record][position] = value;
        }
    }

    /// <summary>
    /// Gets the value set for a field of a record.
    /// </summary>
    /// <param name="record">The position of the record in <see cref="Records"/>.</param>
    /// <param name="field">The name of the field.</param>
    /// <returns>The value, or <see langword="null"/> when none was set.</returns>
    public object GetValue(int record, string field)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(record);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(record, Records.Count);

        return field is not null && _positions.TryGetValue(field, out var position) ? _values[record][position] : null;
    }
}
