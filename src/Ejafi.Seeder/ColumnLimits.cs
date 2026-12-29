namespace Ejafi.Seeder;

internal static class ColumnLimits
{
    private const int NumberBase = 10;

    public static object? Fit(object? value, SeedColumn column) => value switch
    {
        string text when text.Length > column.MaxLength => text[..column.MaxLength.Value].TrimEnd(),
        byte[] bytes when bytes.Length > column.MaxLength => bytes[..column.MaxLength.Value],
        decimal number when column.Precision is { } precision => FitNumber(number, precision, column.Scale),
        _ => value,
    };

    private static decimal FitNumber(decimal number, int precision, int scale)
    {
        var limit = (decimal)Math.Pow(NumberBase, precision - scale);
        while (Math.Abs(number) >= limit)
        {
            number /= NumberBase;
        }

        return Math.Round(number, scale, MidpointRounding.ToZero);
    }
}
