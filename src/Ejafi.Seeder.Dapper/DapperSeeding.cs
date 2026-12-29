using System.Data;
using System.Data.Common;
using Ejafi.Lookalike;

namespace Ejafi.Seeder.Dapper;

/// <summary>Runs a <see cref="SeedPlan"/> against a SQL Server database that a project reads through Dapper.</summary>
public static class DapperSeeding
{
    extension(SeedPlan plan)
    {
        /// <summary>Fills the SQL Server database that <paramref name="connection"/> connects to in one transaction, parents first, in whatever order the plan lists them, and returns the rows it added. A closed connection is opened and closed again.</summary>
        /// <exception cref="SeedException">A row type doesn't match a table, or the database needs a row that the plan can't supply.</exception>
        public async Task<AddedRows> SeedAsync(DbConnection connection, Fake fake, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            if (connection.State != ConnectionState.Closed)
            {
                return await plan.SeedOpenAsync(connection, fake, cancellationToken);
            }

            await connection.OpenAsync(cancellationToken);
            try
            {
                return await plan.SeedOpenAsync(connection, fake, cancellationToken);
            }
            finally
            {
                await connection.CloseAsync();
            }
        }

        private async Task<AddedRows> SeedOpenAsync(DbConnection connection, Fake fake, CancellationToken cancellationToken)
        {
            var tables = await DapperTables.ReadAsync(new SqlServerCatalog(connection), plan.RowTypes, cancellationToken);
            return await plan.SeedAsync(new DapperStore(connection, tables), fake, cancellationToken);
        }
    }
}
