# Small building management

An application for managing a small apartment building. It is an ASP.NET Core Blazor Web App on .NET 11 with static server-side rendering and a SQLite database.

Design: `docs/superpowers/specs/2026-12-27-building-app-design.md`.

The Vazirmatn font in `src/BuildingApp/wwwroot/fonts` is served by the application, under the licence in `OFL.txt` beside it.

## Colours

The colours are the custom properties at the top of `src/BuildingApp/wwwroot/app.css`, each with a light value; the dark values are in `dark.css` beside it. The app follows the device's setting unless light or dark is chosen on the account menu; that choice is kept in a cookie on the device (`docs/design/issue-33/notes.md`). Pages and styles use `var(--...)`, never a written colour, and a test checks this. Design: `docs/superpowers/specs/2026-12-30-astryx-look-design.md`.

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

Everything the application stores is in one data folder: the database `building.db`, the bill images in `bills/`, a prepared backup in `backup/`, and in `keys/` the keys that protect sign-in. Keep `keys/` with the data: without it everyone has to sign in again. Anyone who can read it can forge a sign-in, so protect the data folder.

The `DataFolder` setting (or environment variable) names it. A relative path is taken from the application's folder. The default is `data`, which is `src/BuildingApp/data` with `dotnet run`. In the container it is `/data`.

The data folder, database files, uploaded files and backups are never committed.

## Backup and restore

The manager downloads a backup from تنظیمات, پشتیبان‌گیری. It is one ZIP file, `backup-<Jalali date>.zip`, with the database (`building.db`) and the bill images (`bills/`). It can be taken while the application is in use.

The file holds all personal data and the password hashes. Keep it in a safe place, and not in the repository or a shared folder. The copy prepared on the server is in `backup/` in the data folder; it is removed when a new one is made, when the application starts, and after one hour.

The file does not have `keys/`, so after a restore everyone signs in again, with the passwords they had when the backup was taken.

### Restoring

Restore into an empty data folder. Never unpack a backup over existing data: files left beside the old database can damage the restored one. Keep the old data until you have checked the restored application.

With `dotnet run`, from the repository root (PowerShell). Stop the application first. Set `$backup` to where you keep the file, and run the whole block at once:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $backup = "$HOME\Downloads\backup-14051006.zip"

    # Everything is checked before anything is changed.
    if (-not (Test-Path src/BuildingApp/BuildingApp.csproj)) { throw "Run this from the repository root. Nothing was changed." }
    if (-not (Test-Path -LiteralPath $backup -PathType Leaf)) { throw "There is no file $backup. Nothing was changed." }
    $root = $PWD.ProviderPath
    $data = "$root\src\BuildingApp\data"
    $running = [bool](Get-Process BuildingApp -ErrorAction SilentlyContinue)
    try {
        if (Test-Path $data) {
            Get-ChildItem $data -File -Recurse |
                ForEach-Object { [System.IO.File]::Open($_.FullName, 'Open', 'Read', 'None').Close() }
        }
    } catch { $running = $true }
    if ($running) { throw "The application is running, or a data file is open. Nothing was changed." }

    # Both folders are beside the repository folder: outside it, and on the same drive.
    $time = Get-Date -Format yyyyMMdd-HHmmss
    $new = [System.IO.Path]::GetFullPath("$root\..\building-data-new-$time")
    $old = [System.IO.Path]::GetFullPath("$root\..\building-data-old-$time")
    try {
        try {
            Expand-Archive -LiteralPath $backup -DestinationPath $new
            if (-not (Test-Path "$new\building.db")) { throw "There is no building.db in it." }
        } catch { throw "$backup could not be unpacked. The data is unchanged. $_" }

        # A folder is renamed as a whole or not at all.
        $had = Test-Path $data
        if ($had) {
            try { [System.IO.Directory]::Move($data, $old) }
            catch { throw "The data folder is in use (close terminals and programs that are in it). The data is unchanged. $_" }
        }
        try { [System.IO.Directory]::Move($new, $data) }
        catch {
            if (-not $had) { throw "The backup was not put in place. There is no data folder, as before. $_" }
            try { [System.IO.Directory]::Move($old, $data) }
            catch { throw "The backup was not put in place. The data from before is in $old; rename it to $data before you start the application. $_" }
            throw "The backup was not put in place. The data is unchanged. $_"
        }
    } finally {
        # What was unpacked and not used is personal data.
        if (Test-Path $new) {
            try { Remove-Item $new -Recurse -Force }
            catch { Write-Warning "Delete $new yourself: it holds personal data." }
        }
    }

    if ($had) { Write-Host "Restored. The data from before is in $old" } else { Write-Host "Restored." }
    dotnet run --project src/BuildingApp
}
```

The `building-data-old-...` folder holds personal data: delete it when the restore is checked.

With Docker, restore into a new volume. The name has the time in it, so that every restore gets a new, empty one. Set `backup` to the full path of the file:

```bash
backup=/full/path/to/backup-14051006.zip
volume=building-app-restored-$(date +%Y%m%d-%H%M%S)
docker stop building-app && docker rm building-app
# The application runs as user 1654, which must own the files. It is started only if the restore works.
docker volume create "$volume" &&
docker run --rm -v "$volume":/data --mount type=bind,source="$backup",target=/backup.zip,readonly alpine \
  sh -c 'unzip /backup.zip -d /data && chown -R 1654:1654 /data' &&
docker run -d --name building-app -p 8080:8080 -v "$volume":/data building-app ||
echo "The restore failed. Do not use the volume $volume."
```

Then sign in and check the balances and a bill. Note the new volume's name (`docker volume ls`) and use it in place of `building-app-data` from then on. The volume used before is unchanged; remove it with `docker volume rm` when it is no longer needed. If the restore failed, start the application again on it with the `docker run` command under [Docker](#docker), with that volume's name.

## Database changes

The application applies pending migrations when it starts. After changing the model, add a migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/BuildingApp --output-dir Persistence/Migrations
```
