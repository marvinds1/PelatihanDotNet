# PelatihanDotNet

Exercises from a .NET training program (OOP, SQL, and an ASP.NET Core Web API), hardened and updated to .NET 8.

| Folder | What it is |
|---|---|
| [`LearnWebApi/`](LearnWebApi) | ASP.NET Core 8 Web API: Application / Core (MediatR) / Persistence (EF Core + Pomelo MySQL, ASP.NET Identity, Redis cache), JWT auth with rotating refresh tokens |
| [`UserManagement/`](UserManagement) | Console app with admin and member login (in-memory, PBKDF2-hashed passwords) |
| [`SQL_Task/`](SQL_Task) | Relational schema and join queries (`DB_DotNet.sql`, `Query_Select&Join.sql`, result screenshot) |

Requirements: .NET SDK 8.0. LearnWebApi also needs MySQL 8.x; Redis is optional.

## LearnWebApi

### Configuration

No secrets are committed. `appsettings.json` only holds placeholders. Set real values with user-secrets during development, or with environment variables in other environments:

```bash
cd LearnWebApi/Application
dotnet user-secrets set "ConnectionStrings:Database" "Server=localhost;Port=3306;Database=learnwebapi;User=<user>;Password=<password>"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"     # optional; falls back to in-memory cache
dotnet user-secrets set "JWT_Conf:Key" "<random string, at least 32 characters>"
dotnet user-secrets set "Admin:Email" "admin@example.com"              # optional admin bootstrap
dotnet user-secrets set "Admin:Password" "<strong password>"
```

Environment variable equivalents: `ConnectionStrings__Database`, `ConnectionStrings__Redis`, `JWT_Conf__Key`, `Admin__Email`, `Admin__Password`.

Other settings, all with defaults:

| Setting | Default | Meaning |
|---|---|---|
| `JWT_Conf:DurationInMinutes` | 15 | Access-token lifetime |
| `JWT_Conf:RefreshTokenDays` | 7 | Refresh-token lifetime |
| `Cache:TtlSeconds` | 600 | Table-specification cache TTL |
| `RateLimiting:AuthPermitPerMinute` | 10 | Per-IP limit for Register/Login/RefreshToken |
| `Cors:AllowedOrigins` | `[]` | CORS allow-list |
| `Database:MigrateOnStartup` | false | Apply EF migrations on startup |

The app refuses to start when the JWT key is missing or shorter than 32 characters.

### Database

EF Core migrations for MySQL live in `Persistence/Migrations/Application` (Identity) and `Persistence/Migrations/Table` (TableSpecification). Apply them with `Database:MigrateOnStartup=true`, or with `dotnet ef database update --context ApplicationDBContext` / `--context TableContext` if you have the `dotnet-ef` tool. The `Admin` and `Users` roles are seeded. When `Admin:Email` is configured, the admin account is created (or promoted) at startup.

### Run

```bash
cd LearnWebApi
dotnet run --project Application        # Swagger UI at /swagger in Development
```

### Endpoints (`/api/v1`)

| Method | Path | Auth | Notes |
|---|---|---|---|
| POST | `Auth/Register` | anonymous | 409 if the email exists; assigns role `Users` |
| POST | `Auth/Login` | anonymous | `{ email, password }` → access + refresh token; lockout after 5 failures |
| POST | `Auth/RefreshToken` | anonymous | `{ accessToken, refreshToken }`; rotates the refresh token. Reusing an old token revokes the whole session |
| POST | `Auth/Logout` | bearer | Revokes the refresh token and every outstanding access token |
| POST | `Auth/CreateRole` | Admin | |
| POST | `Auth/AddRoleToUser` | Admin | |
| POST | `Table/Specification` | bearer | Bulk insert `{ listTable: [{ tableNumber, chairNumber, tablePic (≤75), type (≤50) }] }` |
| GET | `Table/Specification` | bearer | Optional `page`, `pageSize` (≤100); total in `X-Total-Count` |
| GET | `Table/Specification/{id}` | Users/Admin | 404 if unknown |
| POST/GET | `Table/Specification/Redis[/{id}]` | bearer | Same as above, served through the cache |

Cache: reads are cache-aside with a version key that is bumped after every successful insert, so stale lists are never served. If Redis is down, requests fall back to MySQL.

## UserManagement

```bash
cd UserManagement
USERMANAGEMENT_ADMIN_PASSWORD='<strong password>' dotnet run --project UserManagement
```

The admin username defaults to `admin` (override it with `USERMANAGEMENT_ADMIN_USERNAME`). If no password variable is set, the app asks for one on first run. Passwords must be at least 8 characters and are stored as PBKDF2-SHA512 hashes. Usernames are unique (case-insensitive).

## Tests

```bash
cd LearnWebApi && dotnet test        # integration tests (WebApplicationFactory + SQLite, no Docker needed)
cd UserManagement && dotnet test     # unit tests
```
