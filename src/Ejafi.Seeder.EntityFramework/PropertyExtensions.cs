using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ejafi.Seeder.EntityFramework;

internal static class PropertyExtensions
{
    extension(IProperty property)
    {
        public bool IsFilledByDatabase =>
            property.ValueGenerated != ValueGenerated.Never && !property.IsClientGeneratedGuid && !property.HasOrdinaryDefault;

        private bool HasOrdinaryDefault =>
            property.ValueGenerated == ValueGenerated.OnAdd &&
            !property.IsKey() &&
            (property.TryGetDefaultValue(out _) || property.GetDefaultValueSql() is not null);

        private bool IsClientGeneratedGuid =>
            property.ClrType == typeof(Guid) && property.ValueGenerated == ValueGenerated.OnAdd && property.GetDefaultValueSql() is null;
    }
}
