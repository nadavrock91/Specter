using SQLite;

namespace Specter.Models;

[Table("sales")]
public sealed class Sale
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string Username { get; set; } = "";
    public DateTime Date { get; set; }
    public string ClientNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public string StatusCode { get; set; } = SaleStatusValues.NotConnected;
    public DateTime? ConnectedDate { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public int? ArchivedClientId { get; set; }
}

public static class SaleStatusValues
{
    public const string NotConnected = "not_connected";
    public const string Connected = "connected";
}

[Table("sale_types")]
public sealed class SaleType
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public decimal? CommissionAmount { get; set; }
    public string PaymentBasis { get; set; } = SaleTypePaymentBasis.OnConnection;
}

public static class SaleTypePaymentBasis
{
    public const string OnSale = "on_sale";
    public const string OnConnection = "on_connection";
}

[Table("sale_conducts")]
public sealed class SaleConduct
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
}

[Table("sale_type_links")]
public sealed class SaleTypeLink
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public int SaleId { get; set; }
    public int TypeId { get; set; }
}

[Table("sale_conduct_links")]
public sealed class SaleConductLink
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public int SaleId { get; set; }
    public int ConductId { get; set; }
}

[Table("sale_migration_state")]
public sealed class SaleMigrationState
{
    [PrimaryKey] public int Id { get; set; } = 1;
    public int ConductCount { get; set; }
    public int LinkedArchiveCount { get; set; }
    public bool NoticeShown { get; set; }
}
