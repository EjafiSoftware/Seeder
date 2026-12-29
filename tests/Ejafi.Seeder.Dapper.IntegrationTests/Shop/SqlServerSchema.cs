namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal static class SqlServerSchema
{
    private const string TablesSql = """
        EXEC (N'CREATE SCHEMA sales;');
        EXEC (N'CREATE SCHEMA archive;');

        CREATE TABLE sales.Customer
        (
            Id int IDENTITY PRIMARY KEY,
            Email nvarchar(200) NOT NULL UNIQUE,
            Nickname nvarchar(6) NULL,
            CreditLimit decimal(4, 2) NOT NULL,
            Version rowversion NOT NULL
        );
        CREATE TABLE sales.Coupon
        (
            Id uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
            Code varchar(8) NOT NULL UNIQUE,
            UseCount int NOT NULL DEFAULT 0
        );
        CREATE TABLE sales.Orders
        (
            Id bigint IDENTITY PRIMARY KEY,
            CustomerId int NOT NULL REFERENCES sales.Customer,
            CouponId uniqueidentifier NULL REFERENCES sales.Coupon,
            PlacedAt datetime2 NOT NULL,
            PlacedYear AS YEAR(PlacedAt)
        );
        CREATE TABLE sales.Order_Lines
        (
            OrderId bigint NOT NULL REFERENCES sales.Orders,
            LineNumber int NOT NULL,
            Quantity int NOT NULL,
            PRIMARY KEY (OrderId, LineNumber)
        );
        CREATE TABLE sales.CouponGrant
        (
            CustomerId int NOT NULL REFERENCES sales.Customer,
            CouponId uniqueidentifier NOT NULL REFERENCES sales.Coupon,
            PRIMARY KEY (CustomerId, CouponId)
        );
        CREATE TABLE sales.Seat
        (
            Id int IDENTITY PRIMARY KEY,
            CustomerId int NULL UNIQUE REFERENCES sales.Customer
        );
        CREATE TABLE sales.Locker
        (
            Id int IDENTITY PRIMARY KEY,
            CustomerId int NULL REFERENCES sales.Customer
        );
        CREATE UNIQUE INDEX IX_Locker_CustomerId ON sales.Locker (CustomerId) WHERE CustomerId IS NOT NULL;
        CREATE TABLE sales.Categories
        (
            Id int IDENTITY PRIMARY KEY,
            ParentId int NULL REFERENCES sales.Categories
        );
        CREATE TABLE sales.Tenant (Id int IDENTITY PRIMARY KEY);
        CREATE TABLE sales.Project
        (
            Id int IDENTITY PRIMARY KEY,
            TenantId int NOT NULL REFERENCES sales.Tenant,
            UNIQUE (TenantId, Id)
        );
        CREATE TABLE sales.Member
        (
            Id int IDENTITY PRIMARY KEY,
            TenantId int NOT NULL REFERENCES sales.Tenant,
            UNIQUE (TenantId, Id)
        );
        CREATE TABLE sales.Ticket
        (
            Id int IDENTITY PRIMARY KEY,
            TenantId int NOT NULL REFERENCES sales.Tenant,
            ProjectId int NOT NULL,
            MemberId int NOT NULL,
            FOREIGN KEY (TenantId, ProjectId) REFERENCES sales.Project (TenantId, Id),
            FOREIGN KEY (TenantId, MemberId) REFERENCES sales.Member (TenantId, Id)
        );
        CREATE TABLE sales.Document
        (
            Id int IDENTITY PRIMARY KEY,
            Content varbinary(max) NULL,
            PublishedOn date NOT NULL,
            OpensAt time NOT NULL,
            SentAt datetimeoffset NOT NULL,
            IsPublic bit NOT NULL,
            Kind int NOT NULL
        );
        CREATE TABLE sales.ShipmentStatus (Id int IDENTITY PRIMARY KEY);
        CREATE TABLE sales.Shipment
        (
            Id int IDENTITY PRIMARY KEY,
            StatusId int NOT NULL REFERENCES sales.ShipmentStatus
        );
        CREATE TABLE sales.Refund
        (
            Id int IDENTITY PRIMARY KEY,
            Amount int NOT NULL CHECK (Amount < 100)
        );
        CREATE TABLE sales.Invoice (Id int IDENTITY PRIMARY KEY);
        CREATE TABLE archive.Invoice (Id int IDENTITY PRIMARY KEY);
        CREATE TABLE sales.OrderAudit (OrderId bigint NOT NULL);
        CREATE TABLE sales.Badge
        (
            Id int IDENTITY PRIMARY KEY,
            CustomerId int NULL REFERENCES sales.Customer,
            IsDeleted bit NOT NULL
        );
        CREATE UNIQUE INDEX IX_Badge_CustomerId ON sales.Badge (CustomerId) WHERE IsDeleted = 0;
        CREATE TABLE sales.Shelf
        (
            Id int IDENTITY PRIMARY KEY,
            Height int NOT NULL,
            ValidFrom datetime2 GENERATED ALWAYS AS ROW START NOT NULL,
            ValidTo datetime2 GENERATED ALWAYS AS ROW END NOT NULL,
            PERIOD FOR SYSTEM_TIME (ValidFrom, ValidTo)
        )
        WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = archive.Shelf));
        CREATE TABLE sales.Country
        (
            Name nvarchar(60) NOT NULL,
            Id int IDENTITY PRIMARY KEY
        );
        CREATE TABLE sales.City
        (
            Id int IDENTITY PRIMARY KEY,
            CountryId int NOT NULL REFERENCES sales.Country
        );
        """;

    private const string FunctionSql = """
        CREATE FUNCTION sales.CountTenants() RETURNS int AS
        BEGIN
            RETURN (SELECT COUNT(*) FROM sales.Tenant);
        END;
        """;

    private const string ProductSql = """
        CREATE TABLE sales.Product
        (
            Id int IDENTITY PRIMARY KEY,
            RowGuid uniqueidentifier ROWGUIDCOL NOT NULL DEFAULT NEWID() UNIQUE,
            Name nvarchar(50) NOT NULL,
            Label AS N'#' + Name,
            TenantCount AS sales.CountTenants(),
            Path AS CAST(N'/1/' AS hierarchyid),
            Checksum varbinary(8) NOT NULL,
            Version rowversion NOT NULL
        );
        """;

    private const string TriggerSql = """
        CREATE TRIGGER sales.AuditOrders ON sales.Orders AFTER INSERT AS
        INSERT INTO sales.OrderAudit (OrderId) SELECT Id FROM inserted;
        """;

    public static IReadOnlyList<string> Scripts { get; } = [TablesSql, FunctionSql, ProductSql, TriggerSql];
}
