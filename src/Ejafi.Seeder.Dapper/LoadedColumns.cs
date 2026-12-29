using System.Reflection;

namespace Ejafi.Seeder.Dapper;

internal static class LoadedColumns
{
    private const BindingFlags AnyConstructor = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static IReadOnlyList<DapperColumn> Find(DapperTable table)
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
