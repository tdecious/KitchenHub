namespace KitchenHub.Domain;

/// <summary>
/// Rules for pantry inventory levels (amount on hand), separate from expiration dates.
/// </summary>
public static class GroceryStock
{
    public static bool IsOutOfStock(decimal quantityOnHand) => quantityOnHand <= 0;

    /// <summary>
    /// True when a reorder threshold is set and on-hand quantity is at or below it.
    /// </summary>
    public static bool IsLowStock(decimal quantityOnHand, decimal? minimumQuantity) =>
        minimumQuantity.HasValue && quantityOnHand <= minimumQuantity.Value;

    public static bool HasReorderThreshold(decimal? minimumQuantity) =>
        minimumQuantity.HasValue;
}
