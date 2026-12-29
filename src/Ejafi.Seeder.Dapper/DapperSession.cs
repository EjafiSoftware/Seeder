using Dapper;
using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal sealed record DapperSession(DatabaseSession Database, IDatabaseBackend Backend)
{
    public CommandDefinition CreateCommand(string sql, object parameters, CancellationToken cancellationToken) =>
        new(sql, parameters, Database.Transaction, flags: CommandFlags.Buffered | CommandFlags.NoCache, cancellationToken: cancellationToken);
}
