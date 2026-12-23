using System.ComponentModel.DataAnnotations;
using KitchenHub.Domain.Enums;

namespace KitchenHub.Domain.Entities;

public class GroceryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Barcode { get; set; }
    public decimal Quantity { get; set; }

    /// <summary>
    /// Optional alert threshold — item is low stock when Quantity is at or below this value.
    /// </summary>
    public decimal? MinimumQuantity { get; set; }

    public string Unit { get; set; } = "each";
    public PantryLocation Location { get; set; } = PantryLocation.Pantry;
    public DateOnly? ExpiresOn { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public NutritionFacts? Nutrition { get; set; }
    public List<Allergen> Allergens { get; set; } = [];
    public string? Notes { get; set; }
}
