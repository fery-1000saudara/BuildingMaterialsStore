# Building Materials Store API

The solution follows Clean Architecture with dependencies pointing inward:

| Project | Responsibility |
| --- | --- |
| `src/BuildingMaterialsStore.Domain` | Domain models with no framework dependencies |
| `src/BuildingMaterialsStore.Application` | CQRS feature slices, validation pipeline, and service abstractions |
| `src/BuildingMaterialsStore.Infrastructure` | Identity, EF Core/SQL Server, JWT token generation, and SMTP implementations |
| `src/BuildingMaterialsStore.Api` | HTTP endpoints, middleware, authentication/rate-limiting setup, OpenAPI, and composition root |
| `tests/BuildingMaterialsStore.Application.Tests` | Unit tests for application handlers and validation behavior |
| `tests/BuildingMaterialsStore.Infrastructure.Tests` | Unit tests for token, notification, and SMTP services |
| `tests/BuildingMaterialsStore.Api.IntegrationTests` | End-to-end HTTP integration tests via `WebApplicationFactory` |

ASP.NET Core Identity persists accounts in SQL Server. MediatR dispatches
application commands through a FluentValidation pipeline behavior. JWT bearer
tokens are issued only after email verification.

Build the full solution from the repository root with:

```sh
dotnet build BuildingMaterialsStore.sln
```

Run the full test suite with:

```sh
dotnet test BuildingMaterialsStore.sln
```

## Configuration

Set these values in environment variables or a secret store; do not commit
connection strings, SMTP credentials, or the JWT signing key:

| Environment variable | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string |
| `Jwt__Issuer` | JWT issuer (defaults to `BuildingMaterialsStore.Api`) |
| `Jwt__Audience` | JWT audience (defaults to `BuildingMaterialsStoreClient`) |
| `Jwt__SigningKey` | Random signing key of at least 32 UTF-8 bytes |
| `Jwt__AccessTokenMinutes` | Access token lifetime; defaults to 60 |
| `Smtp__Host`, `Smtp__Port` | SMTP server and port |
| `Smtp__Username`, `Smtp__Password` | Optional SMTP credentials |
| `Smtp__FromEmail`, `Smtp__FromName` | Sender address and display name |
| `Smtp__UseStartTls`, `Smtp__UseSsl` | Select STARTTLS or implicit TLS, not both |
| `Auth__PublicBaseUrl` | Public API base URL used in verification links |
| `Auth__PasswordResetUrl` | Frontend page that receives `userId` and `token` query parameters |

For local development, store the SQL Server connection string with User Secrets
from the repository root:

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>" --project src/BuildingMaterialsStore.Api
```

JWT also requires a private signing key of at least 32 UTF-8 bytes. Generate
and store one locally without adding it to source control:

```sh
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/BuildingMaterialsStore.Api
```

For local email testing, Development (`src/BuildingMaterialsStore.Api/appsettings.Development.json`)
is configured to use Mailpit at `localhost:1025` without TLS or authentication.
Start Mailpit with Docker:

```sh
docker run --rm -d --name buildingmaterials-mailpit -p 1025:1025 -p 8025:8025 axllent/mailpit
```

Open `http://localhost:8025` to view messages. Stop the container with
`docker stop buildingmaterials-mailpit`. Mailpit captures messages for local
testing; it does not deliver them to real inboxes.

For a real SMTP provider, replace the Development settings with that provider's
host, port, TLS mode, username, password, and verified sender address using User
Secrets. A typical STARTTLS configuration uses port `587`:

```sh
dotnet user-secrets set "Smtp:Host" "<provider SMTP host>" --project src/BuildingMaterialsStore.Api
dotnet user-secrets set "Smtp:Port" "587" --project src/BuildingMaterialsStore.Api
dotnet user-secrets set "Smtp:Username" "<provider SMTP username>" --project src/BuildingMaterialsStore.Api
dotnet user-secrets set "Smtp:Password" "<provider SMTP password or app password>" --project src/BuildingMaterialsStore.Api
dotnet user-secrets set "Smtp:FromEmail" "<verified sender address>" --project src/BuildingMaterialsStore.Api
dotnet user-secrets set "Smtp:UseStartTls" "true" --project src/BuildingMaterialsStore.Api
dotnet user-secrets set "Smtp:UseSsl" "false" --project src/BuildingMaterialsStore.Api
```

Alternatively, set `ConnectionStrings__DefaultConnection` in the environment
where the API process runs. The API intentionally fails at startup if this value
is missing or empty.

The password-reset URL should point to a client page that collects a new password
and posts `userId`, `token`, and `newPassword` to `/api/auth/reset-password`.

## Database

Apply the included SQL Server schema after configuring the connection:

```sh
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update --project src/BuildingMaterialsStore.Infrastructure --startup-project src/BuildingMaterialsStore.Api
```

For future model changes, create a migration with
`dotnet ef migrations add <MigrationName> --project src/BuildingMaterialsStore.Infrastructure --startup-project src/BuildingMaterialsStore.Api`.

## Endpoints

| Method | Path | Purpose |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Register and send an email-verification link |
| `POST` | `/api/auth/login` | Issue a JWT only for verified accounts |
| `GET` | `/api/auth/verify-email` | Consume the verification token |
| `POST` | `/api/auth/forgot-password` | Send a reset link without disclosing account existence |
| `POST` | `/api/auth/reset-password` | Consume the reset token and set a new password |
| `GET` | `/health` | Check whether the API process is healthy |

All auth endpoints have an IP-based rate limit. OpenAPI is available at
`/openapi/v1.json` in development, with the Scalar API documentation UI at
`/scalar`. Example requests are in
`src/BuildingMaterialsStore.Api/BuildingMaterialsStore.Api.http`.
