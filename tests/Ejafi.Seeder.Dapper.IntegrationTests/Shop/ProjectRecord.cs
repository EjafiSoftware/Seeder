using System.ComponentModel.DataAnnotations.Schema;

namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

[Table("Project")]
internal sealed record ProjectRecord(int Id, int TenantId);
