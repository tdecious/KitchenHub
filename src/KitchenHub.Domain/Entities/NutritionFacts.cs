namespace KitchenHub.Domain.Entities;

/// <summary>
/// Per-serving or per-label nutrition snapshot. Amounts are optional until you enter or import data.
/// </summary>
public class NutritionFacts
{
    public decimal? Calories { get; set; }
    public decimal? ProteinGrams { get; set; }
    public decimal? CarbohydrateGrams { get; set; }
    public decimal? FatGrams { get; set; }
    public decimal? FiberGrams { get; set; }
    public decimal? SugarGrams { get; set; }
    public decimal? SodiumMilligrams { get; set; }
    public string? ServingDescription { get; set; }
}
