# AI notes

## Tools used

- Claude (chat): planning, first draft of the service, Razor Pages, tests, the dashboard and the README draft.

## What I used it for

- Scaffolding the solution structure and the EF Core model.
- The grouped stock query and the optimistic-concurrency retry in `InventoryService`.
- xUnit tests, including the parallel-request tests.
- Draft wording for this README.

## Mistakes the AI made

I did not find any major logic errors in the generated code. I reviewed the stock rule and the concurrency flow line by line and checked them with the tests and by trying the rejection cases by hand. (Add any build errors or fixes you actually made here.)

## Where I made my own decisions

- **Models folder:** the AI left the input and read models in `Services/`, which is fine for a project this small. I moved them to `Models/` because I prefer room to grow, and `Domain/` should stay entities only.
- **Global usings:** I moved shared `using` statements into a global usings file to cut noise.
- **DI extension methods:** I moved service registration into extension methods so `Program.cs` stays short.
- **Global exception handling:** I added a global handler as a safety net, in addition to the service returning results for expected failures.
- **Enum as `byte`:** `MovementType` uses a `byte` underlying type, since it only has two values.
- **`DateTime.UtcNow` default:** `Product.CreatedUtc` defaults to the current UTC time, so it is never left unset.
- **No repository layer:** EF Core's `DbContext` is already a repository and unit of work. A wrapper would add complexity without removing coupling, so I left it out for now.
- **Records:** read models and results are records because they are immutable values compared by content. Input models stay classes because model binding needs settable properties.

## What I verified myself

- Built and ran the app and tested a duplicate SKU, issuing more than available, quantity 0, a bad product ID, deactivating a product and the dashboard.
- Ran the unit and concurrency tests.
- Read through `TryRecordMovementAsync` until I could explain the retry on the concurrency token.