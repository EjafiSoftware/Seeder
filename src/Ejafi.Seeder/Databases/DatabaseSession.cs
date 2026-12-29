using System.Data.Common;

namespace Ejafi.Seeder.Databases;

/// <summary>The open connection a plan runs on, and the transaction its commands belong to, or null inside a <c>TransactionScope</c>.</summary>
public sealed record DatabaseSession(DbConnection Connection, DbTransaction? Transaction);
