namespace Ejafi.Seeder.Databases;

internal sealed record CatalogIndexColumn(DatabaseTableName Table, string IndexName, string? ColumnName, bool IsPrimaryKey, bool CanRepeatNull);
