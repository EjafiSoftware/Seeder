using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal static class TableNames
{
    private const string EntitySuffix = "Entity";

    public static DatabaseTableName FindTable(Type rowType, IReadOnlyList<DatabaseTableName> tables)
    {
        DatabaseTableName[] matches = rowType.GetCustomAttribute<TableAttribute>() is { } attribute
            ? FindNamedBy(attribute, tables)
            : [.. tables.Where(table => IsNamedAfter(rowType, table))];
        return matches switch
        {
            [var table] => table,
            [] => throw new SeedException(rowType, $"The database doesn't have a table for {rowType.Name}. Put [Table] on the type to give the table's name."),
            _ => throw new SeedException(
                rowType,
                $"{rowType.Name} matches {string.Join(" and ", matches.Select(table => table.ToString()))}. Put [Table] on the type to give one table's name and schema."),
        };
    }

    private static DatabaseTableName[] FindNamedBy(TableAttribute attribute, IReadOnlyList<DatabaseTableName> tables)
    {
        DatabaseTableName[] exact = [.. tables.Where(table => IsNamedBy(attribute, table, StringComparison.Ordinal))];
        return exact.Length > 0 ? exact : [.. tables.Where(table => IsNamedBy(attribute, table, StringComparison.OrdinalIgnoreCase))];
    }

    private static bool IsNamedBy(TableAttribute attribute, DatabaseTableName table, StringComparison comparison) =>
        string.Equals(attribute.Name, table.Name, comparison)
        && (attribute.Schema is null || string.Equals(attribute.Schema, table.Schema, StringComparison.OrdinalIgnoreCase));

    private static bool IsNamedAfter(Type rowType, DatabaseTableName table)
    {
        var hasSuffix = rowType.Name.Length > EntitySuffix.Length && rowType.Name.EndsWith(EntitySuffix, StringComparison.Ordinal);
        var singular = hasSuffix ? rowType.Name[..^EntitySuffix.Length] : rowType.Name;
        string[] names = [singular, $"{singular}s", $"{singular}es", $"{singular[..^1]}ies"];
        return names.Contains(table.Name.Replace("_", string.Empty, StringComparison.Ordinal), StringComparer.OrdinalIgnoreCase);
    }
}
