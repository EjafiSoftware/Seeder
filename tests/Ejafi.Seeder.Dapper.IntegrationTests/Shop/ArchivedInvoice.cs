using System.ComponentModel.DataAnnotations.Schema;

namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

[Table("Invoice", Schema = "archive")]
internal sealed class ArchivedInvoice
{
    public int Id { get; set; }
}
