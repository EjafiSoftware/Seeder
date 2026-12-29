namespace Ejafi.Seeder.Databases;

/// <summary>Asks for a table's first rows.</summary>
public sealed record SelectCommand(DatabaseTableName Table, IReadOnlyList<SelectedColumn> Columns)
{
    /// <summary>The columns to sort by, which can be empty.</summary>
    public required IReadOnlyList<string> OrderBy { get; init; }

    /// <summary>The parameter that holds the most rows to read, without a marker such as <c>@</c>.</summary>
    public required string RowLimitParameter { get; init; }
}
