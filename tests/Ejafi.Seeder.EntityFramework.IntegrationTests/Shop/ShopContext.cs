namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();

    public DbSet<ContactEntity> Contacts => Set<ContactEntity>();

    public DbSet<CouponEntity> Coupons => Set<CouponEntity>();

    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    public DbSet<ProfileEntity> Profiles => Set<ProfileEntity>();

    public DbSet<CouponGrantEntity> CouponGrants => Set<CouponGrantEntity>();

    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();

    public DbSet<TicketEntity> Tickets => Set<TicketEntity>();

    public DbSet<EmployeeEntity> Employees => Set<EmployeeEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<CustomerEntity>()
            .HasIndex(entity => entity.Email)
            .IsUnique();
        modelBuilder.Entity<ContactEntity>(contact =>
        {
            contact
                .Property(entity => entity.Name)
                .HasMaxLength(6);
            contact
                .Property(entity => entity.CreditLimit)
                .HasPrecision(4, 2);
            contact.ComplexProperty(
                entity => entity.Address,
                address => address.Property(value => value.PostalCode).HasColumnType("varchar(3)"));
        });
        modelBuilder
            .Entity<CouponEntity>()
            .Property(entity => entity.UseCount)
            .HasDefaultValue(0);
        modelBuilder
            .Entity<ProfileEntity>()
            .HasOne(entity => entity.Customer)
            .WithOne()
            .HasForeignKey<ProfileEntity>(entity => entity.CustomerId);
        modelBuilder.Entity<CouponGrantEntity>(grant =>
        {
            grant.HasKey(entity => new { entity.CustomerId, entity.CouponId });
            grant
                .HasOne<CustomerEntity>()
                .WithMany()
                .HasForeignKey(entity => entity.CustomerId);
            grant
                .HasOne<CouponEntity>()
                .WithMany()
                .HasForeignKey(entity => entity.CouponId);
        });
        modelBuilder
            .Entity<ProjectEntity>()
            .HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId);
        modelBuilder
            .Entity<MemberEntity>()
            .HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId);
        modelBuilder.Entity<TicketEntity>(ticket =>
        {
            ticket
                .HasOne<TenantEntity>()
                .WithMany()
                .HasForeignKey(entity => entity.TenantId);
            ticket
                .HasOne<ProjectEntity>()
                .WithMany()
                .HasForeignKey(entity => new { entity.TenantId, entity.ProjectId })
                .HasPrincipalKey(project => new { project.TenantId, project.Id });
            ticket
                .HasOne<MemberEntity>()
                .WithMany()
                .HasForeignKey(entity => new { entity.TenantId, entity.MemberId })
                .HasPrincipalKey(member => new { member.TenantId, member.Id });
        });
        modelBuilder
            .Entity<DepartmentEntity>()
            .HasOne<EmployeeEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.ManagerId);
        modelBuilder
            .Entity<EmployeeEntity>()
            .HasOne<DepartmentEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.DepartmentId);
        modelBuilder
            .Entity<ChickenEntity>()
            .HasOne<EggEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.EggId);
        modelBuilder
            .Entity<EggEntity>()
            .HasOne<ChickenEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.ChickenId);
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
        }
    }
}
