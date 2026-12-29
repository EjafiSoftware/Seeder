namespace Ejafi.Seeder.Databases;

/// <summary>A column to read, and the name to give it in the result, or null to keep its own.</summary>
public sealed record SelectedColumn(string Name, string? Alias = null);
