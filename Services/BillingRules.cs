namespace NexusService.Services;

public sealed record BillCalculation(
    decimal PlanCharges,
    decimal EquipmentCharges,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal DueAmount);

public static class BillingRules
{
    public const decimal ServiceTaxRate = 0.1224m;

    public static decimal BulkDiscountRate(int connectionCount) => connectionCount switch
    {
        >= 50 => 1.00m,
        >= 25 => 0.75m,
        >= 15 => 0.50m,
        >= 10 => 0.25m,
        _ => 0m
    };

    public static (decimal Advance, decimal SecurityDeposit, decimal Discount) CalculateOrderAmounts(
        decimal monthlyAdvancePerConnection,
        decimal depositPerConnection,
        int connectionCount)
    {
        var discountRate = BulkDiscountRate(connectionCount);
        var advance = monthlyAdvancePerConnection * connectionCount;
        var deposit = depositPerConnection * connectionCount;
        var discount = decimal.Round((advance + deposit) * discountRate, 2, MidpointRounding.AwayFromZero);
        return (advance, deposit, discount);
    }

    public static BillCalculation CalculateBill(
        decimal planCharges,
        decimal equipmentCharges,
        decimal previousPayments)
    {
        var taxableAmount = planCharges + equipmentCharges;
        var tax = decimal.Round(taxableAmount * ServiceTaxRate, 2, MidpointRounding.AwayFromZero);
        var total = taxableAmount + tax;
        var paid = Math.Clamp(previousPayments, 0m, total);
        return new BillCalculation(planCharges, equipmentCharges, tax, total, paid, total - paid);
    }
}