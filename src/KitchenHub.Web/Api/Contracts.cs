using System.ComponentModel.DataAnnotations;
using KitchenHub.Domain;
using KitchenHub.Domain.Entities;
using KitchenHub.Domain.Enums;

namespace KitchenHub.Web.Api;

public record GroceryItemResponse(
    Guid Id,
    string Name,
    string? Brand,
    string? Barcode,
    decimal Quantity,
    decimal? MinimumQuantity,
    string Unit,
    PantryLocation Location,
    DateOnly? ExpiresOn,
    string ExpirationStatus,
    bool IsLowStock,
    int? DaysUntilExpiration,
    IReadOnlyList<Allergen> Allergens,
    NutritionFactsDto? Nutrition,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public record NutritionFactsDto(
    decimal? Calories,
    decimal? ProteinGrams,
    decimal? CarbohydrateGrams,
    decimal? FatGrams,
    decimal? FiberGrams,
    decimal? SugarGrams,
    decimal? SodiumMilligrams,
    string? ServingDescription);

public record UpsertGroceryItemRequest(
    [property: Required, MaxLength(200)] string Name,
    string? Brand,
    string? Barcode,
    decimal Quantity,
    decimal? MinimumQuantity,
    [property: Required, MaxLength(32)] string Unit,
    PantryLocation Location,
    DateOnly? ExpiresOn,
    IReadOnlyList<Allergen>? Allergens,
    NutritionFactsDto? Nutrition,
    string? Notes);

public record PantryDashboardResponse(
    int ExpiredCount,
    int ExpiringSoonCount,
    int LowStockCount,
    int NoExpirationDateCount,
    IReadOnlyList<GroceryItemResponse> Expired,
    IReadOnlyList<GroceryItemResponse> ExpiringSoon,
    IReadOnlyList<GroceryItemResponse> LowStock);

public record ParseReceiptRequest(string Text);

public record ParsedReceiptLineDto(
    string RawText,
    string Name,
    decimal Quantity,
    string Unit,
    decimal? UnitPrice,
    decimal? LineTotal,
    double Confidence,
    bool Include);

public record ParseReceiptResponse(
    IReadOnlyList<ParsedReceiptLineDto> Lines,
    IReadOnlyList<string> SkippedLines);

public record ImportReceiptLineRequest(
    string Name,
    decimal Quantity,
    string Unit,
    decimal? LineTotal,
    string? Notes);

public record ImportReceiptRequest(IReadOnlyList<ImportReceiptLineRequest> Lines);

public record ImportReceiptResponse(int ImportedCount, IReadOnlyList<Guid> Ids);

public static class GroceryItemMapper
{
    public static GroceryItemResponse ToResponse(GroceryItem item, DateOnly? today = null)
    {
        today ??= DateOnly.FromDateTime(DateTime.Today);
        var status = GroceryExpiration.GetStatus(item.ExpiresOn, today);

        return new GroceryItemResponse(
            item.Id,
            item.Name,
            item.Brand,
            item.Barcode,
            item.Quantity,
            item.MinimumQuantity,
            item.Unit,
            item.Location,
            item.ExpiresOn,
            status.ToString(),
            GroceryStock.IsLowStock(item.Quantity, item.MinimumQuantity),
            GroceryExpiration.DaysUntil(item.ExpiresOn, today),
            item.Allergens,
            ToDto(item.Nutrition),
            item.Notes,
            item.CreatedAt,
            item.UpdatedAt);
    }

    public static NutritionFacts? ToEntity(NutritionFactsDto? dto)
    {
        if (dto is null)
        {
            return null;
        }

        var hasData = dto.Calories.HasValue
            || dto.ProteinGrams.HasValue
            || dto.CarbohydrateGrams.HasValue
            || dto.FatGrams.HasValue
            || dto.FiberGrams.HasValue
            || dto.SugarGrams.HasValue
            || dto.SodiumMilligrams.HasValue
            || !string.IsNullOrWhiteSpace(dto.ServingDescription);

        if (!hasData)
        {
            return null;
        }

        return new NutritionFacts
        {
            Calories = dto.Calories,
            ProteinGrams = dto.ProteinGrams,
            CarbohydrateGrams = dto.CarbohydrateGrams,
            FatGrams = dto.FatGrams,
            FiberGrams = dto.FiberGrams,
            SugarGrams = dto.SugarGrams,
            SodiumMilligrams = dto.SodiumMilligrams,
            ServingDescription = dto.ServingDescription
        };
    }

    public static NutritionFactsDto? ToDto(NutritionFacts? nutrition) =>
        nutrition is null
            ? null
            : new NutritionFactsDto(
                nutrition.Calories,
                nutrition.ProteinGrams,
                nutrition.CarbohydrateGrams,
                nutrition.FatGrams,
                nutrition.FiberGrams,
                nutrition.SugarGrams,
                nutrition.SodiumMilligrams,
                nutrition.ServingDescription);

    public static void Apply(GroceryItem entity, UpsertGroceryItemRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
        entity.Barcode = string.IsNullOrWhiteSpace(request.Barcode) ? null : request.Barcode.Trim();
        entity.Quantity = request.Quantity;
        entity.MinimumQuantity = request.MinimumQuantity;
        entity.Unit = string.IsNullOrWhiteSpace(request.Unit) ? "each" : request.Unit.Trim();
        entity.Location = request.Location;
        entity.ExpiresOn = request.ExpiresOn;
        entity.Allergens = request.Allergens?.ToList() ?? [];
        entity.Nutrition = ToEntity(request.Nutrition);
        entity.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        entity.UpdatedAt = DateTimeOffset.UtcNow;
    }
}
