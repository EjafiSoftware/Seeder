using System.Data;

namespace Ejafi.Seeder.Databases;

/// <summary>A value to send to the database, and the type to send it as, or null to let the driver choose.</summary>
public sealed record DatabaseParameter(object Value, DbType? Type = null);
