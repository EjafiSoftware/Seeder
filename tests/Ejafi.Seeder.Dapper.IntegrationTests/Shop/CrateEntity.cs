using System.ComponentModel.DataAnnotations.Schema;

namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

[Table("Crate")]
internal sealed class CrateEntity
{
    public int Id { get; set; }
}
