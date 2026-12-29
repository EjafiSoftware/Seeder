namespace Ejafi.Seeder.Dapper;

internal sealed record CatalogForeignKeyColumn(
    int ForeignKeyId,
    int TableId,
    int ColumnId,
    int ParentTableId,
    int ParentColumnId,
    string ParentTableName);
