using System.Reflection;
using Dapper;

namespace Ejafi.Seeder.Dapper;

internal sealed class DapperTableBuilder(CatalogDetails details, IReadOnlyDictionary<int, Type> typesByTableId)
{
    private readonly Dictionary<int, Dictionary<int, DapperColumn>> _columns = typesByTableId.ToDictionary(
        pair => pair.Key,
        pair => CreateColumns(SqlMapper.GetTypeMap(pair.Value), details.Columns[pair.Key]));

    public DapperTable Build(CatalogTable table)
    {
        var rowType = typesByTableId[table.Id];
        var columns = _columns[table.Id];
        var indexes = details.UniqueColumns[table.Id].ToLookup(column => column.IndexId);
        var foreignKeys = details.ForeignKeyColumns[table.Id].ToLookup(column => column.ForeignKeyId);
        var description = new SeedTable
        {
            RowType = rowType,
            Columns = [.. columns.Values.Select(column => column.Description)],
            ForeignKeys = [.. foreignKeys.Select(CreateForeignKey)],
            UniqueConstraints = [.. indexes.Select(CreateUniqueConstraint)],
            Navigations = FindPropertiesWithoutColumn(rowType, columns.Values),
        };
        return new DapperTable(table.QuotedName, [.. columns.Values], description)
        {
            KeyColumns =
            [
                .. details.UniqueColumns[table.Id]
                    .Where(column => column.IsPrimaryKey)
                    .Select(column => columns[column.ColumnId]),
            ],
        };
    }

    private static Dictionary<int, DapperColumn> CreateColumns(SqlMapper.ITypeMap typeMap, IEnumerable<CatalogColumn> columns) =>
        columns.ToDictionary(column => column.Id, column => new DapperColumn(column, CreateDescription(typeMap, column)));

    private static SeedColumn CreateDescription(SqlMapper.ITypeMap typeMap, CatalogColumn column) => new()
    {
        Member = typeMap.GetMember(column.Name)?.Property,
        IsNullable = column.IsNullable,
        IsFilledByDatabase = column.IsFilledByDatabase,
        MaxLength = column.MaxLength,
        Precision = column.Precision,
        Scale = column.Scale,
    };

    private static PropertyInfo[] FindPropertiesWithoutColumn(Type rowType, IEnumerable<DapperColumn> columns)
    {
        var mapped = columns
            .Select(column => column.Description.Member?.Name)
            .ToHashSet();
        return
        [
            .. rowType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0)
                .Where(property => !mapped.Contains(property.Name)),
        ];
    }

    private SeedForeignKey CreateForeignKey(IEnumerable<CatalogForeignKeyColumn> foreignKeyColumns)
    {
        CatalogForeignKeyColumn[] links = [.. foreignKeyColumns];
        SeedColumn[] columns = [.. links.Select(link => _columns[link.TableId][link.ColumnId].Description)];
        var parentType = typesByTableId.GetValueOrDefault(links[0].ParentTableId);
        return new SeedForeignKey
        {
            ParentType = parentType,
            ParentName = parentType?.Name ?? links[0].ParentTableName,
            Columns = columns,
            ParentColumns = [.. links.Select(FindParentColumn)],
            IsRequired = Array.TrueForAll(columns, column => !column.IsNullable),
        };
    }

    private SeedColumn FindParentColumn(CatalogForeignKeyColumn link) =>
        _columns.TryGetValue(link.ParentTableId, out var columns) ? columns[link.ParentColumnId].Description : new SeedColumn();

    private SeedUniqueConstraint CreateUniqueConstraint(IEnumerable<CatalogUniqueColumn> indexColumns)
    {
        CatalogUniqueColumn[] keys = [.. indexColumns];
        return new SeedUniqueConstraint([.. keys.Select(key => _columns[key.TableId][key.ColumnId].Description)])
        {
            CanRepeatNull = keys[0].IsFiltered,
        };
    }
}
