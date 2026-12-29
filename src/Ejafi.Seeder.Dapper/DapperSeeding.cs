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

        /// <summary>Fills the SQL Server database inside <paramref name="transaction"/>, which the caller commits or rolls back, and returns the rows it added.</summary>
        /// <exception cref="ArgumentException">The transaction has already ended.</exception>
        /// <exception cref="SeedException">A row type doesn't match a table, or the database needs a row that the plan can't supply.</exception>
        public async Task<AddedRows> SeedAsync(DbTransaction transaction, Fake fake, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            var connection = transaction.Connection ?? throw new ArgumentException("The transaction has already ended.", nameof(transaction));
            var catalog = new SqlServerCatalog(connection, transaction);
            var tables = await DapperTables.ReadAsync(catalog, plan.RowTypes, cancellationToken);
            return await plan.SeedAsync(new DapperStore(connection, transaction, tables), fake, cancellationToken);
        }

        private async Task<AddedRows> SeedOpenAsync(DbConnection connection, Fake fake, CancellationToken cancellationToken)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            var added = await plan.SeedAsync(transaction, fake, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return added;
        }
    }
}
