# Seeder

Seeder fills a database with realistic, linked rows for tests and demos. [Lookalike](https://github.com/EjafiSoftware/Lookalike) generates the values, and Seeder handles row order, foreign keys, unique values, and column limits.

| Package | Purpose |
| --- | --- |
| `Ejafi.Seeder` | The core, which has no ORM dependency |
| `Ejafi.Seeder.EntityFramework` | Reads the schema from an Entity Framework Core model and saves through its `DbContext` |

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

## Setting up a few specific rows

Give each row its own recipe and a count of 1. `SeedAsync` returns the rows it added, with their saved keys and links.

```csharp
var jobs = new Fake<Job>();
var plan = new SeedPlan()
    .Add<Customer>(1)
    .Add(jobs.With(job => job.Status, JobStatus.Leased).With(job => job.LeaseExpiresAt, now.AddMinutes(-5)), 1)
    .Add(jobs.With(job => job.Status, JobStatus.Pending).With(job => job.LeaseExpiresAt, (DateTime?)null), 1);

var added = await plan.SeedAsync(context, new Fake(clock, seed: 42), cancellationToken);
var expiredJob = added.Find<Job>()[0];
```

Rows of the same type keep the plan's order, so the first job is the leased one.

## Limits

- Check constraints aren't read, so those columns need a recipe rule.
- Saved rows are checked for unique values only for types passed to `UseExisting`, which loads up to 1,000 rows.
- `WithType` in a recipe counts as setting every member of that type, so `WithType<int>` turns off linking for `int` foreign keys.
- Many-to-many relationships need a join class, and column limits inside owned types aren't applied.

## Adding an ORM

An ORM's package implements `ISeedStore` and `ISeedRow`, then adds a `SeedAsync` extension to `SeedPlan`. `Ejafi.Seeder.EntityFramework` is the example to follow.

## Working on Seeder

`dotnet test` runs the core's unit tests and the Entity Framework integration tests, which start PostgreSQL in Docker. To use a server you already run, set `SEEDER_POSTGRES` to its connection string. A failing test prints its seed, and setting `SEEDER_SEED` to that value replays it.

Pushing a version tag, such as `v0.1.0-beta.1`, publishes both packages to NuGet at that version. A stable version can't be packed until `Ejafi.Lookalike` has a stable release.
