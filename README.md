# KitchenHub

Kitchen management for home cooks and professionals: groceries, recipes, expiration tracking, nutrition, and allergens.

## Stack

- **.NET 8** — Blazor Web App (interactive server)
- **Entity Framework Core** — SQLite (`kitchenhub.db` in the web project folder)

## Run locally

```powershell
cd C:\Users\tdeci\source\repos\KitchenHub
dotnet run --project src/KitchenHub.Web
```

Open the HTTPS URL shown in the terminal (usually `https://localhost:7xxx`).

## Solution layout

```
src/
  KitchenHub.Domain/         Entities and enums
  KitchenHub.Infrastructure/ EF Core, SQLite
  KitchenHub.Web/            Blazor UI
tests/
  KitchenHub.Tests/
```

## GitHub

Create a new repository at [github.com/new](https://github.com/new) named `KitchenHub`, then:

```powershell
cd C:\Users\tdeci\source\repos\KitchenHub
git init
git add .
git commit -m "Initial KitchenHub scaffold: Blazor, EF Core, SQLite"
git branch -M main
git remote add origin https://github.com/tdecious/KitchenHub.git
git push -u origin main
```
