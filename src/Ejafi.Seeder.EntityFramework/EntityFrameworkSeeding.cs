using Ejafi.Lookalike;
using Microsoft.EntityFrameworkCore;

namespace Ejafi.Seeder.EntityFramework;

/// <summary>Runs a <see cref="SeedPlan"/> against an Entity Framework Core database.</summary>
public static class EntityFrameworkSeeding
{
    extension(SeedPlan plan)
    {
        /// <summary>Fills the database that <paramref name="context"/> connects to with one <c>SaveChangesAsync</c>, parents first, in whatever order the plan lists them, and returns the rows it added.</summary>
        /// <exception cref="SeedException">The model needs a row that the plan can't supply.</exception>
        public Task<AddedRows> SeedAsync(DbContext context, Fake fake, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            return plan.SeedAsync(new EntityStore(context), fake, cancellationToken);
        }
    }
}
