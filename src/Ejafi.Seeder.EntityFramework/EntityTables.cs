using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ejafi.Seeder.EntityFramework;

internal sealed class EntityTables(IModel model)
{
    private readonly Dictionary<Type, SeedTable> _tables = [];
    private readonly Dictionary<IProperty, SeedColumn> _columns = [];
    private readonly Dictionary<SeedColumn, IProperty> _properties = [];
    private readonly Dictionary<IReadOnlyAnnotatable, SeedUniqueConstraint> _uniqueConstraints = [];

    public IEntityType GetEntityType(Type rowType) =>
        model.FindEntityType(rowType)
        ?? throw new SeedException(rowType, $"{rowType.Name} isn't an entity in this context's model.");

    public IProperty GetProperty(SeedColumn column) => _properties[column];

    public SeedTable GetTable(Type rowType)
    {
        if (!_tables.TryGetValue(rowType, out var table))
        {
            table = CreateTable(GetEntityType(rowType));
            _tables.Add(rowType, table);
        }

        return table;
    }

    private static IEnumerable<IProperty> FindProperties(ITypeBase type) =>
        [
            .. type.GetProperties(),
            .. type
                .GetComplexProperties()
                .Where(complex => !complex.IsCollection)
                .SelectMany(complex => FindProperties(complex.ComplexType)),
        ];

    private static PropertyInfo? FindMember(IProperty property)
    {
        IPropertyBase member = property;
        while (member.DeclaringType is IComplexType complexType)
        {
            member = complexType.ComplexProperty;
        }

        return property.IsShadowProperty() ? null : member.PropertyInfo;
    }

    private SeedTable CreateTable(IEntityType entityType) => new()
    {
        RowType = entityType.ClrType,
        Columns = GetColumns(FindProperties(entityType)),
        ForeignKeys =
        [
            .. entityType
                .GetForeignKeys()
                .Where(foreignKey => !foreignKey.IsOwnership)
                .Select(CreateForeignKey),
        ],
        UniqueConstraints =
        [
            .. entityType
                .GetKeys()
                .Select(key => GetUniqueConstraint(key, key.Properties)),
            .. entityType
                .GetIndexes()
                .Where(index => index.IsUnique)
                .Select(index => GetUniqueConstraint(index, index.Properties)),
        ],
        Navigations =
        [
            .. entityType
                .GetNavigations()
                .Where(navigation => !navigation.ForeignKey.IsOwnership)
                .Concat<INavigationBase>(entityType.GetSkipNavigations())
                .Select(navigation => navigation.PropertyInfo)
                .OfType<PropertyInfo>(),
        ],
    };

    private SeedForeignKey CreateForeignKey(IForeignKey foreignKey) => new()
    {
        ParentType = foreignKey.PrincipalEntityType.ClrType,
        ParentName = foreignKey.PrincipalEntityType.ClrType.Name,
        Columns = GetColumns(foreignKey.Properties),
        ParentColumns = GetColumns(foreignKey.PrincipalKey.Properties),
        IsRequired = foreignKey.IsRequired,
        Navigation = foreignKey.DependentToPrincipal?.PropertyInfo,
    };

    private SeedUniqueConstraint GetUniqueConstraint(IReadOnlyAnnotatable keyOrIndex, IReadOnlyList<IProperty> properties)
    {
        if (!_uniqueConstraints.TryGetValue(keyOrIndex, out var constraint))
        {
            constraint = new SeedUniqueConstraint(GetColumns(properties));
            _uniqueConstraints.Add(keyOrIndex, constraint);
        }

        return constraint;
    }

    private SeedColumn[] GetColumns(IEnumerable<IProperty> properties) => [.. properties.Select(GetColumn)];

    private SeedColumn GetColumn(IProperty property)
    {
        if (!_columns.TryGetValue(property, out var column))
        {
            column = CreateColumn(property);
            _columns.Add(property, column);
            _properties.Add(column, property);
        }

        return column;
    }

    private static SeedColumn CreateColumn(IProperty property)
    {
        var mapping = property.GetRelationalTypeMapping();
        return new SeedColumn
        {
            Member = FindMember(property),
            IsNullable = property.IsNullable,
            IsFilledByDatabase = property.IsFilledByDatabase,
            MaxLength = mapping.Converter is null ? mapping.Size : null,
            Precision = property.GetPrecision() ?? mapping.Precision,
            Scale = property.GetScale() ?? mapping.Scale ?? 0,
        };
    }
}
