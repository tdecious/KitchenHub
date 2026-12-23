# KitchenHub

Kitchen management for home cooks and professionals: groceries, recipes, expiration tracking, nutrition, and allergens.

## Stack

- **.NET 8** — Blazor UI (for now) + Minimal APIs (for upcoming React client)
- **Entity Framework Core** — SQLite (`kitchenhub.db` in the web project folder)

## Run locally

```powershell
cd C:\Users\tdeci\source\repos\KitchenHub
dotnet run --project src/KitchenHub.Web
```

- App / Blazor: `https://localhost:7195`
- Swagger (Development): `https://localhost:7195/swagger`

## API (JSON)

CORS allows Vite/React on `localhost:5173` and `localhost:3000`.

| Method | Path | Notes |
|--------|------|--------|
| GET | `/api/grocery-items` | Optional `?filter=expired\|expiring\|lowstock\|nodate` |
| GET | `/api/grocery-items/{id}` | |
| POST | `/api/grocery-items` | Create |
| PUT | `/api/grocery-items/{id}` | Update |
| DELETE | `/api/grocery-items/{id}` | |
| GET | `/api/pantry/dashboard` | Counts + alert lists |
| POST | `/api/receipts/parse` | `{ "text": "..." }` → parsed lines |
| POST | `/api/receipts/import` | `{ "lines": [ { "name", "quantity", "unit", "lineTotal?" } ] }` |

Enums serialize as strings (e.g. `"Pantry"`, `"Milk"`).

### Example — create item

```http
POST https://localhost:7195/api/grocery-items
Content-Type: application/json

{
  "name": "Whole milk",
  "quantity": 1,
  "unit": "gal",
  "location": "Refrigerator",
  "expiresOn": "2026-08-12",
  "minimumQuantity": 1,
  "allergens": ["Milk"]
}
```

## Solution layout

```
src/
  KitchenHub.Domain/         Entities, stock/expiration, receipt parser
  KitchenHub.Infrastructure/ EF Core, SQLite
  KitchenHub.Web/            Blazor + /api endpoints
tests/
  KitchenHub.Tests/
```
