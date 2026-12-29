using System.Diagnostics.CodeAnalysis;

namespace Ejafi.Seeder;

internal sealed class ValueComparer : IEqualityComparer<object?>
{
    public static readonly ValueComparer Instance = new();

    public new bool Equals(object? x, object? y) =>
        x is string first && y is string second
            ? string.Equals(first, second, StringComparison.OrdinalIgnoreCase)
            : object.Equals(x, y);

    public int GetHashCode([DisallowNull] object obj) =>
        obj is string text ? text.GetHashCode(StringComparison.OrdinalIgnoreCase) : obj.GetHashCode();
}
