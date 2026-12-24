using System.Data.Common;
using Dapper;
using OrchardCore.ContentLocalization.Records;
using OrchardCore.ContentManagement.Records;
using YesSql;

namespace OrchardCore.ContentLocalization.Indexes;

/// <summary>
/// Adds the missing <see cref="LocalizationSetIndex"/> records of content items saved while the index didn't exist or
/// the feature was disabled, so that every content item version has one.
/// </summary>
internal static class LocalizationSetIndexBackfill
{
    /// <summary>
    /// Adds the records with a single statement, as loading and saving every content item version takes too long on a large site.
    /// </summary>
    public static Task RunAsync(DbTransaction transaction, IConfiguration configuration)
    {
        var dialect = configuration.SqlDialect;
        var setIndex = GetTable<LocalizationSetIndex>();
        var documentId = dialect.QuoteForColumnName(nameof(LocalizationSetIndex.DocumentId));
        var localizationSet = dialect.QuoteForColumnName(nameof(LocalizationSetIndex.LocalizationSet));
        var contentItemId = dialect.QuoteForColumnName(nameof(ContentItemIndex.ContentItemId));

        // The localized index only has the active versions of the items, which share their localization set with the other versions.
        var sql =
            $"""
            INSERT INTO {setIndex} ({documentId}, {localizationSet})
            SELECT item.{documentId}, localized.{localizationSet}
            FROM {GetTable<ContentItemIndex>()} item
            LEFT JOIN (
                SELECT {contentItemId}, MAX({localizationSet}) AS {localizationSet}
                FROM {GetTable<LocalizedContentItemIndex>()}
                GROUP BY {contentItemId}
            ) localized ON localized.{contentItemId} = item.{contentItemId}
            WHERE NOT EXISTS (SELECT 1 FROM {setIndex} existing WHERE existing.{documentId} = item.{documentId})
            """;

        // No timeout, as the time it takes depends on the number of content items.
        return transaction.Connection.ExecuteAsync(sql, transaction: transaction, commandTimeout: 0);

        string GetTable<TIndex>()
            => dialect.QuoteForTableName(configuration.TablePrefix + configuration.TableNameConvention.GetIndexTable(typeof(TIndex)), configuration.Schema);
    }
}
