using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests;

public abstract class ColumnTests(DatabaseServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_FitsValues_WhenColumnsHaveLimits()
    {
        var plan = new SeedPlan().Add<CustomerEntity>(20);

        var added = await SeedAsync(plan);

        var customers = added.Find<CustomerEntity>();
        customers.Max(customer => customer.Nickname?.Length).Should().BeInRange(1, 6);
        customers.Max(customer => customer.CreditLimit).Should().BeInRange(0.01m, 99.99m);
    }

    [Fact]
    public async Task SeedAsync_ReturnsGeneratedValues_WhenTableHasTrigger()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add(new Fake<OrderEntity>().With(order => order.PlacedAt, new DateTime(2019, 3, 1, 0, 0, 0, DateTimeKind.Utc)), 3);

        var added = await SeedAsync(plan);

        added.Find<OrderEntity>().Select(order => order.PlacedYear).Should().Equal(2019, 2019, 2019);
        var audited = await CountAsync("sales.OrderAudit");
        audited.Should().Be(3);
    }

    [Fact]
    public async Task SeedAsync_SavesEveryRow_WhenColumnsHaveManyTypes()
    {
        var plan = new SeedPlan()
            .Add<DocumentEntity>(5)
            .Add(new Fake<DocumentEntity>().With(document => document.Content, (byte[]?)null), 5);

        await SeedAsync(plan);

        var empty = await CountAsync("sales.Document WHERE Content IS NULL");
        empty.Should().Be(5);
    }

    [Fact]
    public async Task SeedAsync_FillsColumn_WhenColumnHasDefaultValue()
    {
        var plan = new SeedPlan().Add<CouponEntity>(10);

        await SeedAsync(plan);

        var used = await CountAsync("sales.Coupon WHERE UseCount > 0");
        used.Should().Be(10);
    }

    [Fact]
    public async Task SeedAsync_KeepsIdentity_WhenRecipeSetsIt()
    {
        var id = CreateFake().Random.Int(1000, 9999);
        var plan = new SeedPlan()
            .Add(new Fake<CustomerEntity>().With(customer => customer.Id, id), 1)
            .Add<OrderEntity>(1);

        await SeedAsync(plan);

        var orders = await CountAsync($"sales.Orders WHERE CustomerId = {id}");
        orders.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_LeavesPropertyEmpty_WhenTableHasNoColumnForIt()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add<OrderEntity>(1);

        var added = await SeedAsync(plan);

        added.Find<OrderEntity>()[0].Customer.Should().BeNull();
    }

    [Fact]
    public async Task SeedAsync_ReturnsDatabaseValue_WhenRecipeSetsComputedColumn()
    {
        var plan = new SeedPlan().Add(
            new Fake<ProductEntity>()
                .With(product => product.Name, "Kettle")
                .With(product => product.Label, "ignored"),
            2);

        var added = await SeedAsync(plan);

        added.Find<ProductEntity>().Select(product => product.Label).Should().Equal("#Kettle", "#Kettle");
    }

    [Fact]
    public async Task SeedAsync_LeavesOldColumnEmpty_WhenNamesDifferOnlyByUnderscore()
    {
        await Connection.ExecuteAsync("CREATE TABLE sales.Account (Account_Id int NULL, AccountId int NOT NULL PRIMARY KEY);");
        await SeedAsync(new SeedPlan().Add(CreateAccounts(1), 3));
        var plan = new SeedPlan()
            .UseExisting<AccountEntity>()
            .Add(CreateAccounts(4), 1);

        await SeedAsync(plan);

        var accounts = await CountAsync("sales.Account WHERE Account_Id IS NULL");
        accounts.Should().Be(4);
    }

    private static Fake<AccountEntity> CreateAccounts(int firstId) =>
        new Fake<AccountEntity>().With(account => account.AccountId, fake => firstId + fake.Index);
}
