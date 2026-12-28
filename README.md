# Small building management

An application for managing a small apartment building. It is an ASP.NET Core Blazor Web App on .NET 11 with static server-side rendering and a SQLite database.

Design: `docs/superpowers/specs/2026-12-27-building-app-design.md`.

The Vazirmatn font in `src/BuildingApp/wwwroot/fonts` is served by the application, under the licence in `OFL.txt` beside it.

## Colours

The colours are the custom properties at the top of `src/BuildingApp/wwwroot/app.css`, each with a light value; the dark values are in `dark.css` beside it. The app follows the device's setting unless light or dark is chosen on the account menu; that choice is kept in a cookie on the device (`docs/design/issue-33/notes.md`). Pages and styles use `var(--...)`, never a written colour, and a test checks this. Design: `docs/design/issue-29/notes.md`.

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

## The first manager account

There is no registration page. The first manager account is created on the server by a command that takes a phone number and a password. The same command resets a forgotten password.

With `dotnet run`, from the repository root:

```bash
dotnet run --project src/BuildingApp -- set-manager <phone> '<password>'
```

In the running container:

```bash
docker exec building-app dotnet BuildingApp.dll set-manager <phone> '<password>'
```

- The phone number is 11 digits starting with 0. The password has at least 8 characters. Persian, Arabic and Latin digits are the same.
- If the number already has an account, its password is replaced, a lock is removed, and the account becomes a manager. It stays a resident if it was one.
- The command uses the same data folder as the application and ends without starting a web server.
- The password stays in the history of your shell. Remove that line, or clear the history, if others use the machine.

After 5 wrong passwords an account is locked for 15 minutes.

A signed-in user changes their own password from the account menu. A wrong current password there counts toward the same lock. Other devices signed in to the account are signed out at their next request.

## Data

Everything the application stores is in one data folder: the database `building.db`, the bill images in `bills/`, and in `keys/` the keys that protect sign-in. Keep `keys/` with the data: without it everyone has to sign in again. Anyone who can read it can forge a sign-in, so protect the data folder.

The `DataFolder` setting (or environment variable) names it. A relative path is taken from the application's folder. The default is `data`, which is `src/BuildingApp/data` with `dotnet run`. In the container it is `/data`.

The data folder, database files, uploaded files and backups are never committed.

## Database changes

The application applies pending migrations when it starts. After changing the model, add a migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/BuildingApp --output-dir Persistence/Migrations
```
