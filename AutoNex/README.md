# AutoNex

The repair workflow backend is an ASP.NET Core Web API in `AutoNex.Api`, backed by SQLite and Entity Framework Core. It includes customer registration/login, customer-owned repair bookings and reviews, an admin repair queue, mechanic assignment, progress updates, and additional-work approval. Pending repairs are prioritized with a custom binary min-heap.

## Requirements

- .NET 8 SDK

No separate database server or manual SQL setup is needed. The SQLite database file (`autonex.db`) and its tables are created in the API's working directory when the app starts and applies its migrations.

## Configure and run (PowerShell)

Set a JWT signing key of at least 32 UTF-8 bytes and the initial admin account credentials in environment variables. The default SQLite connection is configured in `appsettings.json`.

```powershell
$env:Jwt__Key = 'REPLACE_WITH_A_RANDOM_SECRET_OF_AT_LEAST_32_CHARACTERS'
$env:InitialAdmin__Email = 'admin@example.com'
$env:InitialAdmin__Password = 'REPLACE_WITH_A_STRONG_PASSWORD'
$env:InitialAdmin__Name = 'AutoNex Admin'
Set-Location .\AutoNex\AutoNex.Api
dotnet run --urls http://127.0.0.1:5137
```

The configured admin email and password are applied at startup. If that email is new and exactly one admin already exists, that admin account is updated; if no admin exists, one is created. With multiple admins, configure the email of the account to update. The configured email must not belong to a customer account. For local development, store these settings with .NET user-secrets rather than committing credentials. Customer accounts are created through `POST /api/auth/register`. The default CORS origins include the `4173` origins used below and the `5501` origins used by VS Code Live Server; configure `Cors__AllowedOrigins__0` and `Cors__AllowedOrigins__1` when using different frontend origins.

The static website's `api-client.js` calls `http://127.0.0.1:5137`. The API allows the frontend origins `http://127.0.0.1:4173`, `http://localhost:4173`, `http://127.0.0.1:5501`, and `http://localhost:5501` by default. In a second PowerShell terminal, serve the frontend from its root at the expected origin:

```powershell
py -m http.server 4173 --bind 127.0.0.1
```

Customer booking, repair tracking, customer approvals/reviews, admin login, and the admin Dashboard, Bookings, Mechanics, Repairs, and repair-count Reports pages use the API and SQLite database. Inventory and Expenses intentionally show an unconnected state instead of sample data; those records do not yet have API persistence.

## Repair API

All repair endpoints require a bearer token. Customer routes require the `Customer` role; admin routes require the `Admin` role.

- `POST /api/repairs` — book a repair
- `GET /api/repairs/availability` — list occupied future service slots for the customer booking calendar
- `GET /api/repairs` and `GET /api/repairs/{id}` — list/read the signed-in customer's repairs
- `POST /api/repairs/{id}/approval` — accept or decline requested extra work
- `POST /api/repairs/{id}/reviews` — review a completed repair
- `GET /api/admin/repairs/queue` — list pending bookings in custom heap priority order
- `GET /api/admin/repairs` — list all jobs
- `GET/POST /api/admin/repairs/mechanics` — list/add mechanics
- `POST /api/admin/repairs/{id}/decision` — accept/reject a booking
- `POST /api/admin/repairs/{id}/assignment` — assign a mechanic
- `POST /api/admin/repairs/{id}/progress` — update status and timeline
- `POST /api/admin/repairs/{id}/extra-work` — request customer approval for extra work

## Validation

The test suite covers priority jobs ahead of normal jobs, FIFO ordering for equal
priority slots, empty-queue behavior, one accepted booking per service slot,
mechanic assignment conflicts, and restoring inventory prices with undo
(including protection against overwriting newer changes).

```powershell
dotnet build .\AutoNex\AutoNex.Api\AutoNex.Api.csproj
dotnet test .\AutoNex\AutoNex.Tests\AutoNex.Tests.csproj
```

The tests target .NET 8. If only a newer runtime is installed, install the .NET 8 runtime/SDK or use a compatible roll-forward setting for local testing.
