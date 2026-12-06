using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexusService.Models;

namespace NexusService.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IWebHostEnvironment environment)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.OpenConnectionAsync();
        await using var tableCommand = db.Database.GetDbConnection().CreateCommand();
        tableCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Customers';";
        var existingApplicationTable = Convert.ToInt32(await tableCommand.ExecuteScalarAsync()) > 0;

        await using var historyCommand = db.Database.GetDbConnection().CreateCommand();
        historyCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='__EFMigrationsHistory';";
        var historyTableExists = Convert.ToInt32(await historyCommand.ExecuteScalarAsync()) > 0;
        await db.Database.CloseConnectionAsync();

        if (existingApplicationTable && !historyTableExists)
        {
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE \"__EFMigrationsHistory\" (\"MigrationId\" TEXT NOT NULL CONSTRAINT \"PK___EFMigrationsHistory\" PRIMARY KEY, \"ProductVersion\" TEXT NOT NULL);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ('20261204181345_InitialCreate', '10.0.0');");
        }

        await db.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        if (!await db.Cities.AnyAsync())
        {
            db.Cities.AddRange(
                new City { Name = "Central City", Code = "001" },
                new City { Name = "North City", Code = "002" },
                new City { Name = "South City", Code = "003" });
            await db.SaveChangesAsync();
        }

        if (!await db.Vendors.AnyAsync())
        {
            db.Vendors.AddRange(
                new Vendor { Name = "Nexus Equipment Supply", Email = "supply@nexus.local", Phone = "0000000001", Address = "Central distribution center" },
                new Vendor { Name = "Telecom Hardware Co.", Email = "sales@telecomhardware.local", Phone = "0000000002", Address = "North equipment depot" });
            await db.SaveChangesAsync();
        }

        if (!await db.RetailShops.AnyAsync())
        {
            var cities = await db.Cities.OrderBy(city => city.Id).Take(3).ToListAsync();
            db.RetailShops.AddRange(
                new RetailShop { Name = "Nexus Central Shop", Address = "Central market service counter", Phone = "0000000010", CityId = cities[0].Id, IsActive = true },
                new RetailShop { Name = "Nexus North Shop", Address = "North retail district", Phone = "0000000011", CityId = cities[1].Id, IsActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.Products.AnyAsync())
        {
            var vendors = await db.Vendors.OrderBy(vendor => vendor.Id).Take(2).ToListAsync();
            db.Products.AddRange(
                new ProductStock { Name = "Standard Broadband Router", SKU = "RTR-BB-001", QuantityOnHand = 40, UnitPrice = 45m, VendorId = vendors[0].Id },
                new ProductStock { Name = "DSL Modem", SKU = "MDM-DL-001", QuantityOnHand = 30, UnitPrice = 25m, VendorId = vendors[0].Id },
                new ProductStock { Name = "Landline Gateway", SKU = "GW-LN-001", QuantityOnHand = 20, UnitPrice = 35m, VendorId = vendors[1].Id },
                new ProductStock { Name = "Fiber Terminal", SKU = "TRM-FB-001", QuantityOnHand = 15, UnitPrice = 75m, VendorId = vendors[1].Id });
            await db.SaveChangesAsync();
        }

        if (!await db.Plans.AnyAsync())
        {
            db.Plans.AddRange(
                Plan(ServiceType.DialUp, "10 Hours", "Hourly package", 50m, 325m),
                Plan(ServiceType.DialUp, "30 Hours", "Hourly package", 130m, 325m),
                Plan(ServiceType.DialUp, "60 Hours", "Hourly package", 260m, 325m),
                Plan(ServiceType.DialUp, "Unlimited 28Kbps Monthly", "Monthly", 75m, 325m),
                Plan(ServiceType.DialUp, "Unlimited 28Kbps Quarterly", "Quarterly", 150m, 325m),
                Plan(ServiceType.DialUp, "Unlimited 56Kbps Monthly", "Monthly", 100m, 325m),
                Plan(ServiceType.DialUp, "Unlimited 56Kbps Quarterly", "Quarterly", 180m, 325m),
                Plan(ServiceType.Broadband, "30 Hours", "Hourly package", 175m, 500m),
                Plan(ServiceType.Broadband, "60 Hours", "Hourly package", 315m, 500m),
                Plan(ServiceType.Broadband, "Unlimited 64Kbps Monthly", "Monthly", 225m, 500m),
                Plan(ServiceType.Broadband, "Unlimited 64Kbps Quarterly", "Quarterly", 400m, 500m),
                Plan(ServiceType.Broadband, "Unlimited 128Kbps Monthly", "Monthly", 350m, 500m),
                Plan(ServiceType.Broadband, "Unlimited 128Kbps Quarterly", "Quarterly", 445m, 500m),
                Plan(ServiceType.Landline, "Local Unlimited Yearly", "Yearly", 75m, 250m),
                Plan(ServiceType.Landline, "Local Monthly", "Monthly", 35m, 250m),
                Plan(ServiceType.Landline, "STD Monthly", "Monthly", 125m, 250m),
                Plan(ServiceType.Landline, "STD Half-Yearly", "Half-yearly", 420m, 250m),
                Plan(ServiceType.Landline, "STD Yearly", "Yearly", null, 250m, false));
            await db.SaveChangesAsync();
        }

        var adminEmail = Environment.GetEnvironmentVariable("NEXUS_ADMIN_EMAIL");
        var adminPassword = Environment.GetEnvironmentVariable("NEXUS_ADMIN_PASSWORD");
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            await EnsureDemoUserAsync(provider, adminEmail, "Nexus Administrator", Roles.Admin, adminPassword);

        if (environment.IsDevelopment())
        {
            var demoPassword = Environment.GetEnvironmentVariable("NEXUS_DEMO_PASSWORD");
            if (string.IsNullOrWhiteSpace(demoPassword))
                return;
            await EnsureDemoUserAsync(provider, "admin@nexus.local", "Nexus Administrator", Roles.Admin, demoPassword);
            await EnsureDemoUserAsync(provider, "retail@nexus.local", "Retail Employee", Roles.Retail, demoPassword);
            await EnsureDemoUserAsync(provider, "technical@nexus.local", "Technical Employee", Roles.Technical, demoPassword);
            await EnsureDemoUserAsync(provider, "accounts@nexus.local", "Accounts Employee", Roles.Accounts, demoPassword);
            await EnsureDemoCustomerAsync(provider, demoPassword);
        }
    }

    private static Plan Plan(ServiceType type, string name, string validity, decimal? price, decimal deposit, bool isActive = true) => new()
    {
        ServiceType = type,
        Name = name,
        Validity = validity,
        Price = price,
        SecurityDeposit = deposit,
        IsActive = isActive
    };

    private static async Task EnsureDemoUserAsync(IServiceProvider provider, string email, string displayName, string role, string password)
    {
        var userManager = provider.GetRequiredService<UserManager<AppUser>>();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = displayName };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
    }

    private static async Task EnsureDemoCustomerAsync(IServiceProvider provider, string password)
    {
        var userManager = provider.GetRequiredService<UserManager<AppUser>>();
        const string email = "customer@nexus.local";
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return;

        var db = provider.GetRequiredService<ApplicationDbContext>();
        var city = await db.Cities.OrderBy(item => item.Id).FirstAsync();
        var customer = new Customer
        {
            FullName = "Demo Customer",
            Email = email,
            Phone = "0000000000",
            Address = "Demo address",
            CityId = city.Id
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = customer.FullName,
            CustomerId = customer.Id
        };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
        await userManager.AddToRoleAsync(user, Roles.Customer);
    }
}