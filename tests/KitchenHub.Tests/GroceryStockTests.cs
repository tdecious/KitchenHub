using KitchenHub.Domain;

namespace KitchenHub.Tests;

public class GroceryStockTests
{
    // InlineData only allows a fixed set of constant types (int, double, string, …) — not decimal?.
    // Use decimal literals with the 'm' suffix where the parameter is decimal, or TheoryData for nullable decimals.

    public static TheoryData<decimal, bool> OutOfStockCases { get; } = new()
    {
        { 0m, true },
        { -1m, true },
        { 0.001m, false },
        { 2m, false },
    };

    [Theory]
    [MemberData(nameof(OutOfStockCases))]
    public void IsOutOfStock_ReturnsExpected(decimal quantityOnHand, bool expected)
    {
        Assert.Equal(expected, GroceryStock.IsOutOfStock(quantityOnHand));
    }

    public static TheoryData<decimal, decimal?, bool> LowStockCases { get; } = new()
    {
        { 2m, null, false },
        { 2m, 3m, true },
        { 3m, 3m, true },
        { 4m, 3m, false },
        { 0m, 1m, true },
        { 1.5m, 2m, true },
    };

    [Theory]
    [MemberData(nameof(LowStockCases))]
    public void IsLowStock_WhenThresholdSet_ComparesQuantityToMinimum(
        decimal quantityOnHand,
        decimal? minimumQuantity,
        bool expected)
    {
        Assert.Equal(expected, GroceryStock.IsLowStock(quantityOnHand, minimumQuantity));
    }

    [Fact]
    public void IsLowStock_WithoutThreshold_IsNeverLowStock()
    {
        Assert.False(GroceryStock.IsLowStock(0, null));
        Assert.False(GroceryStock.IsLowStock(100, null));
    }

    public static TheoryData<decimal?, bool> ReorderThresholdCases { get; } = new()
    {
        { null, false },
        { 0m, true },
        { 2.5m, true },
    };

    [Theory]
    [MemberData(nameof(ReorderThresholdCases))]
    public void HasReorderThreshold_ReflectsWhetherMinimumIsSet(decimal? minimumQuantity, bool expected)
    {
        Assert.Equal(expected, GroceryStock.HasReorderThreshold(minimumQuantity));
    }
}
