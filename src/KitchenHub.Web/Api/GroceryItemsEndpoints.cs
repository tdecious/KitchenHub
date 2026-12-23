using KitchenHub.Domain;
using KitchenHub.Domain.Entities;
using KitchenHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KitchenHub.Web.Api;

public static class GroceryItemsEndpoints
{
    public static RouteGroupBuilder MapGroceryItemsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/grocery-items").WithTags("GroceryItems");

        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetByIdAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);

        return group;
    }

    private static async Task<IResult> ListAsync(
        IDbContextFactory<KitchenHubDbContext> dbFactory,
        string? filter = null)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var items = await db.GroceryItems
            .OrderBy(i => i.ExpiresOn ?? DateOnly.MaxValue)
            .ThenBy(i => i.Name)
            .ToListAsync();

        var filtered = (filter?.Trim().ToLowerInvariant()) switch
        {
            "expired" => items.Where(i =>
                GroceryExpiration.GetStatus(i.ExpiresOn, today) == ExpirationStatus.Expired),
            "expiring" => items.Where(i =>
                GroceryExpiration.GetStatus(i.ExpiresOn, today) == ExpirationStatus.ExpiringSoon),
            "lowstock" => items.Where(i =>
                GroceryStock.IsLowStock(i.Quantity, i.MinimumQuantity)),
            "nodate" => items.Where(i => i.ExpiresOn is null),
            _ => items
        };

        return Results.Ok(filtered.Select(i => GroceryItemMapper.ToResponse(i, today)).ToList());
    }

    private static async Task<IResult> GetByIdAsync(
        Guid id,
        IDbContextFactory<KitchenHubDbContext> dbFactory)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var item = await db.GroceryItems.FindAsync(id);
        return item is null
            ? Results.NotFound()
            : Results.Ok(GroceryItemMapper.ToResponse(item));
    }

    private static async Task<IResult> CreateAsync(
        UpsertGroceryItemRequest request,
        IDbContextFactory<KitchenHubDbContext> dbFactory)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = ["Name is required."]
            });
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        var entity = new GroceryItem { CreatedAt = DateTimeOffset.UtcNow };
        GroceryItemMapper.Apply(entity, request);
        db.GroceryItems.Add(entity);
        await db.SaveChangesAsync();

        return Results.Created($"/api/grocery-items/{entity.Id}", GroceryItemMapper.ToResponse(entity));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpsertGroceryItemRequest request,
        IDbContextFactory<KitchenHubDbContext> dbFactory)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = ["Name is required."]
            });
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        var entity = await db.GroceryItems.FindAsync(id);
        if (entity is null)
        {
            return Results.NotFound();
        }

        GroceryItemMapper.Apply(entity, request);
        await db.SaveChangesAsync();
        return Results.Ok(GroceryItemMapper.ToResponse(entity));
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        IDbContextFactory<KitchenHubDbContext> dbFactory)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var entity = await db.GroceryItems.FindAsync(id);
        if (entity is null)
        {
            return Results.NotFound();
        }

        db.GroceryItems.Remove(entity);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
