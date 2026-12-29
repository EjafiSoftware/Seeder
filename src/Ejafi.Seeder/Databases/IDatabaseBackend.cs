namespace Ejafi.Seeder.Databases;

/// <summary>Teaches Seeder one kind of database, for every ORM package that reads the schema from the database. Add your own with <see cref="SeedPlan.UseBackend"/>.</summary>
public interface IDatabaseBackend
{
    /// <summary>The most parameters to put in one insert command, counting one for each column of each row. A command always holds at least one row.</summary>
    int MaxParameters { get; }

    /// <summary>Whether the session's database is the kind this backend handles. It must return false for any other database, so check the connection's type or run only SQL that works everywhere, because a failed command can end the caller's transaction.</summary>
    Task<bool> IsSupportedAsync(DatabaseSession session, CancellationToken cancellationToken);

    /// <summary>Lists the tables that rows can be added to, leaving out the database's own.</summary>
    Task<IReadOnlyList<DatabaseTableName>> ReadTableNamesAsync(DatabaseSession session, CancellationToken cancellationToken);

    /// <summary>Describes the tables in <paramref name="names"/>, which <see cref="ReadTableNamesAsync"/> returned.</summary>
    Task<IReadOnlyList<DatabaseTable>> ReadTablesAsync(
        DatabaseSession session,
        IReadOnlyList<DatabaseTableName> names,
        CancellationToken cancellationToken);

    /// <summary>Writes the SQL that reads saved rows.</summary>
    string FormatSelect(SelectCommand command);

    /// <summary>Writes the SQL that inserts every row of <paramref name="command"/>. When it returns columns, each result row holds the inserted row's position in <see cref="InsertCommand.Rows"/>, in a column called <see cref="InsertCommand.PositionColumn"/>, and then the returned columns in order. The result rows can be split over several result sets.</summary>
    string FormatInsert(InsertCommand command);

    /// <summary>Converts a value to what the database's driver needs in order to save it in <paramref name="column"/> unchanged.</summary>
    DatabaseParameter CreateParameter(DatabaseColumn column, object value);
}
