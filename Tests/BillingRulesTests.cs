using NexusService.Services;
using Xunit;

namespace NexusService.Tests;

public sealed class BillingRulesTests
{
    [Theory]
    [InlineData(9, 0)]
    [InlineData(10, 0.25)]
    [InlineData(15, 0.50)]
    [InlineData(25, 0.75)]
    [InlineData(50, 1.00)]
    public void BulkDiscountUsesHighestApplicableTier(int quantity, decimal expectedRate)
    {
        Assert.Equal(expectedRate, BillingRules.BulkDiscountRate(quantity));
    }

    [Fact]
    public void TaxCalculates12Point24Percent()
    {
        var result = BillingRules.CalculateBill(100m, 20m, 50m);

        Assert.Equal(14.69m, result.TaxAmount);
        Assert.Equal(134.69m, result.TotalAmount);
        Assert.Equal(50m, result.PaidAmount);
        Assert.Equal(84.69m, result.DueAmount);
    }

    [Fact]
    public void MonthlyDueCanIncludePreviousBalance()
    {
        var previousDue = 84.69m;
        var current = BillingRules.CalculateBill(100m, 20m, 0m);

        Assert.Equal(219.38m, current.DueAmount + previousDue);
    }

    [Fact]
    public void BulkOrderAmountsIncludeAdvanceAndDeposit()
    {
        var result = BillingRules.CalculateOrderAmounts(100m, 500m, 12);

        Assert.Equal(1200m, result.Advance);
        Assert.Equal(6000m, result.SecurityDeposit);
        Assert.Equal(1800m, result.Discount);
    }
}
