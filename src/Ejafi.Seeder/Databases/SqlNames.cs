namespace Ejafi.Seeder.Databases;

internal sealed class SqlNames(Func<string, string> quote)
{
    public string Quote(string name) => quote(name);

    public string FormatTable(DatabaseTableName table) => $"{quote(table.Schema)}.{quote(table.Name)}";

    public string FormatColumns(IEnumerable<SelectedColumn> columns) =>
        string.Join(", ", columns.Select(column => column.Alias is null ? quote(column.Name) : $"{quote(column.Name)} AS {quote(column.Alias)}"));

    public string FormatOrder(IReadOnlyList<string> columnNames) =>
        columnNames.Count == 0 ? string.Empty : $"ORDER BY {string.Join(", ", columnNames.Select(quote))}";
}
