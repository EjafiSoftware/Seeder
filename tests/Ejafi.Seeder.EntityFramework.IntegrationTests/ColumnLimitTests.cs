using Ejafi.Lookalike;
using Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

public sealed class ColumnLimitTests(PostgresServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_ShortensText_WhenColumnHasMaxLength()
    {
        var plan = new SeedPlan().Add(
            new Fake<ContactEntity>()
                .With(contact => contact.CreditLimit, 1)
                .With(contact => contact.Address, new AddressValue("Main", "123")),
            20);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var longest = await context.Contacts.MaxAsync(contact => contact.Name.Length, CancellationToken);
        longest.Should().Be(6);
    }

    [Fact]
    public async Task SeedAsync_ScalesNumbersDown_WhenColumnHasPrecision()
    {
        var plan = new SeedPlan().Add(
            new Fake<ContactEntity>().With(contact => contact.Address, new AddressValue("Main", "123")),
            20);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var contacts = await context.Contacts.CountAsync(contact => contact.CreditLimit > 0, CancellationToken);
        contacts.Should().Be(20);
    }

    [Fact]
    public async Task SeedAsync_ShortensText_WhenComplexTypeColumnHasLength()
    {
        var plan = new SeedPlan().Add<ContactEntity>(20);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var longest = await context.Contacts.MaxAsync(contact => contact.Address.PostalCode.Length, CancellationToken);
        longest.Should().Be(3);
    }

    [Fact]
    public async Task SeedAsync_FillsColumn_WhenColumnHasDefaultValue()
    {
        var plan = new SeedPlan().Add<CouponEntity>(10);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var used = await context.Coupons.CountAsync(coupon => coupon.UseCount > 0, CancellationToken);
        used.Should().Be(10);
    }
}
