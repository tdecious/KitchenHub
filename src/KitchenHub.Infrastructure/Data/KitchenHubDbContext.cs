using System.Text.Json;
using KitchenHub.Domain.Entities;
using KitchenHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace KitchenHub.Infrastructure.Data;

public class KitchenHubDbContext(DbContextOptions<KitchenHubDbContext> options) : DbContext(options)
{
    public DbSet<GroceryItem> GroceryItems => Set<GroceryItem>();
    public DbSet<Recipe> Recipes => Set<Recipe>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var nutritionConverter = new ValueConverter<NutritionFacts?, string?>(
            v => v == null ? null : JsonSerializer.Serialize(v, jsonOptions),
            v => v == null ? null : JsonSerializer.Deserialize<NutritionFacts>(v, jsonOptions));

        var nutritionComparer = new ValueComparer<NutritionFacts?>(
            (a, b) => JsonSerializer.Serialize(a, jsonOptions) == JsonSerializer.Serialize(b, jsonOptions),
            v => v == null ? 0 : JsonSerializer.Serialize(v, jsonOptions).GetHashCode(),
            v => v == null ? null : JsonSerializer.Deserialize<NutritionFacts>(JsonSerializer.Serialize(v, jsonOptions), jsonOptions));

        var allergenConverter = new ValueConverter<List<Allergen>, string>(
            v => JsonSerializer.Serialize(v, jsonOptions),
            v => JsonSerializer.Deserialize<List<Allergen>>(v, jsonOptions) ?? new List<Allergen>());

        var allergenComparer = new ValueComparer<List<Allergen>>(
            (a, b) => (a ?? new List<Allergen>()).SequenceEqual(b ?? new List<Allergen>()),
            v => (v ?? new List<Allergen>()).Aggregate(0, (hash, allergen) => HashCode.Combine(hash, allergen.GetHashCode())),
            v => (v ?? new List<Allergen>()).ToList());

        modelBuilder.Entity<GroceryItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Brand).HasMaxLength(200);
            entity.Property(e => e.Barcode).HasMaxLength(32);
            entity.Property(e => e.Unit).HasMaxLength(32).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.Nutrition).HasConversion(nutritionConverter).Metadata.SetValueComparer(nutritionComparer);
            entity.Property(e => e.Allergens).HasConversion(allergenConverter).Metadata.SetValueComparer(allergenComparer);
        });

        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Instructions).HasMaxLength(8000);
            entity.Property(e => e.Allergens).HasConversion(allergenConverter).Metadata.SetValueComparer(allergenComparer);
        });
    }
}
