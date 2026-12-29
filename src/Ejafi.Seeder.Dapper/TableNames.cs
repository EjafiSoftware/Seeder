using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace Ejafi.Seeder.Dapper;

internal static class TableNames
{
    private const string EntitySuffix = "Entity";

    public static CatalogTable FindTable(Type rowType, IReadOnlyList<CatalogTable> tables)
    {
        CatalogTable[] matches = rowType.GetCustomAttribute<TableAttribute>() is { } attribute
            ? [.. tables.Where(table => IsNamedBy(attribute, table))]
            : [.. tables.Where(table => IsNamedAfter(rowType, table))];
        return matches switch
        {
            [var table] => table,
            [] => throw new SeedException(rowType, $"The database doesn't have a table for {rowType.Name}. Put [Table] on the type to give the table's name."),
            _ => throw new SeedException(
                rowType,
                $"{rowType.Name} matches {string.Join(" and ", matches.Select(table => table.QuotedName))}. Put [Table] on the type to give one table's name and schema."),
        };
    }

    private static bool IsNamedBy(TableAttribute attribute, CatalogTable table) =>
        string.Equals(attribute.Name, table.Name, StringComparison.OrdinalIgnoreCase)
        && (attribute.Schema is null || string.Equals(attribute.Schema, table.SchemaName, StringComparison.OrdinalIgnoreCase));

    private static bool IsNamedAfter(Type rowType, CatalogTable table)
    {
        var hasSuffix = rowType.Name.Length > EntitySuffix.Length && rowType.Name.EndsWith(EntitySuffix, StringComparison.Ordinal);
        var singular = hasSuffix ? rowType.Name[..^EntitySuffix.Length] : rowType.Name;
        string[] names = [singular, $"{singular}s", $"{singular}es", $"{singular[..^1]}ies"];
        return names.Contains(table.Name.Replace("_", string.Empty, StringComparison.Ordinal), StringComparer.OrdinalIgnoreCase);
    }
}
