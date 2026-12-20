# AGENTS.md — TesloShop (.NET 10)

Backend de tienda migrado desde NestJS (`04-teslo-shop`): productos, auth JWT con roles, archivos y mensajes en tiempo real. SQL Server LocalDB.

## Comandos
```bash
dotnet build TesloShop.slnx
dotnet test TesloShop.slnx          # usa LocalDB, base TesloDB_Test
dotnet tool restore && dotnet ef migrations add <Nombre> --project src/TesloShop.Api -o Common/Data/Migrations
dotnet ef database update --project src/TesloShop.Api
dotnet run --project src/TesloShop.Api   # http://localhost:3000
```

## Estructura
- `src/TesloShop.Api/Features/<Feature>/`: `*Endpoints.cs` (`IEndpoint`, descubierto solo) + un archivo por caso de uso (`static Handle`).
- `Common/`: `Data` (DbContext, entidades), `Errors` (formato Nest), `Validation` (`DtoReader`), `Auth` (JWT, `RequireAuth`).
- `static/products/`: imágenes (no versionadas). `Features/Seed/seed-data.json`: datos de `GET /api/seed`.

## Reglas
- Contrato idéntico a Nest: prefijo `/api`, camelCase, errores `{message, error, statusCode}`, validación con mensajes de class-validator, propiedades desconocidas → 400.
- POST devuelve 201 (también login). `password` y `userId` nunca salen.
- Proteger rutas: `.RequireAuth(Roles.Admin)`.
- Errores: `throw HttpError.BadRequest/NotFound/...`; únicos violados → `UniqueViolation.Message`.
- Tiempo real: SignalR `/hubs/messages`, token en header `authentication` o query `access_token`; eventos `clientes-updated`, `message-from-client`, `message-from-server`.
- Config: `ConnectionStrings:Default`, `HostApi`, `Jwt:Secret` (≥32 chars; en Development viene en appsettings.Development.json; en otro entorno usar user-secrets/variable). No subir secretos reales.
- Pruebas sin paralelismo (comparten base). Endpoint nuevo → prueba e2e.
