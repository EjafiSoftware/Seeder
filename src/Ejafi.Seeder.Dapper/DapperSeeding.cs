using System.Data;
using System.Data.Common;
using System.Transactions;
using Ejafi.Lookalike;
using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

/// <summary>Runs a <see cref="SeedPlan"/> against a database that a project reads through Dapper.</summary>
public static class DapperSeeding
{
    extension(SeedPlan plan)
    {
        /// <summary>Fills the database that <paramref name="connection"/> connects to in one transaction, parents first, in whatever order the plan lists them, and returns the rows it added. A closed connection is opened and closed again.</summary>
        /// <exception cref="SeedException">A row type doesn't match a table, or the database needs a row that the plan can't supply.</exception>
        /// <exception cref="NotSupportedException">The plan doesn't have a backend for this kind of database.</exception>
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

        /// <summary>Fills the database inside <paramref name="transaction"/>, which the caller commits or rolls back, and returns the rows it added.</summary>
        /// <exception cref="ArgumentException">The transaction has already ended.</exception>
        /// <exception cref="SeedException">A row type doesn't match a table, or the database needs a row that the plan can't supply.</exception>
        /// <exception cref="NotSupportedException">The plan doesn't have a backend for this kind of database.</exception>
        public async Task<AddedRows> SeedAsync(DbTransaction transaction, Fake fake, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            return await plan.SeedSessionAsync(CreateSession(transaction), fake, cancellationToken);
        }

        private async Task<AddedRows> SeedOpenAsync(DbConnection connection, Fake fake, CancellationToken cancellationToken)
        {
            if (Transaction.Current is { } ambient)
            {
                connection.EnlistTransaction(ambient);
                return await plan.SeedSessionAsync(new DatabaseSession(connection, null), fake, cancellationToken);
            }

            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            var added = await plan.SeedAsync(transaction, fake, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return added;
        }

        private async Task<AddedRows> SeedSessionAsync(DatabaseSession database, Fake fake, CancellationToken cancellationToken)
        {
            var backend = await plan.FindBackendAsync(database, cancellationToken);
            var session = new DapperSession(database, backend);
            var tables = await DapperTables.ReadAsync(session, plan.RowTypes, cancellationToken);
            return await plan.SeedAsync(new DapperStore(session, tables), fake, cancellationToken);
        }
    }

    private static DatabaseSession CreateSession(DbTransaction transaction)
    {
        const string Message = "The transaction has already ended.";
        var connection = transaction.Connection ?? throw new ArgumentException(Message, nameof(transaction));
        try
        {
            _ = transaction.IsolationLevel;
        }
        catch (InvalidOperationException exception)
        {
            throw new ArgumentException(Message, nameof(transaction), exception);
        }

        return new DatabaseSession(connection, transaction);
    }
}
