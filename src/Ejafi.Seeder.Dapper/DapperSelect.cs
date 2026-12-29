using System.Reflection;
using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal static class DapperSelect
{
    public const string RowLimitParameter = "maxRows";

    private const BindingFlags AnyConstructor = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static SelectCommand Create(DapperTable table) => new(
        table.Definition.Name,
        [.. FindColumns(table).Select(column => new SelectedColumn(column.Definition.Name, column.Alias))])
    {
        OrderBy = table.Definition.UniqueIndexes.FirstOrDefault(index => index.IsPrimaryKey)?.ColumnNames ?? [],
        RowLimitParameter = RowLimitParameter,
    };

    private static DapperColumn[] FindColumns(DapperTable table)
    {
        DapperColumn[] columns = [.. table.Columns.Where(column => column.Description.Member is not null)];
        var rowType = table.Description.RowType;
        if (rowType.GetConstructor(AnyConstructor, Type.EmptyTypes) is not null)
        {
            return columns;
        }

        return rowType
            .GetConstructors()
            .Select(constructor => MatchParameters(constructor, columns))
            .OrderByDescending(matches => matches.Length)
            .FirstOrDefault(matches => matches.Length > 0) ?? columns;
    }

    private static DapperColumn[] MatchParameters(ConstructorInfo constructor, DapperColumn[] columns)
    {
        var parameters = constructor.GetParameters();
        DapperColumn[] matches =
        [
            .. parameters
                .Select(parameter => Array.Find(columns, column => IsNamedBy(parameter, column)))
                .OfType<DapperColumn>(),
        ];
        return matches.Length == parameters.Length ? matches : [];
    }

    private static bool IsNamedBy(ParameterInfo parameter, DapperColumn column) =>
        string.Equals(parameter.Name, column.Description.Member?.Name, StringComparison.OrdinalIgnoreCase);
}
