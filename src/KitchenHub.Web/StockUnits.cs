namespace KitchenHub.Web;

/// <summary>
/// Common units for how much of a product you have on hand (inventory), not recipe measures.
/// </summary>
public static class StockUnits
{
    public const string Other = "other";

    public static readonly string[] Common =
    [
        "each",
        "lb",
        "oz",
        "kg",
        "g",
        "L",
        "ml",
        "gal",
        "fl oz",
        "bag",
        "box",
        "can",
        "bottle"
    ];
}
