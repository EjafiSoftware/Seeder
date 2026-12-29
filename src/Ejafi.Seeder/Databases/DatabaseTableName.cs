namespace Ejafi.Seeder.Databases;

/// <summary>Identifies a table, spelled as the database stores it. The schema is empty when the database doesn't have schemas.</summary>
public sealed record DatabaseTableName(string Schema, string Name)
{
    /// <summary>Formats the name for a message, not for SQL.</summary>
    public override string ToString() => Schema.Length == 0 ? Name : $"{Schema}.{Name}";
}
