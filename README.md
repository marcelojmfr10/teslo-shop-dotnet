# TesloShop (.NET 10)

Migración del backend NestJS `04-teslo-shop` a .NET 10 + SQL Server LocalDB.

## Puesta en marcha
1. `dotnet tool restore && dotnet ef database update --project src/TesloShop.Api`
2. Copiar imágenes a `src/TesloShop.Api/static/products/` (no versionadas).
3. `dotnet run --project src/TesloShop.Api` → http://localhost:3000, `GET /api/seed` para datos iniciales (admin: `test1@google.com` / `Abc123`).
4. Documentación de la API: `/scalar/v1` (solo Development).

## Equivalencias con Nest
| Nest | .NET |
|---|---|
| Prisma + PostgreSQL | EF Core 10 + SQL Server LocalDB (arrays como colecciones JSON) |
| passport-jwt / bcrypt | JwtBearer / BCrypt.Net (hashes compatibles) |
| Swagger | OpenAPI + Scalar |
| Socket.IO | **SignalR** en `/hubs/messages` |

## Cambio para los clientes (Angular/React/Flutter)
Reemplazar `socket.io-client` por `@microsoft/signalr`; enviar el JWT en el header `authentication` (o `accessTokenFactory`). Eventos y métodos: `clientes-updated`, `message-from-client`, `message-from-server`.

Diferencias aceptadas: collation case-insensitive de SQL Server en `email/title/slug`; orden de ids (GUID) distinto al de PostgreSQL.
