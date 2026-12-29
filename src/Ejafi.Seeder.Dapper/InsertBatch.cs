using System.Data.Common;
using System.Globalization;
using Dapper;
using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal sealed class InsertBatch(DapperTable table, IDatabaseBackend backend)
{
    private readonly DapperColumn[] _returnedColumns = [.. table.Columns.Where(column => column.IsReturned)];
    private readonly List<DapperRow> _rows = [];
    private readonly List<InsertRow> _insertRows = [];
    private readonly DynamicParameters _parameters = new();
    private int _parameterCount;

    public bool CanAdd(DapperRow row) =>
        _rows.Count == 0 || (row.Table == table && !row.IsWaitingForParent && (_rows.Count + 1) * table.Columns.Count <= backend.MaxParameters);

    public void Add(DapperRow row)
    {
        row.CopyParentKeys();
        _rows.Add(row);
        _insertRows.Add(new InsertRow([.. row.SuppliedColumns.Select(column => CreateValue(column, row))]));
    }

    public async Task ExecuteAsync(DapperSession session, CancellationToken cancellationToken)
    {
        var sql = backend.FormatInsert(new InsertCommand(table.Definition, _insertRows, [.. _returnedColumns.Select(column => column.Definition)]));
        await using var reader = await session.Database.Connection.ExecuteReaderAsync(session.CreateCommand(sql, _parameters, cancellationToken));
        var returnedRows = 0;
        do
        {
            returnedRows += await AcceptResultAsync(reader, cancellationToken);
        }
        while (await reader.NextResultAsync(cancellationToken));

        if (_returnedColumns.Length > 0 && returnedRows != _rows.Count)
        {
            var rowType = table.Description.RowType;
            throw new SeedException(rowType, $"The database returned {returnedRows} of {_rows.Count} new {rowType.Name} rows. A trigger may have discarded the others.");
        }
    }

    private static bool HasPositions(DbDataReader reader) =>
        reader.FieldCount > 0 && string.Equals(reader.GetName(0), InsertCommand.PositionColumn, StringComparison.OrdinalIgnoreCase);

    private async Task<int> AcceptResultAsync(DbDataReader reader, CancellationToken cancellationToken)
    {
        if (!HasPositions(reader))
        {
            return 0;
        }

        var count = 0;
        while (await reader.ReadAsync(cancellationToken))
        {
            AcceptRow(reader);
            count++;
        }

        return count;
    }

    private void AcceptRow(DbDataReader reader)
    {
        var row = _rows[Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture)];
        for (var i = 0; i < _returnedColumns.Length; i++)
        {
            var value = reader.GetValue(i + 1);
            row.AcceptGeneratedValue(_returnedColumns[i].Description, value is DBNull ? null : value);
        }
    }

    private InsertValue CreateValue(DapperColumn column, DapperRow row)
    {
        var value = row.GetValue(column.Description);
        if (value is null)
        {
            return new InsertValue(column.Definition, null);
        }

        var name = string.Create(CultureInfo.InvariantCulture, $"p{_parameterCount}");
        _parameterCount++;
        var parameter = SqlMapper.HasTypeHandler(value.GetType()) ? new DatabaseParameter(value) : backend.CreateParameter(column.Definition, value);
        _parameters.Add(name, parameter.Value, parameter.Type);
        return new InsertValue(column.Definition, name);
    }
}
