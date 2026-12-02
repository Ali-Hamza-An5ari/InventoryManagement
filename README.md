# Inventory & Stock Movements (Razor Pages)

Small ASP.NET Core module for tracking products and their stock levels on **.NET 10**.
Stock is never edited directly: it is always derived from a log of stock movements
(`sum(In) - sum(Out)`).

## Run it

Requirements: .NET 10 SDK.

```bash
dotnet run --project src/Inventory.Web
```

Open http://localhost:5080. The SQLite database (`inventory.db`) is created on first start and
seeded with a few products and movements, including low-stock and inactive examples.
Delete `inventory.db` to reset the data.

Run the tests:

```bash
dotnet test
```

Bootstrap is loaded from a CDN, so the UI needs an internet connection for styling.

## Structure

| Folder | Responsibility |
| --- | --- |
| `Domain/` | `Product`, `StockMovement`, `MovementType` |
| `Data/` | `InventoryDbContext`, database initialisation, seed data |
| `Services/` | `InventoryService`: all stock and validation logic; returns `OperationResult` instead of throwing for expected failures |
| ``Pages/`` | Thin UI layer: binds input, calls the service, renders |
| `tests/Inventory.Tests` | xUnit tests against a real SQLite file |

## Key decisions

**Stock is derived, not stored.** Current stock is computed with a grouped `SUM` over movements
(one query for the whole list page, no per-row queries). There is no editable stock column, so
the "someone typed the wrong number" class of bug cannot happen.

**"Out" can never take stock below zero, even under concurrent requests.** Check-then-insert is a
race: two requests can both read 5 in stock and both issue 4. `Product.ConcurrencyStamp` is an EF
concurrency token. Every "Out" movement changes it in the same `SaveChanges` that inserts the
movement. If two issues race, the second `UPDATE` matches zero rows, EF throws
`DbUpdateConcurrencyException`, and the service re-reads the new stock and re-checks (up to 5
attempts). The loser gets the normal "only N in stock" message. "In" movements do not need the
stamp because receiving goods can only raise stock, never break the rule.
`ConcurrencyTests` fires simultaneous issues to prove it.

**Unique SKU.** SKUs are trimmed and upper-cased, so `abc-1` and `ABC-1` collide. The service
checks first for a friendly message; a unique index is the real guarantee, and a violation from a
simultaneous create is caught and reported the same way.

**Soft deactivate instead of delete.** Products are deactivated with `IsActive`. Movements are
an audit log: deleting a product would either destroy that history or orphan it, and stock
reports and past orders would no longer add up. Foreign keys use `Restrict`, so a hard delete is
blocked by the database anyway. Inactive products are hidden by default, can be shown with a
checkbox, and cannot receive new movements until reactivated.

**Validation.** Data annotations on `ProductInput` / `MovementInput` give server-side field
errors; business rules live in the service. Basic client-side hints (`required`, `min`) are added
on top. Not-found and unexpected errors render a friendly error page.

## Stretch goals

- **Dashboard:** `/dashboard` shows total active SKUs and the count at or below reorder level. It reuses the product list query and the `IsLowStock` rule, so the dashboard can't disagree with the list.
- **Optimistic concurrency:** concurrency token on `Product` with a clean conflict message on movements and edits.

Not attempted: pagination and sorting, CSV export.

## Assumptions

- A single warehouse; movements are immutable (corrections are made with a new movement).
- SKU edits are allowed and must stay unique.
- Times are stored and shown in UTC.

## What I would improve with more time

- Pagination and sorting on the product list, plus the dashboard and JSON endpoint.
- Serve Bootstrap locally and add jQuery unobtrusive validation for instant client-side messages.
- Cache current stock on `Product`, updated in the same transaction, once lists get large.
- Move to SQL Server with a `rowversion` column if multiple app instances are expected.
