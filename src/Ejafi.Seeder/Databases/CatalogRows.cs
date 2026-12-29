namespace Ejafi.Seeder.Databases;

internal sealed class CatalogRows(
    IReadOnlyList<CatalogColumn> columns,
    IReadOnlyList<CatalogIndexColumn> indexColumns,
    IReadOnlyList<CatalogLink> links)
{
    private readonly ILookup<DatabaseTableName, DatabaseColumn> _columns = columns.ToLookup(column => column.Table, column => column.Column);
    private readonly ILookup<DatabaseTableName, CatalogIndexColumn> _indexColumns = indexColumns.ToLookup(column => column.Table);
    private readonly ILookup<DatabaseTableName, CatalogLink> _links = links.ToLookup(link => link.Table);

    public IReadOnlyList<DatabaseTable> CreateTables() => [.. _columns.Select(table => CreateTable(table.Key))];

    private static DatabaseUniqueIndex CreateIndex(IEnumerable<CatalogIndexColumn> indexColumns)
    {
        CatalogIndexColumn[] keys = [.. indexColumns];
        return new DatabaseUniqueIndex([.. keys.Select(key => key.ColumnName).OfType<string>()])
        {
            IsPrimaryKey = keys[0].IsPrimaryKey,
            CanRepeatNull = Array.TrueForAll(keys, key => key.CanRepeatNull),
        };
    }

    private static DatabaseForeignKey CreateForeignKey(IEnumerable<CatalogLink> foreignKeyLinks)
    {
        CatalogLink[] keys = [.. foreignKeyLinks];
        return new DatabaseForeignKey(
            [.. keys.Select(key => key.ColumnName)],
            keys[0].ParentTable,
            [.. keys.Select(key => key.ParentColumnName)]);
    }

    private DatabaseTable CreateTable(DatabaseTableName name)
    {
        var columnNames = _columns[name]
            .Select(column => column.Name)
            .ToHashSet();
        return new DatabaseTable(name)
        {
            Columns = [.. _columns[name]],
            UniqueIndexes =
            [
                .. _indexColumns[name]
                    .GroupBy(column => column.IndexName)
                    .Where(index => index.All(column => column.ColumnName is { } columnName && columnNames.Contains(columnName)))
                    .Select(CreateIndex),
            ],
            ForeignKeys =
            [
                .. _links[name]
                    .GroupBy(link => link.ForeignKeyName)
                    .Where(foreignKey => foreignKey.All(link => columnNames.Contains(link.ColumnName)))
                    .Select(CreateForeignKey),
            ],
        };
    }
}
