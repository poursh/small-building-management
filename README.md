# Small building management

An application for managing a small apartment building. It is an ASP.NET Core Blazor Web App on .NET 11 with static server-side rendering and a SQLite database.

Design: `docs/superpowers/specs/2026-12-27-building-app-design.md`.

## Requirements

- .NET 11 SDK
- Docker, to run it in a container

## Commands

Run these from the repository root.

```bash
dotnet build
dotnet test
dotnet run --project src/BuildingApp     # http://localhost:5034
```

The health address is `/health`.

## Docker

```bash
docker build -t building-app .
docker run -d --name building-app -p 8080:8080 -v building-app-data:/data building-app
curl http://localhost:8080/health
```

The volume `building-app-data` keeps the data when the container is removed and created again.

## Data

Everything the application stores is in one data folder: the database `building.db` and the bill images in `bills/`.

The `DataFolder` setting (or environment variable) names it. A relative path is taken from the application's folder. The default is `data`, which is `src/BuildingApp/data` with `dotnet run`. In the container it is `/data`.

The data folder, database files, uploaded files and backups are never committed.

## Database changes

The application applies pending migrations when it starts. After changing the model, add a migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/BuildingApp --output-dir Persistence/Migrations
```
