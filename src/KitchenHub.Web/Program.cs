using System.Text.Json.Serialization;
using KitchenHub.Infrastructure;
using KitchenHub.Infrastructure.Data;
using KitchenHub.Web.Api;
using KitchenHub.Web.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("KitchenHub")
    ?? "Data Source=kitchenhub.db";

builder.Services.AddKitchenHubInfrastructure(connectionString);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactDev", policy =>
        policy.WithOrigins(
                "http://localhost:5173",
                "https://localhost:5173",
                "http://localhost:3000",
                "https://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "KitchenHub API",
        Version = "v1",
        Description = "Pantry, dashboard, and receipt import endpoints."
    });
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<KitchenHubDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// Register before Blazor catch-all routes. Keep available outside Development
// so local IIS Express / mis-set environment still gets docs.
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "KitchenHub API v1");
    options.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();
app.UseCors("ReactDev");
app.UseStaticFiles();
app.UseAntiforgery();

app.MapGet("/api", () => Results.Ok(new
{
    name = "KitchenHub API",
    swagger = "/swagger",
    endpoints = new[]
    {
        "/api/grocery-items",
        "/api/pantry/dashboard",
        "/api/receipts/parse",
        "/api/receipts/import"
    }
})).ExcludeFromDescription();

app.MapGroceryItemsEndpoints();
app.MapPantryDashboardEndpoints();
app.MapReceiptEndpoints();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
