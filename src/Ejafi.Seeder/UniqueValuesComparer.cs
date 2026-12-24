using System.Diagnostics.CodeAnalysis;

namespace Ejafi.Seeder;

internal sealed class UniqueValuesComparer : IEqualityComparer<object[]>
{
    public bool Equals(object[]? x, object[]? y) =>
        ReferenceEquals(x, y) || (x is not null && y is not null && x.AsSpan().SequenceEqual(y, ValueComparer.Instance));

    public int GetHashCode([DisallowNull] object[] obj)
    {
        var hash = new HashCode();
        foreach (var value in obj)
        {
            hash.Add(value, ValueComparer.Instance);
        }

        return hash.ToHashCode();
    }

    private sealed class ValueComparer : IEqualityComparer<object>
    {
        public static readonly ValueComparer Instance = new();

        public new bool Equals(object? x, object? y) =>
            x is string first && y is string second
                ? string.Equals(first, second, StringComparison.OrdinalIgnoreCase)
                : object.Equals(x, y);

        public int GetHashCode([DisallowNull] object obj) =>
            obj is string text ? text.GetHashCode(StringComparison.OrdinalIgnoreCase) : obj.GetHashCode();
    }
}
