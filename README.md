# Nexus Services Management System

ASP.NET Core MVC with Entity Framework Core and SQLite for managing internet and landline services Link: "https://composed-broader-craps-mhz.trycloudflare.com".

## Requirements

- .NET 10 SDK
- Internet access for the first NuGet restore and remote font / photography assets

The source brief specifies .NET 9, which is out of support as of December 2026. This project targets .NET 10 LTS instead. SQLite is used as requested.

## Run locally

Open PowerShell in this folder and run:

```powershell
dotnet restore
dotnet run --launch-profile NexusService
```

Open `http://localhost:5090`. On the first run, the app applies EF Core migrations to create `nexus-service.db`, then seeds service plans, cities, role records, retail shops, vendors, and starter equipment. Schema changes should be handled by reviewed migrations rather than deleting the database.

## Development accounts

Set `NEXUS_DEMO_PASSWORD` before starting the app to seed development accounts. The password is never embedded in source code:

| Role | Email |
| --- | --- |
| Admin | `admin@nexus.local` |
| Retail | `retail@nexus.local` |
| Technical | `technical@nexus.local` |
| Accounts | `accounts@nexus.local` |
| Customer | `customer@nexus.local` |

These accounts are seeded only in the Development environment and only when `NEXUS_DEMO_PASSWORD` is configured. Override the shared development password with the `NEXUS_DEMO_PASSWORD` environment variable. Do not use the development accounts or password in production. To bootstrap a production administrator, set both `NEXUS_ADMIN_EMAIL` and `NEXUS_ADMIN_PASSWORD` before starting the application.

## Implemented workflows

- Public service pages, exact plan catalog, customer registration, connection application, order tracking, and account tracking.
- Role-based Admin, Retail, Technical, Accounts, and Customer areas using ASP.NET Core Identity.
- Retail verification before technical feasibility review; approval and connection provisioning afterward.
- Generated order IDs (`D`, `T`, or `B` plus a 10-digit sequence) and 16-character account IDs (service prefix, 3-digit city code, 12-digit sequence).
- Admin management for employees, service plans, vendors, retail shops, and equipment stock.
- Equipment assignment, stock decrement, monthly bill generation, 12.24% service tax, payment recording, customer bill visibility, and feedback.
- Complete employee, customer, vendor, retail shop, plan, and stock create/edit/delete or disable workflows.
- Admin reports for orders, connections, billing, payments, inventory value, and CSV exports.

## Source-brief decisions

- Customer applications are accepted online but require retail verification before technical review, resolving the brief's conflicting order-placement requirements.
- Account IDs are implemented as 16-character alphanumeric IDs, following the documented prefix + city code + 12-digit serial structure rather than the contradictory “16-digit numeric” label.
- Overlapping bulk-discount boundaries use the higher tier: 10-14 = 25%, 15-24 = 50%, 25-49 = 75%, and 50+ = 100%. The discount applies to the advance and security deposit.
- The plan names, USD prices, and security deposits follow the brief. STD Yearly has no source price, so it is seeded inactive and excluded from applications until an administrator enters a confirmed amount.
- Listed plan prices are used as the bill's plan charge; the brief does not define proration for hourly, quarterly, half-yearly, or yearly plans. Confirm billing-cycle rules before production use.
