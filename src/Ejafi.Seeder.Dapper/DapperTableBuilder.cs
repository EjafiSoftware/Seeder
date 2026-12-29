using System.Reflection;
using Dapper;
using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal sealed class DapperTableBuilder(IReadOnlyList<DatabaseTable> definitions, IReadOnlyDictionary<DatabaseTableName, Type> typesByTable)
{
    private readonly Dictionary<DatabaseTableName, Dictionary<string, DapperColumn>> _columns = definitions.ToDictionary(
        definition => definition.Name,
        definition => CreateColumns(definition, SqlMapper.GetTypeMap(typesByTable[definition.Name])));

    public DapperTable Build(DatabaseTable definition)
    {
        var rowType = typesByTable[definition.Name];
        DapperColumn[] columns = [.. definition.Columns.Select(column => _columns[definition.Name][column.Name])];
        var description = new SeedTable
        {
            RowType = rowType,
            Columns = [.. columns.Select(column => column.Description)],
            ForeignKeys = [.. definition.ForeignKeys.Select(foreignKey => CreateForeignKey(definition.Name, foreignKey))],
            UniqueConstraints = [.. definition.UniqueIndexes.Select(index => CreateUniqueConstraint(definition.Name, index))],
            Navigations = FindPropertiesWithoutColumn(rowType, columns),
        };
        return new DapperTable(definition, columns, description);
    }

    private static Dictionary<string, DapperColumn> CreateColumns(DatabaseTable definition, SqlMapper.ITypeMap typeMap)
    {
        var mapped = definition.Columns.ToDictionary(column => column.Name, column => typeMap.GetMember(column.Name)?.Property);
        var claimedNames = mapped.Values
            .Select(member => member?.Name)
            .ToHashSet();
        var columns = new Dictionary<string, DapperColumn>();
        foreach (var column in definition.Columns)
        {
            var member = mapped[column.Name] ?? FindWithoutUnderscores(column, typeMap);
            var isClaimed = mapped[column.Name] is null && !claimedNames.Add(member?.Name);
            columns[column.Name] = CreateColumn(definition, column, isClaimed ? null : member) with
            {
                Alias = mapped[column.Name] is null && !isClaimed ? member?.Name : null,
            };
        }

        return columns;
    }

    private static PropertyInfo? FindWithoutUnderscores(DatabaseColumn column, SqlMapper.ITypeMap typeMap) =>
        typeMap.GetMember(column.Name.Replace("_", string.Empty, StringComparison.Ordinal))?.Property;

    private static DapperColumn CreateColumn(DatabaseTable definition, DatabaseColumn column, PropertyInfo? member)
    {
        DatabaseUniqueIndex[] indexes = [.. definition.UniqueIndexes.Where(index => index.ColumnNames.Contains(column.Name))];
        var isKey = Array.Exists(indexes, index => index.IsPrimaryKey);
        var isFilledByDatabase = column.IsIdentity
            || column.HasSequenceDefault
            || column.IsReadOnly
            || (column.HasDefault && (isKey || member is null));
        var description = new SeedColumn
        {
            Member = member,
            IsNullable = column.IsNullable,
            IsFilledByDatabase = isFilledByDatabase,
            MaxLength = column.MaxLength,
            Precision = column.Precision,
            Scale = column.Scale,
        };
        return new DapperColumn(column, description)
        {
            IsReturned = isFilledByDatabase && column.CanReturn && (member is not null || indexes.Length > 0),
        };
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

    private SeedForeignKey CreateForeignKey(DatabaseTableName table, DatabaseForeignKey foreignKey)
    {
        SeedColumn[] columns = [.. foreignKey.ColumnNames.Select(name => _columns[table][name].Description)];
        var parentType = typesByTable.GetValueOrDefault(foreignKey.ParentTable);
        return new SeedForeignKey
        {
            ParentType = parentType,
            ParentName = parentType?.Name ?? foreignKey.ParentTable.Name,
            Columns = columns,
            ParentColumns = [.. foreignKey.ParentColumnNames.Select(name => FindParentColumn(foreignKey.ParentTable, name))],
            IsRequired = Array.TrueForAll(columns, column => !column.IsNullable),
        };
    }

    private SeedColumn FindParentColumn(DatabaseTableName table, string name) =>
        _columns.GetValueOrDefault(table)?.GetValueOrDefault(name)?.Description ?? new SeedColumn();

    private SeedUniqueConstraint CreateUniqueConstraint(DatabaseTableName table, DatabaseUniqueIndex index) =>
        new([.. index.ColumnNames.Select(name => _columns[table][name].Description)]) { CanRepeatNull = index.CanRepeatNull };
}
