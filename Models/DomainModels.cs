using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace NexusService.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Retail = "Retail";
    public const string Technical = "Technical";
    public const string Accounts = "Accounts";
    public const string Customer = "Customer";
    public static readonly string[] All = [Admin, Retail, Technical, Accounts, Customer];
}

public enum ServiceType { DialUp, Broadband, Landline }
public enum OrderStatus { Pending, UnderFeasibilityCheck, Feasible, NotFeasible, Approved, ConnectionProvided, Rejected }
public enum ConnectionStatus { Active, TemporarilyInactive, PermanentlyInactive }

public sealed class AppUser : IdentityUser
{
    [MaxLength(120)] public string DisplayName { get; set; } = "";
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
}

public sealed class City
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(3, MinimumLength = 3)] public string Code { get; set; } = "";
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
}

public sealed class Customer
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    [Required, EmailAddress, MaxLength(256)] public string Email { get; set; } = "";
    [Required, MaxLength(30)] public string Phone { get; set; } = "";
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    public int CityId { get; set; }
    public City City { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<ServiceOrder> Orders { get; set; } = new List<ServiceOrder>();
    public ICollection<CustomerConnection> Connections { get; set; } = new List<CustomerConnection>();
}

public sealed class RetailShop
{
    public int Id { get; set; }
    [Required, MaxLength(140)] public string Name { get; set; } = "";
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    public int CityId { get; set; }
    public City City { get; set; } = null!;
    [MaxLength(30)] public string Phone { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class Vendor
{
    public int Id { get; set; }
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(256)] public string Email { get; set; } = "";
    [MaxLength(30)] public string Phone { get; set; } = "";
    [MaxLength(300)] public string Address { get; set; } = "";
}

public sealed class ProductStock
{
    public int Id { get; set; }
    [Required, MaxLength(140)] public string Name { get; set; } = "";
    [Required, MaxLength(50)] public string SKU { get; set; } = "";
    [Range(0, 1000000)] public int QuantityOnHand { get; set; }
    [Range(0, 10000000)] public decimal UnitPrice { get; set; }
    public int? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
}

public sealed class Plan
{
    public int Id { get; set; }
    public ServiceType ServiceType { get; set; }
    [Required, MaxLength(140)] public string Name { get; set; } = "";
    [MaxLength(80)] public string Validity { get; set; } = "";
    [Range(0, 10000000)] public decimal? Price { get; set; }
    [Range(0, 10000000)] public decimal SecurityDeposit { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ServiceOrder
{
    public int Id { get; set; }
    [Required, MaxLength(11)] public string OrderCode { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int PlanId { get; set; }
    public Plan Plan { get; set; } = null!;
    [Range(1, 1000)] public int Quantity { get; set; } = 1;
    public decimal AdvanceAmount { get; set; }
    public decimal SecurityDepositAmount { get; set; }
    public decimal BulkDiscountAmount { get; set; }
    public bool CustomerInitiated { get; set; }
    public bool RetailVerified { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    [MaxLength(800)] public string? FeasibilityNotes { get; set; }
    public int? RetailShopId { get; set; }
    public RetailShop? RetailShop { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<FeasibilityReport> FeasibilityReports { get; set; } = new List<FeasibilityReport>();
    public ICollection<CustomerConnection> Connections { get; set; } = new List<CustomerConnection>();
}

public sealed class FeasibilityReport
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public ServiceOrder Order { get; set; } = null!;
    public bool IsFeasible { get; set; }
    [Required, MaxLength(800)] public string Notes { get; set; } = "";
    [Required, MaxLength(450)] public string CheckedByUserId { get; set; } = "";
    public DateTimeOffset CheckedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CustomerConnection
{
    public int Id { get; set; }
    [Required, StringLength(16, MinimumLength = 16)] public string AccountId { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int OrderId { get; set; }
    public ServiceOrder Order { get; set; } = null!;
    public int PlanId { get; set; }
    public Plan Plan { get; set; } = null!;
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Active;
    public DateTimeOffset ActivatedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<ConnectionEquipment> Equipment { get; set; } = new List<ConnectionEquipment>();
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
}

public sealed class ConnectionEquipment
{
    public int Id { get; set; }
    public int ConnectionId { get; set; }
    public CustomerConnection Connection { get; set; } = null!;
    public int ProductStockId { get; set; }
    public ProductStock Product { get; set; } = null!;
    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReturnedAt { get; set; }
}

public sealed class Bill
{
    public int Id { get; set; }
    [Required, MaxLength(24)] public string BillNumber { get; set; } = "";
    public int ConnectionId { get; set; }
    public CustomerConnection Connection { get; set; } = null!;
    public DateTimeOffset BillingPeriod { get; set; }
    public decimal PlanCharges { get; set; }
    public decimal EquipmentCharges { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal PreviousDueAmount { get; set; }
    public decimal DueAmount { get; set; }
    public DateTimeOffset DueDate { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public sealed class Payment
{
    public int Id { get; set; }
    public int BillId { get; set; }
    public Bill Bill { get; set; } = null!;
    public decimal Amount { get; set; }
    [Required, MaxLength(30)] public string Method { get; set; } = "Cash";
    [Required, MaxLength(450)] public string ReceivedByUserId { get; set; } = "";
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CustomerFeedback
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    [Range(1, 5)] public int Rating { get; set; }
    [Required, MaxLength(1000)] public string Message { get; set; } = "";
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
}