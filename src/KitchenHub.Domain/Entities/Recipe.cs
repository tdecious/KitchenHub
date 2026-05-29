using KitchenHub.Domain.Enums;

namespace KitchenHub.Domain.Entities;

/// <summary>
/// Recipe header. Ingredients and steps will expand in a later phase.
/// </summary>
public class Recipe
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Servings { get; set; } = 4;
    public string? Instructions { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<Allergen> Allergens { get; set; } = [];
}
