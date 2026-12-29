namespace Ejafi.Seeder.Databases;

/// <summary>A row to add. The database fills the columns that <paramref name="Values"/> leaves out, which can be all of them.</summary>
public sealed record InsertRow(IReadOnlyList<InsertValue> Values);
