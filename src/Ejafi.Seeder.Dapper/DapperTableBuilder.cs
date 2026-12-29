using System.Reflection;
using Dapper;

namespace Ejafi.Seeder.Dapper;

internal sealed class DapperTableBuilder(CatalogDetails details, IReadOnlyDictionary<int, Type> typesByTableId)
{
    private readonly Dictionary<int, Dictionary<int, DapperColumn>> _columns = typesByTableId.ToDictionary(
        pair => pair.Key,
        pair => CreateColumns(SqlMapper.GetTypeMap(pair.Value), details.Columns[pair.Key], details.UniqueColumns[pair.Key]));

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
            ForeignKeys = [.. foreignKeys.Where(links => links.All(link => columns.ContainsKey(link.ColumnId))).Select(CreateForeignKey)],
            UniqueConstraints = [.. indexes.Where(keys => keys.All(key => columns.ContainsKey(key.ColumnId))).Select(CreateUniqueConstraint)],
            Navigations = FindPropertiesWithoutColumn(rowType, columns.Values),
        };
        return new DapperTable(table.QuotedName, [.. columns.Values], description)
        {
            KeyColumns =
            [
                .. details.UniqueColumns[table.Id]
                    .Where(column => column.IsPrimaryKey && columns.ContainsKey(column.ColumnId))
                    .Select(column => columns[column.ColumnId]),
            ],
        };
    }

    private static Dictionary<int, DapperColumn> CreateColumns(
        SqlMapper.ITypeMap typeMap,
        IEnumerable<CatalogColumn> columns,
        IEnumerable<CatalogUniqueColumn> uniqueColumns)
    {
        var primaryKeyByColumnId = uniqueColumns.ToLookup(column => column.ColumnId, column => column.IsPrimaryKey);
        return columns.ToDictionary(column => column.Id, column => CreateColumn(typeMap, column, [.. primaryKeyByColumnId[column.Id]]));
    }

    private static DapperColumn CreateColumn(SqlMapper.ITypeMap typeMap, CatalogColumn column, bool[] primaryKeyByIndex)
    {
        var member = typeMap.GetMember(column.Name)?.Property;
        var isKey = primaryKeyByIndex.Contains(true);
        var description = new SeedColumn
        {
            Member = member,
            IsNullable = column.IsNullable,
            IsFilledByDatabase = column.IsIdentity || column.IsReadOnly || (column.HasDefault && (isKey || member is null)),
            MaxLength = column.MaxLength,
            Precision = column.Precision,
            Scale = column.Scale,
        };
        var isUsed = member is not null || primaryKeyByIndex.Length > 0;
        return new DapperColumn(column, description, description.IsFilledByDatabase && column.CanOutput && isUsed);
    }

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
        _columns.GetValueOrDefault(link.ParentTableId)?.GetValueOrDefault(link.ParentColumnId)?.Description ?? new SeedColumn();

    private SeedUniqueConstraint CreateUniqueConstraint(IEnumerable<CatalogUniqueColumn> indexColumns)
    {
        CatalogUniqueColumn[] keys = [.. indexColumns];
        return new SeedUniqueConstraint([.. keys.Select(key => _columns[key.TableId][key.ColumnId].Description)])
        {
            CanRepeatNull = Array.TrueForAll(keys, key => key.IsNullFilteredOut || !_columns[key.TableId][key.ColumnId].Definition.IsNullable),
        };
    }
}
