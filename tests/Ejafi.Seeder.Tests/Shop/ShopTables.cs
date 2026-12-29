namespace Ejafi.Seeder.Tests.Shop;

internal static class ShopTables
{
    private static readonly SeedColumn _customerId = CreateColumn<Customer>(nameof(Customer.Id));
    private static readonly SeedColumn _couponId = CreateColumn<Coupon>(nameof(Coupon.Id));
    private static readonly SeedColumn _chickenId = CreateColumn<Chicken>(nameof(Chicken.Id));
    private static readonly SeedColumn _chickenEggId = CreateColumn<Chicken>(nameof(Chicken.EggId));
    private static readonly SeedColumn _eggId = CreateColumn<Egg>(nameof(Egg.Id));
    private static readonly SeedColumn _eggChickenId = CreateColumn<Egg>(nameof(Egg.ChickenId));
    private static readonly SeedColumn _projectId = CreateColumn<Project>(nameof(Project.Id));
    private static readonly SeedColumn _projectTenantId = CreateColumn<Project>(nameof(Project.TenantId));
    private static readonly SeedColumn _memberId = CreateColumn<Member>(nameof(Member.Id));
    private static readonly SeedColumn _memberTenantId = CreateColumn<Member>(nameof(Member.TenantId));

    public static SeedTable Customers { get; } = new()
    {
        RowType = typeof(Customer),
        Columns =
        [
            _customerId,
            new SeedColumn { Member = typeof(Customer).GetProperty(nameof(Customer.Name)), MaxLength = 3 },
            new SeedColumn { Member = typeof(Customer).GetProperty(nameof(Customer.Photo)), MaxLength = 2 },
            new SeedColumn { Member = typeof(Customer).GetProperty(nameof(Customer.Balance)), Precision = 4, Scale = 2 },
        ],
        ForeignKeys = [],
        UniqueConstraints = [new SeedUniqueConstraint([_customerId])],
    };

    public static SeedTable Coupons { get; } = new()
    {
        RowType = typeof(Coupon),
        Columns = [_couponId],
        ForeignKeys = [],
        UniqueConstraints = [new SeedUniqueConstraint([_couponId])],
    };

    public static SeedTable Orders { get; } = CreateOrders();

    public static SeedTable Profiles { get; } = CreateProfiles();

    public static SeedTable OrdersWithoutParentTypes { get; } = Orders with
    {
        ForeignKeys = [.. Orders.ForeignKeys.Select(RemoveParentType)],
    };

    public static SeedTable OrdersWithOneNullCoupon { get; } = OrdersWithoutParentTypes with
    {
        UniqueConstraints = [new SeedUniqueConstraint(FindCouponLink(Orders).Columns) { CanRepeatNull = false }],
    };

    public static SeedTable Chickens { get; } = new()
    {
        RowType = typeof(Chicken),
        Columns = [_chickenId, _chickenEggId],
        ForeignKeys = [CreateRequiredLink<Egg>([_chickenEggId], [_eggId])],
        UniqueConstraints = [new SeedUniqueConstraint([_chickenId])],
    };

    public static SeedTable Eggs { get; } = new()
    {
        RowType = typeof(Egg),
        Columns = [_eggId, _eggChickenId],
        ForeignKeys = [CreateRequiredLink<Chicken>([_eggChickenId], [_chickenId])],
        UniqueConstraints = [new SeedUniqueConstraint([_eggId])],
    };

    public static SeedTable Projects { get; } = new()
    {
        RowType = typeof(Project),
        Columns = [_projectId, _projectTenantId],
        ForeignKeys = [],
        UniqueConstraints = [new SeedUniqueConstraint([_projectId])],
    };

    public static SeedTable Members { get; } = new()
    {
        RowType = typeof(Member),
        Columns = [_memberId, _memberTenantId],
        ForeignKeys = [],
        UniqueConstraints = [new SeedUniqueConstraint([_memberId])],
    };

    public static SeedTable Tickets { get; } = CreateTickets();

    private static SeedTable CreateOrders()
    {
        var id = CreateColumn<Order>(nameof(Order.Id));
        var customerId = CreateColumn<Order>(nameof(Order.CustomerId));
        var couponId = new SeedColumn { Member = typeof(Order).GetProperty(nameof(Order.CouponId)), IsNullable = true };
        var couponLink = new SeedForeignKey
        {
            ParentType = typeof(Coupon),
            ParentName = nameof(Coupon),
            Columns = [couponId],
            ParentColumns = [_couponId],
            IsRequired = false,
        };
        return new SeedTable
        {
            RowType = typeof(Order),
            Columns = [id, customerId, couponId],
            ForeignKeys = [CreateRequiredLink<Customer>([customerId], [_customerId]), couponLink],
            UniqueConstraints = [new SeedUniqueConstraint([id])],
        };
    }

    private static SeedTable CreateProfiles()
    {
        var id = CreateColumn<Profile>(nameof(Profile.Id));
        var customerId = CreateColumn<Profile>(nameof(Profile.CustomerId));
        return new SeedTable
        {
            RowType = typeof(Profile),
            Columns = [id, customerId],
            ForeignKeys = [CreateRequiredLink<Customer>([customerId], [_customerId])],
            UniqueConstraints = [new SeedUniqueConstraint([id]), new SeedUniqueConstraint([customerId])],
        };
    }

    private static SeedTable CreateTickets()
    {
        var id = CreateColumn<Ticket>(nameof(Ticket.Id));
        var tenantId = CreateColumn<Ticket>(nameof(Ticket.TenantId));
        var projectId = CreateColumn<Ticket>(nameof(Ticket.ProjectId));
        var memberId = CreateColumn<Ticket>(nameof(Ticket.MemberId));
        return new SeedTable
        {
            RowType = typeof(Ticket),
            Columns = [id, tenantId, projectId, memberId],
            ForeignKeys =
            [
                CreateRequiredLink<Project>([tenantId, projectId], [_projectTenantId, _projectId]),
                CreateRequiredLink<Member>([tenantId, memberId], [_memberTenantId, _memberId]),
            ],
            UniqueConstraints = [new SeedUniqueConstraint([id])],
        };
    }

    private static SeedForeignKey FindCouponLink(SeedTable orders) =>
        orders.ForeignKeys.Single(foreignKey => foreignKey.ParentType == typeof(Coupon));

    private static SeedForeignKey RemoveParentType(SeedForeignKey foreignKey) => new()
    {
        ParentType = null,
        ParentName = foreignKey.ParentName,
        Columns = foreignKey.Columns,
        ParentColumns = foreignKey.ParentColumns,
        IsRequired = foreignKey.IsRequired,
    };

    private static SeedColumn CreateColumn<T>(string name) => new() { Member = typeof(T).GetProperty(name) };

    private static SeedForeignKey CreateRequiredLink<TParent>(
        IReadOnlyList<SeedColumn> columns,
        IReadOnlyList<SeedColumn> parentColumns) => new()
        {
            ParentType = typeof(TParent),
            ParentName = typeof(TParent).Name,
            Columns = columns,
            ParentColumns = parentColumns,
            IsRequired = true,
        };
}
