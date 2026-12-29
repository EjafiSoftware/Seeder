namespace Ejafi.Seeder.Dapper;

internal sealed record CatalogUniqueColumn(int TableId, int IndexId, int ColumnId, bool IsPrimaryKey, bool IsNullFilteredOut);
