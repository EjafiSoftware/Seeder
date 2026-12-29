using System.Data.Common;
using Dapper;

namespace Ejafi.Seeder.Dapper;

internal sealed class SqlServerCatalog(DbConnection connection, DbTransaction transaction)
{
    private const string TablesSql = """
        SELECT
            t.object_id AS Id,
            s.name AS SchemaName,
            t.name AS Name,
            QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) AS QuotedName
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        WHERE t.is_ms_shipped = 0 AND t.temporal_type <> 1;
        """;

    private const string DetailsSql = """
        SELECT
            c.object_id AS TableId,
            c.column_id AS Id,
            c.name AS Name,
            QUOTENAME(c.name) AS QuotedName,
            CASE
                WHEN types.name = N'timestamp' THEN N'binary(8)'
                ELSE COALESCE(described.system_type_name, described.user_type_name)
            END AS SqlType,
            c.is_nullable AS IsNullable,
            c.is_identity AS IsIdentity,
            CAST(CASE
                WHEN c.is_computed = 1 OR c.generated_always_type <> 0 OR types.name = N'timestamp' THEN 1
                ELSE 0
            END AS bit) AS IsReadOnly,
            CAST(CASE
                WHEN COLUMNPROPERTY(c.object_id, c.name, 'UserDataAccess') = 1 THEN 0
                WHEN COLUMNPROPERTY(c.object_id, c.name, 'SystemDataAccess') = 1 THEN 0
                ELSE 1
            END AS bit) AS CanOutput,
            CAST(CASE WHEN c.default_object_id <> 0 THEN 1 ELSE 0 END AS bit) AS HasDefault,
            CASE
                WHEN c.max_length = -1 THEN NULL
                WHEN types.name IN (N'nchar', N'nvarchar') THEN c.max_length / 2
                WHEN types.name IN (N'char', N'varchar', N'binary', N'varbinary') THEN CAST(c.max_length AS int)
            END AS MaxLength,
            CASE
                WHEN types.name IN (N'decimal', N'numeric', N'money', N'smallmoney') THEN CAST(c.precision AS int)
            END AS Precision,
            CAST(c.scale AS int) AS Scale
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        INNER JOIN sys.columns AS c ON c.object_id = t.object_id
        CROSS APPLY sys.dm_exec_describe_first_result_set(
            N'SELECT * FROM ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name), NULL, 0) AS described
        LEFT JOIN sys.types AS types ON types.user_type_id = c.system_type_id
        WHERE t.object_id IN @tableIds AND described.name COLLATE DATABASE_DEFAULT = c.name
        ORDER BY c.object_id, c.column_id;

        SELECT
            i.object_id AS TableId,
            i.index_id AS IndexId,
            ic.column_id AS ColumnId,
            i.is_primary_key AS IsPrimaryKey,
            CAST(CASE
                WHEN CHARINDEX(QUOTENAME(c.name) + N' IS NOT NULL', i.filter_definition) > 0 THEN 1
                ELSE 0
            END AS bit) AS IsNullFilteredOut
        FROM sys.indexes AS i
        INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE i.object_id IN @tableIds AND i.is_unique = 1 AND ic.key_ordinal > 0
        ORDER BY i.object_id, i.index_id, ic.key_ordinal;

        SELECT
            fkc.constraint_object_id AS ForeignKeyId,
            fkc.parent_object_id AS TableId,
            fkc.parent_column_id AS ColumnId,
            fkc.referenced_object_id AS ParentTableId,
            fkc.referenced_column_id AS ParentColumnId,
            OBJECT_NAME(fkc.referenced_object_id) AS ParentTableName
        FROM sys.foreign_key_columns AS fkc
        WHERE fkc.parent_object_id IN @tableIds
        ORDER BY fkc.constraint_object_id, fkc.constraint_column_id;
        """;

    public async Task<IReadOnlyList<CatalogTable>> ReadTablesAsync(CancellationToken cancellationToken)
    {
        var tables = await connection.QueryAsync<CatalogTable>(new CommandDefinition(TablesSql, transaction: transaction, cancellationToken: cancellationToken));
        return [.. tables];
    }

    public async Task<CatalogDetails> ReadDetailsAsync(IReadOnlyList<int> tableIds, CancellationToken cancellationToken)
    {
        await using var results = await connection.QueryMultipleAsync(
            new CommandDefinition(DetailsSql, new { tableIds }, transaction, cancellationToken: cancellationToken));
        var columns = await results.ReadAsync<CatalogColumn>();
        var uniqueColumns = await results.ReadAsync<CatalogUniqueColumn>();
        var foreignKeyColumns = await results.ReadAsync<CatalogForeignKeyColumn>();
        return new CatalogDetails(
            columns.ToLookup(column => column.TableId),
            uniqueColumns.ToLookup(column => column.TableId),
            foreignKeyColumns.ToLookup(column => column.TableId));
    }
}
