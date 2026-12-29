namespace Ejafi.Seeder.Databases;

/// <summary>Asks for rows to be added to one table.</summary>
public sealed record InsertCommand(DatabaseTable Table, IReadOnlyList<InsertRow> Rows, IReadOnlyList<DatabaseColumn> ReturnedColumns)
{
    /// <summary>The name of the result column that holds a row's position.</summary>
    public const string PositionColumn = "Position";
}
