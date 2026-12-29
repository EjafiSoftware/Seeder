namespace Ejafi.Seeder.Dapper;

internal sealed class DapperTables
{
    private readonly Dictionary<Type, DapperTable> _tables;

    private DapperTables(Dictionary<Type, DapperTable> tables) => _tables = tables;

    public static async Task<DapperTables> ReadAsync(
        SqlServerCatalog catalog,
        IReadOnlyList<Type> rowTypes,
        CancellationToken cancellationToken)
    {
        var catalogTables = await catalog.ReadTablesAsync(cancellationToken);
        var tablesByType = rowTypes.ToDictionary(rowType => rowType, rowType => TableNames.FindTable(rowType, catalogTables));
        var typesByTableId = FindTypesByTableId(tablesByType);
        var details = await catalog.ReadDetailsAsync([.. typesByTableId.Keys], cancellationToken);
        var builder = new DapperTableBuilder(details, typesByTableId);
        return new DapperTables(tablesByType.ToDictionary(pair => pair.Key, pair => builder.Build(pair.Value)));
    }

    public DapperTable GetTable(Type rowType) =>
        _tables.GetValueOrDefault(rowType)
        ?? throw new SeedException(rowType, $"The plan made a {rowType.Name}, which isn't one of its row types.");

    private static Dictionary<int, Type> FindTypesByTableId(Dictionary<Type, CatalogTable> tablesByType)
    {
        var types = new Dictionary<int, Type>();
        foreach (var (rowType, table) in tablesByType)
        {
            if (!types.TryAdd(table.Id, rowType))
            {
                throw new SeedException(
                    rowType,
                    $"{rowType.Name} and {types[table.Id].Name} both match {table.QuotedName}. A plan can use one type for each table.");
            }
        }

        return types;
    }
}
