using System.ComponentModel.DataAnnotations;
using NexusService.Models;

namespace NexusService.Models;

public sealed class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class RegisterCustomerViewModel
{
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, Phone, MaxLength(30)] public string Phone { get; set; } = "";
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    [Range(1, int.MaxValue)] public int CityId { get; set; }
    [Required, MinLength(8), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
    public IReadOnlyList<City> Cities { get; set; } = [];
}

public sealed class ApplyOrderViewModel
{
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, Phone, MaxLength(30)] public string Phone { get; set; } = "";
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    [Range(1, int.MaxValue)] public int CityId { get; set; }
    [Range(1, int.MaxValue)] public int PlanId { get; set; }
    [Range(1, 1000)] public int Quantity { get; set; } = 1;
    public IReadOnlyList<City> Cities { get; set; } = [];
    public IReadOnlyList<Plan> Plans { get; set; } = [];
}

public sealed class OrderTrackingViewModel
{
    public string? OrderCode { get; set; }
    public string? AccountId { get; set; }
    public ServiceOrder? Order { get; set; }
    public CustomerConnection? Connection { get; set; }
}

public sealed class EmployeeCreateViewModel
{
    [Required, MaxLength(120)] public string DisplayName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(8), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = Roles.Retail;
}

public sealed class FeasibilityViewModel
{
    public int OrderId { get; set; }
    [Required] public bool IsFeasible { get; set; }
    [Required, MaxLength(800)] public string Notes { get; set; } = "";
}

public sealed class GenerateBillViewModel
{
    public int ConnectionId { get; set; }
    [Range(0, 1000000)] public decimal EquipmentCharges { get; set; }
}

public sealed class PaymentViewModel
{
    public int BillId { get; set; }
    [Range(0.01, 1000000)] public decimal Amount { get; set; }
    [Required] public string Method { get; set; } = "Cash";
}

public sealed class FeedbackViewModel
{
    [Range(1, 5)] public int Rating { get; set; } = 5;
    [Required, MaxLength(1000)] public string Message { get; set; } = "";
}

public sealed record EmployeeRowViewModel(AppUser User, string Role, bool Disabled);

public sealed class EmployeeEditViewModel
{
    [Required] public string Id { get; set; } = "";
    [Required, MaxLength(120)] public string DisplayName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Role { get; set; } = Roles.Retail;
}

public sealed class CustomerProfileViewModel
{
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    [Required, Phone, MaxLength(30)] public string Phone { get; set; } = "";
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    [Range(1, int.MaxValue)] public int CityId { get; set; }
    public IReadOnlyList<City> Cities { get; set; } = [];
}