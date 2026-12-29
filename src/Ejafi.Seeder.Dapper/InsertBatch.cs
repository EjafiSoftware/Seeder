using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text;
using Dapper;

namespace Ejafi.Seeder.Dapper;

internal sealed class InsertBatch(DapperTable table)
{
    private const int MaxParameters = 2000;
    private const string PositionName = "Position";

    private readonly DapperColumn[] _generatedColumns = [.. table.Columns.Where(column => column.IsReadBack)];
    private readonly List<DapperRow> _rows = [];
    private readonly DynamicParameters _parameters = new();
    private readonly StringBuilder _sql = new();
    private int _parameterCount;

    public bool CanAdd(DapperRow row) =>
        row.Table == table && !row.IsWaitingForParent && (_rows.Count + 1) * table.Columns.Count <= MaxParameters;

    public void Add(DapperRow row)
    {
        row.CopyParentKeys();
        DapperColumn[] columns = [.. row.SuppliedColumns];
        var hasIdentity = Array.Exists(columns, column => column.Definition.IsIdentity);
        if (hasIdentity)
        {
            _sql.AppendLine(CultureInfo.InvariantCulture, $"SET IDENTITY_INSERT {table.QuotedName} ON;");
        }

        _sql.AppendLine(CultureInfo.InvariantCulture, $"INSERT INTO {table.QuotedName} {FormatNames(columns)} {FormatOutput()} {FormatValues(row, columns)};");
        if (hasIdentity)
        {
            _sql.AppendLine(CultureInfo.InvariantCulture, $"SET IDENTITY_INSERT {table.QuotedName} OFF;");
        }

        _rows.Add(row);
    }

    public async Task ExecuteAsync(DbConnection connection, DbTransaction transaction, CancellationToken cancellationToken)
    {
        var results = await connection.QueryAsync(new CommandDefinition(
            FormatCommand(),
            _parameters,
            transaction,
            flags: CommandFlags.Buffered | CommandFlags.NoCache,
            cancellationToken: cancellationToken));
        foreach (var result in results.Cast<IDictionary<string, object?>>())
        {
            var row = _rows[Convert.ToInt32(result[PositionName], CultureInfo.InvariantCulture)];
            for (var i = 0; i < _generatedColumns.Length; i++)
            {
                row.AcceptGeneratedValue(_generatedColumns[i].Description, result[FormatGeneratedName(i)]);
            }
        }
    }

    private static string FormatNames(DapperColumn[] columns) =>
        columns.Length == 0 ? string.Empty : $"({string.Join(", ", columns.Select(column => column.Definition.QuotedName))})";

    private static string FormatGeneratedName(int index) => string.Create(CultureInfo.InvariantCulture, $"Generated{index}");

    private static DbType? FindParameterType(object value) =>
        value is DateTime && !SqlMapper.HasTypeHandler(typeof(DateTime)) ? DbType.DateTime2 : null;

    private string FormatOutput() =>
        _generatedColumns.Length == 0
            ? string.Empty
            : string.Create(
                CultureInfo.InvariantCulture,
                $"OUTPUT {_rows.Count}, {string.Join(", ", _generatedColumns.Select(column => $"inserted.{column.Definition.QuotedName}"))} INTO @generated");

    private string FormatValues(DapperRow row, DapperColumn[] columns) =>
        columns.Length == 0
            ? "DEFAULT VALUES"
            : $"VALUES ({string.Join(", ", columns.Select(column => FormatValue(row.GetValue(column.Description))))})";

    private string FormatValue(object? value)
    {
        if (value is null)
        {
            return "NULL";
        }

        var name = string.Create(CultureInfo.InvariantCulture, $"@p{_parameterCount}");
        _parameterCount++;
        _parameters.Add(name, value, FindParameterType(value));
        return name;
    }

    private string FormatCommand()
    {
        if (_generatedColumns.Length == 0)
        {
            return _sql.ToString();
        }

        var columns = _generatedColumns.Select((column, index) => $"{FormatGeneratedName(index)} {column.Definition.SqlType} NULL");
        return $"""
            DECLARE @generated TABLE ({PositionName} int NOT NULL, {string.Join(", ", columns)});
            {_sql}
            SELECT * FROM @generated;
            """;
    }
}
