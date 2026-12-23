using KitchenHub.Domain;
using KitchenHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KitchenHub.Web.Api;

public static class PantryDashboardEndpoints
{
    public static RouteGroupBuilder MapPantryDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/pantry").WithTags("Pantry");
        group.MapGet("/dashboard", GetDashboardAsync);
        return group;
    }

    private static async Task<IResult> GetDashboardAsync(IDbContextFactory<KitchenHubDbContext> dbFactory)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var all = await db.GroceryItems.ToListAsync();

        var expired = all
            .Where(i => GroceryExpiration.GetStatus(i.ExpiresOn, today) == ExpirationStatus.Expired)
            .OrderBy(i => i.ExpiresOn)
            .Select(i => GroceryItemMapper.ToResponse(i, today))
            .ToList();

        var expiring = all
            .Where(i => GroceryExpiration.GetStatus(i.ExpiresOn, today) == ExpirationStatus.ExpiringSoon)
            .OrderBy(i => i.ExpiresOn)
            .Select(i => GroceryItemMapper.ToResponse(i, today))
            .ToList();

        var lowStock = all
            .Where(i => GroceryStock.IsLowStock(i.Quantity, i.MinimumQuantity))
            .OrderBy(i => i.Quantity)
            .ThenBy(i => i.Name)
            .Select(i => GroceryItemMapper.ToResponse(i, today))
            .ToList();

        var noDateCount = all.Count(i => i.ExpiresOn is null);

        return Results.Ok(new PantryDashboardResponse(
            expired.Count,
            expiring.Count,
            lowStock.Count,
            noDateCount,
            expired,
            expiring,
            lowStock));
    }
}
