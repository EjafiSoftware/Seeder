using System.ComponentModel.DataAnnotations.Schema;

namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

[Table("Country")]
internal sealed record CountryRecord(int Id, string Name);
