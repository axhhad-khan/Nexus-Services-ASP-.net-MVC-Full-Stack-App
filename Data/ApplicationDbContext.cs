using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NexusService.Models;

namespace NexusService.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<City> Cities => Set<City>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<RetailShop> RetailShops => Set<RetailShop>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<ProductStock> Products => Set<ProductStock>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<ServiceOrder> Orders => Set<ServiceOrder>();
    public DbSet<FeasibilityReport> FeasibilityReports => Set<FeasibilityReport>();
    public DbSet<CustomerConnection> Connections => Set<CustomerConnection>();
    public DbSet<ConnectionEquipment> ConnectionEquipment => Set<ConnectionEquipment>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<CustomerFeedback> Feedback => Set<CustomerFeedback>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<City>().HasIndex(city => city.Code).IsUnique();
        builder.Entity<Customer>().HasIndex(customer => customer.Email);
        builder.Entity<Plan>().Property(plan => plan.Price).HasPrecision(12, 2);
        builder.Entity<Plan>().Property(plan => plan.SecurityDeposit).HasPrecision(12, 2);
        builder.Entity<ProductStock>().Property(product => product.UnitPrice).HasPrecision(12, 2);
        builder.Entity<ServiceOrder>().HasIndex(order => order.OrderCode).IsUnique();
        builder.Entity<Bill>().HasIndex(bill => bill.BillNumber).IsUnique();
        builder.Entity<Bill>().HasIndex(bill => new { bill.ConnectionId, bill.BillingPeriod }).IsUnique();
        builder.Entity<CustomerConnection>().HasIndex(connection => connection.AccountId).IsUnique();
        builder.Entity<CustomerConnection>().Property(connection => connection.Status).HasConversion<string>();
        builder.Entity<ServiceOrder>().Property(order => order.Status).HasConversion<string>();
        builder.Entity<Bill>().Property(bill => bill.PlanCharges).HasPrecision(12, 2);
        builder.Entity<Bill>().Property(bill => bill.EquipmentCharges).HasPrecision(12, 2);
        builder.Entity<Bill>().Property(bill => bill.TaxRate).HasPrecision(6, 4);
        builder.Entity<Bill>().Property(bill => bill.TaxAmount).HasPrecision(12, 2);
        builder.Entity<Bill>().Property(bill => bill.TotalAmount).HasPrecision(12, 2);
        builder.Entity<Bill>().Property(bill => bill.PaidAmount).HasPrecision(12, 2);
        builder.Entity<Bill>().Property(bill => bill.PreviousDueAmount).HasPrecision(12, 2);
        builder.Entity<Bill>().Property(bill => bill.DueAmount).HasPrecision(12, 2);
        builder.Entity<Payment>().Property(payment => payment.Amount).HasPrecision(12, 2);

        builder.Entity<Customer>().HasOne(customer => customer.City).WithMany(city => city.Customers)
            .HasForeignKey(customer => customer.CityId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<AppUser>().HasOne(user => user.Customer).WithOne()
            .HasForeignKey<AppUser>(user => user.CustomerId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<ServiceOrder>().HasOne(order => order.Customer).WithMany(customer => customer.Orders)
            .HasForeignKey(order => order.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ServiceOrder>().HasOne(order => order.Plan).WithMany()
            .HasForeignKey(order => order.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CustomerConnection>().HasOne(connection => connection.Order).WithMany(order => order.Connections)
            .HasForeignKey(connection => connection.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CustomerConnection>().HasOne(connection => connection.Plan).WithMany()
            .HasForeignKey(connection => connection.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Bill>().HasOne(bill => bill.Connection).WithMany(connection => connection.Bills)
            .HasForeignKey(bill => bill.ConnectionId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Payment>().HasOne(payment => payment.Bill).WithMany(bill => bill.Payments)
            .HasForeignKey(payment => payment.BillId).OnDelete(DeleteBehavior.Restrict);
    }
}