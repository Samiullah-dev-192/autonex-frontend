# AutoNex

AutoNex is a vehicle repair management project with a static frontend and an ASP.NET Core API.

- The frontend is served from the repository root.
- The API and its tests are in `AutoNex/AutoNex.Api` and `AutoNex/AutoNex.Tests`.
- The API uses SQLite and Entity Framework Core migrations. Local database files are ignored by Git.

## Run locally

Requirements: .NET 8 SDK and Python 3.

In a PowerShell terminal at the repository root, configure the local admin and JWT key, then start the API:

```powershell
$env:Jwt__Key = 'REPLACE_WITH_A_RANDOM_SECRET_OF_AT_LEAST_32_CHARACTERS'
$env:InitialAdmin__Email = 'admin@example.com'
$env:InitialAdmin__Password = 'REPLACE_WITH_A_STRONG_PASSWORD'
$env:InitialAdmin__Name = 'AutoNex Admin'
dotnet run --project .\AutoNex\AutoNex.Api\AutoNex.Api.csproj --urls http://127.0.0.1:5137
```

In a second terminal at the repository root, serve the frontend:

```powershell
py -m http.server 4173 --bind 127.0.0.1
```

Open `http://127.0.0.1:4173`. The frontend calls the API at `http://127.0.0.1:5137` by default. Alternatively, `Start AutoNex.cmd` starts the API and opens the frontend through that same origin at `http://127.0.0.1:5137`.

For backend setup details and API routes, see [`AutoNex/README.md`](./AutoNex/README.md).

## Validate

```powershell
dotnet build .\AutoNex\AutoNex.Api\AutoNex.Api.csproj
dotnet test .\AutoNex\AutoNex.Tests\AutoNex.Tests.csproj
```
