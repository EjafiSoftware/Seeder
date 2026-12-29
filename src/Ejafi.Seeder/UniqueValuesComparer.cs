using System.Diagnostics.CodeAnalysis;

namespace Ejafi.Seeder;

internal sealed class UniqueValuesComparer : IEqualityComparer<object?[]>
{
    public bool Equals(object?[]? x, object?[]? y) =>
        ReferenceEquals(x, y) || (x is not null && y is not null && x.SequenceEqual(y, ValueComparer.Instance));

    public int GetHashCode([DisallowNull] object?[] obj)
    {
        var hash = new HashCode();
        foreach (var value in obj)
        {
            hash.Add(value, ValueComparer.Instance);
        }

        return hash.ToHashCode();
    }
}
