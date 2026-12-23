using KitchenHub.Domain.Entities;
using KitchenHub.Domain.Enums;
using KitchenHub.Domain.Receipts;
using KitchenHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KitchenHub.Web.Api;

public static class ReceiptEndpoints
{
    public static RouteGroupBuilder MapReceiptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/receipts").WithTags("Receipts");
        group.MapPost("/parse", Parse);
        group.MapPost("/import", ImportAsync);
        return group;
    }

    private static IResult Parse(ParseReceiptRequest request)
    {
        var result = ReceiptTextParser.Parse(request.Text);
        var lines = result.Lines.Select(l => new ParsedReceiptLineDto(
            l.RawText,
            l.Name,
            l.Quantity,
            l.Unit,
            l.UnitPrice,
            l.LineTotal,
            l.Confidence,
            l.Include)).ToList();

        return Results.Ok(new ParseReceiptResponse(lines, result.SkippedLines.ToList()));
    }

    private static async Task<IResult> ImportAsync(
        ImportReceiptRequest request,
        IDbContextFactory<KitchenHubDbContext> dbFactory)
    {
        if (request.Lines is null || request.Lines.Count == 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lines"] = ["At least one line is required."]
            });
        }

        var valid = request.Lines
            .Where(l => !string.IsNullOrWhiteSpace(l.Name))
            .ToList();

        if (valid.Count == 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lines"] = ["Each imported line needs a name."]
            });
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        var now = DateTimeOffset.UtcNow;
        var ids = new List<Guid>();

        foreach (var line in valid)
        {
            var entity = new GroceryItem
            {
                Name = line.Name.Trim(),
                Quantity = line.Quantity <= 0 ? 1 : line.Quantity,
                Unit = string.IsNullOrWhiteSpace(line.Unit) ? "each" : line.Unit.Trim(),
                Location = PantryLocation.Pantry,
                Notes = string.IsNullOrWhiteSpace(line.Notes)
                    ? line.LineTotal.HasValue
                        ? $"Imported from receipt (line total {line.LineTotal.Value:C})"
                        : "Imported from receipt"
                    : line.Notes.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };

            db.GroceryItems.Add(entity);
            ids.Add(entity.Id);
        }

        await db.SaveChangesAsync();
        return Results.Ok(new ImportReceiptResponse(ids.Count, ids));
    }
}
