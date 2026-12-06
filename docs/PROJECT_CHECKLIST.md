# Nexus Project Submission Checklist

## Modules
- [x] Home, About, Contact, plans, application, and tracking pages
- [x] ASP.NET Core Identity login/register and role-based dashboards
- [x] Admin employee, customer, plan, shop, vendor, and stock management
- [x] Retail application verification and payment entry
- [x] Technical feasibility, approval, provisioning, status, and equipment assignment
- [x] Accounts monthly invoices, tax, and due calculation
- [x] Customer profile, bills, connections, and feedback
- [x] Admin reports and CSV exports

## Database
- [ ] Add and review EF Core migrations
- [x] SQLite database configuration
- [x] Core relationships and unique identifiers
- [ ] Seed production data only after faculty confirmations

## Testing
- [x] Billing and bulk-discount unit tests created
- [ ] Run the test project
- [ ] Complete browser test for every role
- [ ] Test payment overpayment and stock shortage cases

## Submission Documents
- [ ] Certificate of Completion
- [ ] Table of Contents
- [ ] Problem Definition
- [ ] Customer Requirement Specification
- [ ] Project Plan
- [ ] ER Diagram
- [ ] Algorithms
- [ ] GUI Standards
- [ ] Interface Design
- [ ] Task Sheet
- [ ] Project Review
- [ ] Unit Testing Checklist
- [ ] Final Checklist

## Decisions That Need Faculty Confirmation
- The discount boundaries overlap in the source brief; implementation uses the highest applicable tier.
- Account ID follows `B/D/T + 3-digit city code + 12-digit serial`, not the conflicting 16-digit numeric statement.
- STD Yearly has no supplied price and is inactive until confirmed.
- Billing-cycle proration for hourly, quarterly, and yearly plans is not specified.
