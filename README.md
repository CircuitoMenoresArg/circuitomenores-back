# Circuito de Menores de Pádel — Backend

API backend construida con **C# .NET 8**, **Clean Architecture** (Monolito Modular), **Entity Framework Core** y **PostgreSQL 16**.

## Estructura

```text
├── .github/workflows/ci.yml              # CI en GitHub Actions (build, tests con Postgres 16 y Docker)
├── src/
│   ├── CircuitoMenores.Domain/           # Entidades, enums y constantes de dominio
│   ├── CircuitoMenores.Application/      # Casos de uso, DTOs e interfaces
│   ├── CircuitoMenores.Infrastructure/   # EF Core, migraciones, repositorios y seed
│   └── CircuitoMenores.Api/              # Controladores REST, Swagger, Healthcheck, SignalR y Cache
├── tests/
│   ├── CircuitoMenores.Domain.Tests/     # Pruebas unitarias de dominio
│   └── CircuitoMenores.IntegrationTests/ # Pruebas de integración HTTP + DB
├── docker-compose.yml                    # PostgreSQL 16 + API
├── Dockerfile                            # Imagen multi-stage .NET 8
└── global.json                           # Fija SDK .NET 8
```

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`global.json` fija la versión 8.0.x)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (recomendado para PostgreSQL y contenedores)

## Puesta en marcha

### Opción 1: Todo con Docker (API + PostgreSQL)

1. Copiar variables de entorno:
   ```bash
   cp .env.example .env
   ```
2. Levantar los servicios:
   ```bash
   docker compose up --build
   ```
3. Verificar:
   - Healthcheck: `http://localhost:5000/health`
   - Categorías iniciales (11): `http://localhost:5000/api/categorias`
   - Swagger UI: `http://localhost:5000/swagger`

### Opción 2: Solo PostgreSQL en Docker + API local con `dotnet`

1. Levantar únicamente la base de datos:
   ```bash
   docker compose up -d db
   ```
2. Ejecutar la API localmente (aplica migraciones automáticamente en `Development`):
   ```bash
   dotnet run --project src/CircuitoMenores.Api
   ```

## Pruebas automatizadas

Sin Docker (usa SQLite en memoria para integración):
```bash
dotnet test CircuitoMenores.sln
```

Contra PostgreSQL real:
```bash
TEST_POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=circuitomenores;Username=postgres;Password=postgres" dotnet test CircuitoMenores.sln
```

## Migraciones EF Core

Crear una nueva migración:
```bash
dotnet dotnet-ef migrations add <NombreMigracion> \
  --project src/CircuitoMenores.Infrastructure \
  --startup-project src/CircuitoMenores.Api \
  --output-dir Persistence/Migrations
```
