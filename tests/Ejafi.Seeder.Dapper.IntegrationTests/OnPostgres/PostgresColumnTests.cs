using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnPostgres;

public sealed class PostgresColumnTests(PostgresServer server, ITestOutputHelper output) : ColumnTests(server, output)
{
    [Fact]
    public async Task SeedAsync_KeepsClockTime_WhenColumnHasNoTimeZone()
    {
        await Connection.ExecuteAsync("SET TIME ZONE 'America/New_York';");
        var placedAt = new DateTime(1600, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddTicks(1234560);
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add(new Fake<OrderEntity>().With(order => order.PlacedAt, placedAt), 1);

        await SeedAsync(plan);

        var saved = await Connection.ExecuteScalarAsync<DateTime>("SELECT PlacedAt FROM sales.Orders;");
        saved.Should().Be(placedAt);
    }

    [Fact]
    public async Task SeedAsync_KeepsInstant_WhenTimeHasOffset()
    {
        var sentAt = new DateTimeOffset(2024, 5, 1, 12, 0, 0, TimeSpan.FromHours(5));
        var plan = new SeedPlan().Add(new Fake<DocumentEntity>().With(document => document.SentAt, sentAt), 1);

        await SeedAsync(plan);

        var saved = await CountAsync("sales.Document WHERE SentAt = '2024-05-01 07:00:00+00'");
        saved.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_ReturnsSavedKeysAndLinks_WhenNamesUseUnderscores()
    {
        await Connection.ExecuteAsync("""
            CREATE TABLE sales.warehouse_bin (warehouse_bin_id serial PRIMARY KEY, shelf_label varchar(12) NOT NULL);
            CREATE TABLE sales.stock_item
            (
                stock_item_id serial PRIMARY KEY,
                warehouse_bin_id int NOT NULL REFERENCES sales.warehouse_bin
            );
            """);
        await SeedAsync(new SeedPlan().Add<WarehouseBin>(2));
        var plan = new SeedPlan()
            .UseExisting<WarehouseBin>()
            .Add<StockItem>(6);

        var added = await SeedAsync(plan);

        added.Find<StockItem>().Select(item => item.StockItemId).Should().Equal(1, 2, 3, 4, 5, 6);
        added.Find<StockItem>().Should().AllSatisfy(item => item.WarehouseBinId.Should().BeInRange(1, 2));
    }

    [Fact]
    public async Task SeedAsync_SavesJson_WhenColumnIsJsonb()
    {
        await Connection.ExecuteAsync("CREATE TABLE sales.Preference (Id serial PRIMARY KEY, Settings jsonb NOT NULL);");
        var plan = new SeedPlan().Add(new Fake<PreferenceEntity>().With(preference => preference.Settings, """{"theme":"dark"}"""), 1);

        await SeedAsync(plan);

        var dark = await CountAsync("sales.Preference WHERE Settings ->> 'theme' = 'dark'");
        dark.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_SavesRow_WhenColumnTypeIsDomain()
    {
        await Connection.ExecuteAsync("""
            CREATE DOMAIN sales.short_code AS varchar(4);
            CREATE TABLE sales.Label (Id serial PRIMARY KEY, Code sales.short_code NOT NULL);
            """);
        var plan = new SeedPlan().Add<LabelEntity>(3);

        await SeedAsync(plan);

        var labels = await CountAsync("sales.Label");
        labels.Should().Be(3);
    }

    [Fact]
    public async Task SeedAsync_KeepsInstant_WhenTimeIsNotUtc()
    {
        await Connection.ExecuteAsync("""
            SET TIME ZONE 'America/New_York';
            CREATE TABLE sales.Moment (Id serial PRIMARY KEY, At timestamptz NOT NULL);
            """);
        var instant = new DateTimeOffset(2024, 5, 1, 7, 0, 0, TimeSpan.Zero);
        var plan = new SeedPlan()
            .Add(new Fake<MomentEntity>().With(moment => moment.At, instant.LocalDateTime), 1)
            .Add(new Fake<MomentEntity>().With(moment => moment.At, instant.DateTime), 1);

        await SeedAsync(plan);

        var saved = await CountAsync("sales.Moment WHERE At = '2024-05-01 07:00:00+00'");
        saved.Should().Be(2);
    }

    [Fact]
    public async Task SeedAsync_KeepsInstant_WhenColumnTypeIsNestedDomain()
    {
        await Connection.ExecuteAsync("""
            SET TIME ZONE 'America/New_York';
            CREATE DOMAIN sales.instant AS timestamptz;
            CREATE DOMAIN sales.past_instant AS sales.instant;
            CREATE TABLE sales.Moment (Id serial PRIMARY KEY, At sales.past_instant NOT NULL);
            """);
        var at = new DateTime(2024, 5, 1, 7, 0, 0, DateTimeKind.Utc);

        await SeedAsync(new SeedPlan().Add(new Fake<MomentEntity>().With(moment => moment.At, at), 1));

        var saved = await CountAsync("sales.Moment WHERE At = '2024-05-01 07:00:00+00'");
        saved.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_SavesUtcClockTime_WhenOffsetColumnHasNoTimeZone()
    {
        await Connection.ExecuteAsync("""
            SET TIME ZONE 'America/New_York';
            CREATE TABLE sales.Visit (Id serial PRIMARY KEY, At timestamp NOT NULL);
            """);
        var at = new DateTimeOffset(2024, 5, 1, 12, 0, 0, TimeSpan.FromHours(5));

        await SeedAsync(new SeedPlan().Add(new Fake<VisitEntity>().With(visit => visit.At, at), 1));

        var saved = await CountAsync("sales.Visit WHERE At = '2024-05-01 07:00:00'");
        saved.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_ConvertsGeneratedValues_WhenPropertyTypesDifferFromColumns()
    {
        await Connection.ExecuteAsync("""
            CREATE TABLE sales.Reading
            (
                Id serial,
                TakenAt timestamptz DEFAULT '2024-05-01 07:00:00+00',
                TakenOn date GENERATED ALWAYS AS (DATE '2024-05-01') STORED,
                Words tsvector GENERATED ALWAYS AS ('kettle'::tsvector) STORED,
                PRIMARY KEY (Id, TakenAt)
            );
            """);

        var added = await SeedAsync(new SeedPlan().Add<ReadingEntity>(1));

        var reading = added.Find<ReadingEntity>()[0];
        reading.TakenAt.Should().Be(new DateTimeOffset(2024, 5, 1, 7, 0, 0, TimeSpan.Zero));
        reading.TakenOn.Should().Be(new DateTime(2024, 5, 1, 0, 0, 0, DateTimeKind.Unspecified));
        reading.Words.Should().Be("'kettle'");
    }

    [Fact]
    public async Task SeedAsync_RoundsToHundreds_WhenScaleIsNegative()
    {
        await Connection.ExecuteAsync("CREATE TABLE sales.Parcel (Id serial PRIMARY KEY, Weight numeric(5, -2) NOT NULL);");

        var added = await SeedAsync(new SeedPlan().Add<ParcelEntity>(5));

        added.Find<ParcelEntity>().Should().HaveCount(5).And.AllSatisfy(parcel => (parcel.Weight % 100).Should().Be(0));
    }
}
