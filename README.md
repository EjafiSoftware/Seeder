# Seeder

Seeder fills a database with realistic, linked rows for tests and demos. [Lookalike](https://github.com/EjafiSoftware/Lookalike) generates the values, and Seeder handles row order, foreign keys, unique values, and column limits.

| Package | Purpose |
| --- | --- |
| `Ejafi.Seeder` | The core, which has no ORM dependency and includes the SQL Server and PostgreSQL backends |
| `Ejafi.Seeder.EntityFramework` | Reads the schema from an Entity Framework Core model and saves through its `DbContext`, on any relational provider |
| `Ejafi.Seeder.Dapper` | Reads the schema from the database and saves through Dapper, on any database with a backend |

```csharp
using Ejafi.Lookalike;
using Ejafi.Seeder;
using Ejafi.Seeder.EntityFramework;

private static readonly SeedPlan _shop = new SeedPlan()
    .Add<Customer>(50)
    .Add(new Fake<Order>().With(order => order.Status, Status.Shipped), 200)
    .UseExisting<Country>();

await _shop.SeedAsync(context, new Fake(clock, seed: 42), cancellationToken);
```

The order of the lines doesn't matter. A recipe takes precedence wherever it sets a value, including a foreign key or a navigation. `UseExisting` links new rows to rows that are already saved.

## Using Dapper

Pass a connection instead of a `DbContext`:

```csharp
using Ejafi.Seeder.Dapper;

await _shop.SeedAsync(connection, new Fake(clock, seed: 42), cancellationToken);
```

Seeder reads keys, unique indexes, and column limits from the database, so you don't describe your tables. It recognizes SQL Server 2016 or later and PostgreSQL 13 or later by itself, and the same plan runs on both. For another database, see [Adding a database](#adding-a-database).

- **Tables:** `OrderEntity` and `Order` both match a table called `Order`, `Orders`, or `order`, in any schema. For any other name, or when two schemas have the table, put `[Table("PurchaseOrder", Schema = "sales")]` on the type.
- **Columns:** Each column fills the property that Dapper maps it to, including through your own type maps. A `customer_id` column also fills `CustomerId`, whether or not `MatchNamesWithUnderscores` is on. The property needs a setter, which can be `init`. A property without a column stays empty unless a recipe sets it.
- **Transactions:** Seeder saves everything in one transaction. If you've already started one, pass it instead of the connection, and you decide whether to commit it. An open `TransactionScope` works too, when the database's driver supports one.
- **Missing parents:** When the plan leaves out a parent table, an optional link stays null and a required one needs a recipe rule.

## Setting up a few specific rows

Give each row its own recipe and a count of 1. `SeedAsync` returns the rows it added, with their saved keys and links.

```csharp
var orders = new Fake<Order>();
var plan = new SeedPlan()
    .Add<Customer>(1)
    .Add(orders.With(order => order.Status, Status.Shipped).With(order => order.ShippedAt, now.AddDays(-1)), 1)
    .Add(orders.With(order => order.Status, Status.Pending).With(order => order.ShippedAt, (DateTime?)null), 1);

var added = await plan.SeedAsync(context, new Fake(clock, seed: 42), cancellationToken);
var shippedOrder = added.Find<Order>()[0];
```

Rows of the same type keep the plan's order, so the first order is the shipped one.

## Limits

- Check constraints aren't read, so those columns need a recipe rule.
- Saved rows are checked for unique values only for types passed to `UseExisting`, which loads up to 1,000 rows.
- `WithType` in a recipe counts as setting every member of that type, so `WithType<int>` turns off linking for `int` foreign keys.
- Many-to-many relationships need a join class, and column limits inside owned types aren't applied.
- With Dapper, each type fills one table, and a plan can use one type for each table.
- With Dapper, a filtered unique index counts as if it covered every row, except that nulls it filters out can repeat.
- With Dapper, an enum saves as its number, so a text column for one needs a property of type `string`.
- With Dapper, a computed column that calls a function which reads data isn't returned, so its property stays at its default.
- With Dapper, a unique index over an expression isn't read, such as one on `lower(email)`.
- With Dapper on PostgreSQL, a recipe that sets an identity or serial key doesn't move the sequence forward, so a later insert can collide with it.
- With Dapper on PostgreSQL, a time without a time zone counts as UTC when its column has one, and a time with an offset saves as its UTC clock time when its column doesn't.
- With Dapper, a key that the database generates needs a property of a built-in type, because Dapper doesn't let Seeder use your type handler to read it.
- With Dapper, a recipe links a row to a chosen parent by setting the foreign key, not a navigation property.

## Adding a database

A backend teaches Seeder one kind of database, and every ORM package that reads the schema from the database can use it. Implement `IDatabaseBackend` from `Ejafi.Seeder.Databases`, then add it to the plan:

```csharp
var plan = new SeedPlan()
    .UseBackend(new OracleBackend())
    .Add<Customer>(50);
```

The backend lists the tables, describes their columns, keys, and foreign keys, and writes the SQL that selects and inserts rows. An added backend is tried before the included ones, so it can also replace one of them. `SqliteBackend` in the Dapper integration tests is a small example.

Entity Framework doesn't use backends, because its own provider already does this work.

## Adding an ORM

An ORM's package implements `ISeedStore` and `ISeedRow`, then adds a `SeedAsync` extension to `SeedPlan`.

- When the ORM has its own model of the database, read the schema from that. `Ejafi.Seeder.EntityFramework` is the example to follow.
- Otherwise, call `SeedPlan.FindBackendAsync` and use the backend it returns, so the package works with every database that has one. `Ejafi.Seeder.Dapper` is the example to follow.

## Working on Seeder

`dotnet test` runs the core's unit tests and the integration tests, which start PostgreSQL and SQL Server in Docker. To use a server you already run, set `SEEDER_POSTGRES` or `SEEDER_SQLSERVER` to its connection string. A failing test prints its seed, and setting `SEEDER_SEED` to that value replays it.

Pushing a version tag, such as `v0.1.0-beta.1`, publishes every package to NuGet at that version. A stable version can't be packed until `Ejafi.Lookalike` has a stable release.
