namespace Ejafi.Seeder.Databases;

/// <summary>A row to add. The database fills the columns that <paramref name="Values"/> leaves out.</summary>
public sealed record InsertRow(IReadOnlyList<InsertValue> Values);
