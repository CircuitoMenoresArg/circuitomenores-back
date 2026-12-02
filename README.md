# Circuito de Menores de Pádel — Backend

API backend construida con **C# .NET 8**, **Clean Architecture** (Monolito Modular), **Entity Framework Core** y **PostgreSQL 16**.

## Estructura

```text
├── .github/
│   ├── pull_request_template.md    # Checklist obligatorio contra notas/
│   └── workflows/ci.yml            # CI en GitHub Actions (build, tests con Postgres 16 y Docker)
├── API/                            # Controladores REST, Extensions, Middleware, Swagger, SignalR y Cache
├── Application/                    # Common, DTOs, Exceptions, Interfaces, Services y UseCases
├── Domain/                         # Common, Constants, Entities, Enums, Exceptions y Services
├── Infrastructure/                 # Data (AppDbContext, Configurations, Migrations, Seeders), Repositories y Services
├── Tests/                          # Pruebas unitarias (Domain), integración, infraestructura y seguridad
├── notas/
│   └── reglas-y-especificacion.md  # Reglas de negocio, seguridad y control de calidad
├── docker-compose.yml              # PostgreSQL 16 + API
├── Dockerfile                      # Imagen multi-stage .NET 8
└── global.json                     # Fija SDK .NET 8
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
   dotnet run --project API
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
  --project Infrastructure \
  --startup-project API \
  --output-dir Data/Migrations
```
