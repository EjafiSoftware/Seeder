using System.ComponentModel.DataAnnotations.Schema;

namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

[Table("Customer")]
internal sealed class CustomerWithoutKey
{
    public required string Email { get; set; }

    public decimal CreditLimit { get; set; }
}
