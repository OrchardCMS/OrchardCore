using YesSql;
using YesSql.Provider.MySql;
using YesSql.Provider.PostgreSql;
using YesSql.Provider.Sqlite;
using YesSql.Provider.SqlServer;

namespace OrchardCore.ContentManagement.GraphQL.Queries.Predicates;

public class PredicateQuery : IPredicateQuery
{
    private readonly IEnumerable<IIndexPropertyProvider> _propertyProviders;

    private readonly HashSet<string> _usedAliases = [];
    private readonly Dictionary<string, (string alias, bool isPartial)> _aliases = [];
    private readonly Dictionary<string, string> _tableAliases = [];

    public PredicateQuery(
        IConfiguration configuration,
        IEnumerable<IIndexPropertyProvider> propertyProviders)
    {
        Dialect = configuration.SqlDialect;
        _propertyProviders = propertyProviders;
    }

    public ISqlDialect Dialect { get; set; }

    public IDictionary<string, object> Parameters { get; } = new Dictionary<string, object>();

    public string NewQueryParameter(object value)
    {
        var count = Parameters.Count;
        var parameterName = $"@x{count + 1}";

        Parameters.Add(parameterName, value);

        return parameterName;
    }

    public void CreateAlias(string path, string alias)
        => CreateAlias(path, alias, false);

    public void CreateAlias(string path, string alias, bool isPartial)
    {
        ArgumentNullException.ThrowIfNull(path);

        ArgumentNullException.ThrowIfNull(alias);

        _aliases[path] = (alias, isPartial);
    }

    public void CreateTableAlias(string path, string tableAlias)
    {
        ArgumentNullException.ThrowIfNull(path);

        ArgumentNullException.ThrowIfNull(tableAlias);

        _tableAliases[path] = tableAlias;
    }

    public void SearchUsedAlias(string propertyPath)
    {
        ArgumentNullException.ThrowIfNull(propertyPath);

        // Check if there's an alias for the full path
        // aliasPart.Alias -> AliasFieldIndex.Alias
        if (_aliases.TryGetValue(propertyPath, out var alias))
        {
            _usedAliases.Add(alias.alias);
            return;
        }

        var index = IndexOfUnquoted(propertyPath, '.');

        // if empty prefix, use default (empty alias)
        var aliasPath = index == -1 ? string.Empty : propertyPath[..index];

        // get the actual index from the alias
        if (_aliases.TryGetValue(aliasPath, out alias))
        {
            // get the index property provider fore the alias
            var propertyProvider = _propertyProviders.FirstOrDefault(x => x.IndexName.Equals(alias.alias, StringComparison.OrdinalIgnoreCase));

            if (propertyProvider != null)
            {
                if (propertyProvider.TryGetValue(propertyPath[(index + 1)..], out var columnName))
                {
                    _usedAliases.Add(alias.alias);
                }
            }
            else
            {
                _usedAliases.Add(alias.alias);
            }
        }
        // else: No aliases registered for this path, return the formatted path.
    }

    public string GetColumnName(string propertyPath)
    {
        ArgumentNullException.ThrowIfNull(propertyPath);

        // Check if there's an alias for the full path
        // aliasPart.Alias -> AliasFieldIndex.Alias
        if (_aliases.TryGetValue(propertyPath, out var alias))
        {
            if (alias.isPartial)
            {
                var tableAlias = _tableAliases[alias.alias];

                var propertyProvider = _propertyProviders.FirstOrDefault(x => x.IndexName.Equals(alias.alias, StringComparison.OrdinalIgnoreCase)) ??
                                       _propertyProviders.FirstOrDefault(x => string.IsNullOrEmpty(x.IndexName));

                if (propertyProvider != null)
                {
                    if (propertyProvider.TryGetValue(propertyPath, out var columnName))
                    {
                        return EnsureQuotes(tableAlias, columnName);
                    }
                }

                return EnsureQuotes(tableAlias, alias.alias);
            }

            return EnsureQuotes(alias.alias);
        }

        var index = IndexOfUnquoted(propertyPath, '.');

        // if empty prefix, use default (empty alias)
        var aliasPath = index == -1 ? string.Empty : propertyPath[..index];

        // get the actual index from the alias
        if (_aliases.TryGetValue(aliasPath, out alias))
        {
            if (!_tableAliases.TryGetValue(alias.alias, out var tableAlias))
            {
                throw new InvalidOperationException($"Missing table alias for path {alias.alias}.");
            }

            // get the index property provider fore the alias
            var propertyProvider = _propertyProviders.FirstOrDefault(x => x.IndexName.Equals(alias.alias, StringComparison.OrdinalIgnoreCase));

            if (propertyProvider != null)
            {
                if (propertyProvider.TryGetValue(propertyPath[(index + 1)..], out var columnName))
                {
                    // Switch the given alias in the path with the mapped alias.
                    // aliasPart.alias -> AliasPartIndex.Alias
                    return EnsureQuotes(tableAlias, columnName);
                }
            }
            else
            {
                // no property provider exists; hope sql is case-insensitive (will break postgres; property providers must be supplied for postgres)
                // Switch the given alias in the path with the mapped alias.
                // aliasPart.Alias -> AliasPartIndex.alias
                return EnsureQuotes(tableAlias, propertyPath[(index + 1)..]);
            }
        }

        // No aliases registered for this path, return the formatted path.
        return EnsureQuotes(propertyPath);
    }

    public IEnumerable<string> GetUsedAliases()
    {
        return _usedAliases;
    }

    private string EnsureQuotes(string alias)
    {
        var index = IndexOfUnquoted(alias, '.');
        return index == -1
            ? (IsQuoted(alias) ? alias : Dialect.QuoteForColumnName(alias))
            : EnsureQuotes(alias[..index], alias[(index + 1)..]);
    }

    private string EnsureQuotes(string tableAlias, string columnName)
    {
        if (!IsQuoted(tableAlias))
        {
            tableAlias = Dialect.QuoteForAliasName(tableAlias);
        }

        if (!IsQuoted(columnName))
        {
            columnName = Dialect.QuoteForColumnName(columnName);
        }

        return $"{tableAlias}.{columnName}";
    }

    private bool IsQuoted(string value)
    {
        if (value.Length >= 2)
        {
            var (startQuote, endQuote) = GetQuoteChars(Dialect);
            return value[0] == startQuote && value[^1] == endQuote;
        }

        return false;
    }

    private int IndexOfUnquoted(string value, char c)
    {
        var startIndex = 0;

        while (true)
        {
            var index = value.IndexOf(c, startIndex);

            if (index < 0)
            {
                return -1;
            }

            var (startQuote, endQuote) = GetQuoteChars(Dialect);
            var startQuoteIndex = value.IndexOf(startQuote, startIndex);

            if (startQuoteIndex >= 0 && startQuoteIndex < index)
            {
                var endQuoteIndex = value.IndexOf(endQuote, startQuoteIndex + 1);

                if (endQuoteIndex >= index)
                {
                    startIndex = endQuoteIndex + 1;
                    continue;
                }
            }

            return index;
        }
    }

    private static (char startQuote, char endQuote) GetQuoteChars(ISqlDialect dialect)
        => dialect switch
        {
            MySqlDialect => ('`', '`'),
            PostgreSqlDialect => ('"', '"'),
            SqliteDialect or
            SqlServerDialect => ('[', ']'),
            _ => ExtractQuoteChars(dialect),
        };

    private static (char startQuote, char endQuote) ExtractQuoteChars(ISqlDialect dialect)
    {
        var quoted = dialect.QuoteForColumnName("alias");
        return (quoted[0], quoted[^1]);
    }
}
