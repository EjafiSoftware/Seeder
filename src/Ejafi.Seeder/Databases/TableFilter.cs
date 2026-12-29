using System.Data.Common;

namespace Ejafi.Seeder.Databases;

internal sealed record TableFilter(IReadOnlyList<DatabaseTableName> Names)
{
    public string Format(string schemaColumn, string nameColumn) =>
        Names.Count == 0
            ? "1 = 0"
            : $"({string.Join(" OR ", Names.Select((_, index) => $"({schemaColumn} = @schema{index} AND {nameColumn} = @name{index})"))})";

    public void AddParameters(DbCommand command)
    {
        for (var i = 0; i < Names.Count; i++)
        {
            AddParameter(command, $"schema{i}", Names[i].Schema);
            AddParameter(command, $"name{i}", Names[i].Name);
        }
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
