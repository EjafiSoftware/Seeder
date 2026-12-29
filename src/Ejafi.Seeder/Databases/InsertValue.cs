namespace Ejafi.Seeder.Databases;

/// <summary>A column's value, as the name of the parameter that holds it without a marker such as <c>@</c>, or null to save null.</summary>
public sealed record InsertValue(DatabaseColumn Column, string? ParameterName);
