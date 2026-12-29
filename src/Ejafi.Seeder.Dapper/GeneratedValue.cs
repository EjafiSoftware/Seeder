namespace Ejafi.Seeder.Dapper;

internal sealed class GeneratedValue(DapperRow row)
{
    public DapperRow Row { get; } = row;

    public bool IsAssigned { get; private set; }

    public object? Value { get; private set; }

    public void Assign(object? value)
    {
        Value = value;
        IsAssigned = true;
    }
}
