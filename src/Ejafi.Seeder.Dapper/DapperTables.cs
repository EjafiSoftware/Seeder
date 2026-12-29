using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal sealed class DapperTables(IReadOnlyDictionary<Type, DapperTable> tables)
{
    public static async Task<DapperTables> ReadAsync(DapperSession session, IReadOnlyList<Type> rowTypes, CancellationToken cancellationToken)
    {
        var names = await session.Backend.ReadTableNamesAsync(session.Database, cancellationToken);
        var typesByTable = MatchRowTypes(rowTypes, names);
        var definitions = await session.Backend.ReadTablesAsync(session.Database, [.. typesByTable.Keys], cancellationToken);
        foreach (var (name, rowType) in typesByTable)
        {
            if (!definitions.Any(definition => definition.Name == name))
            {
                throw new SeedException(rowType, $"The database doesn't describe {name}. Check that the login can read it.");
            }
        }

        var builder = new DapperTableBuilder(definitions, typesByTable);
        return new DapperTables(definitions.Select(builder.Build).ToDictionary(table => table.Description.RowType));
    }

    public DapperTable GetTable(Type rowType) =>
        tables.GetValueOrDefault(rowType)
        ?? throw new SeedException(rowType, $"The plan made a {rowType.Name}, which isn't one of its row types.");

    private static Dictionary<DatabaseTableName, Type> MatchRowTypes(IReadOnlyList<Type> rowTypes, IReadOnlyList<DatabaseTableName> names)
    {
        var types = new Dictionary<DatabaseTableName, Type>();
        foreach (var rowType in rowTypes)
        {
            var table = TableNames.FindTable(rowType, names);
            if (!types.TryAdd(table, rowType))
            {
                throw new SeedException(
                    rowType,
                    $"{rowType.Name} and {types[table].Name} both match {table}. A plan can use one type for each table.");
            }
        }

        return types;
    }
}
