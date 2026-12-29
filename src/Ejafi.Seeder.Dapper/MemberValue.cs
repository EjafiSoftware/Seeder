using System.Globalization;

namespace Ejafi.Seeder.Dapper;

internal static class MemberValue
{
    public static object? Convert(object? value, Type memberType)
    {
        var type = Nullable.GetUnderlyingType(memberType) ?? memberType;
        if (value is null || type.IsInstanceOfType(value))
        {
            return value;
        }

        return type.IsEnum ? Enum.ToObject(type, value) : ConvertAcrossTypes(value, type);
    }

    private static object ConvertAcrossTypes(object value, Type type) => value switch
    {
        DateTime time when type == typeof(DateTimeOffset) => new DateTimeOffset(ReadAsUtc(time)),
        DateTime time when type == typeof(DateOnly) => DateOnly.FromDateTime(time),
        DateTimeOffset time when type == typeof(DateTime) => time.UtcDateTime,
        DateOnly date when type == typeof(DateTime) => date.ToDateTime(TimeOnly.MinValue),
        TimeSpan time when type == typeof(TimeOnly) => TimeOnly.FromTimeSpan(time),
        TimeOnly time when type == typeof(TimeSpan) => time.ToTimeSpan(),
        string text when type == typeof(Guid) => Guid.Parse(text, CultureInfo.InvariantCulture),
        _ when type == typeof(string) => System.Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
        _ => System.Convert.ChangeType(value, type, CultureInfo.InvariantCulture),
    };

    private static DateTime ReadAsUtc(DateTime time) =>
        time.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : time;
}
