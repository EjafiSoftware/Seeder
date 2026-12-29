namespace Ejafi.Seeder.Dapper;

internal sealed record CatalogColumn(
    int TableId,
    int Id,
    string Name,
    string QuotedName,
    string SqlType,
    bool IsNullable,
    bool IsIdentity,
    bool IsReadOnly,
    bool CanOutput,
    bool HasDefault,
    int? MaxLength,
    int? Precision,
    int Scale);
