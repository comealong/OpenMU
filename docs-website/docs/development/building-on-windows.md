---
title: Building on Windows
description: Build OpenMU on Windows with the tools and package caches under D:\DevTools\MuMain.
---

# Building on Windows

This page records the Windows build setup used for this checkout. It is useful
when the .NET SDK and dependency caches are kept under `D:\DevTools\MuMain`.
For the general setup and how to run the server, see [Run from source](../getting-started/from-source.md).

## Configure the tool paths

Open PowerShell in the repository root. Set these variables in each new shell
before restoring or building:

```powershell
$env:DOTNET_ROOT = 'D:\DevTools\MuMain\dotnet'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:NUGET_PACKAGES = 'D:\DevTools\MuMain\nuget-packages'
$env:npm_config_cache = 'D:\DevTools\MuMain\npm-cache'

& "$env:DOTNET_ROOT\dotnet.exe" --version
```

The build used .NET SDK `10.0.401`. Keep the custom .NET directory at the
front of `PATH`: build targets invoke `dotnet` themselves, and the system
installation may select an older SDK. NuGet and npm caches were moved from the
user profile to the two cache paths above. The `NUGET_PACKAGES` setting also
makes restored project assets point at the moved NuGet cache.

## Build from a clean checkout

For the full Windows build in one step, open PowerShell in the repository root
and run:

```powershell
.\build-windows.ps1
```

The script sets the .NET SDK and package-cache paths under
`D:\DevTools\MuMain`, restores packages, builds the persistence source
generator first, then builds the complete solution. It defaults to `Debug`;
pass `-Configuration Release` to build Release instead. It does not run tests.
The steps below are the equivalent commands if you need to run or troubleshoot
them individually.

Stop any running `MUnique.OpenMU.Startup` process before building. Projects
share the configuration output directories, and the running server locks files
that MSBuild needs to replace. The script checks for this and stops with the
process ID before starting a build. Its forced restore also refreshes stale
NuGet assets and writes packages to the configured D: cache.

Run these commands in order:

```powershell
& "$env:DOTNET_ROOT\dotnet.exe" restore src/MUnique.OpenMU.sln `
  --force --packages $env:NUGET_PACKAGES
if ($LASTEXITCODE -ne 0) { throw 'Solution restore failed.' }

& "$env:DOTNET_ROOT\dotnet.exe" build src/Persistence/SourceGenerator/MUnique.OpenMU.Persistence.SourceGenerator.csproj --no-restore
if ($LASTEXITCODE -ne 0) { throw 'Persistence source generator build failed.' }

& "$env:DOTNET_ROOT\dotnet.exe" build src/MUnique.OpenMU.sln --no-restore -m:1
if ($LASTEXITCODE -ne 0) { throw 'Solution build failed.' }
```

Build the persistence source generator first. The persistence projects run it
from pre-build targets with `dotnet run --no-build`; when the whole solution is
built in parallel from a clean state, those targets can start before the
generator executable exists. Building the generator first avoids that race.
`-m:1` keeps the subsequent solution build single-node and predictable.

The successful build produced the startup assembly at
`src/Startup/bin/Debug/MUnique.OpenMU.Startup.dll`. The full solution build also
compiles the test projects; it does not execute the tests.

## PostgreSQL on D:

The default OpenMU connection settings use `postgres/admin` on
`127.0.0.1:5432` and the `openmu` database. If the server reports
`NpgsqlException: Failed to connect to 127.0.0.1:5432` with socket error
10061, PostgreSQL is stopped or has not been installed. The repository's
[connection settings](../../../src/Persistence/EntityFramework/ConnectionSettings.xml)
show the actual local development defaults.

PostgreSQL 18.6 was installed with the official
[PostgreSQL Windows installer](https://www.postgresql.org/download/windows/)
from EDB. The installer and files are under `D:\DevTools\MuMain`; its
[command-line options](https://www.enterprisedb.com/docs/supported-open-source/postgresql/installing/command_line_parameters/)
allow the program directory, data directory, port, and components to be set:

```powershell
$installer = 'D:\DevTools\MuMain\downloads\postgresql-18.6-1-windows-x64.exe'
curl.exe -fL --retry 3 --output $installer `
  https://get.enterprisedb.com/postgresql/postgresql-18.6-1-windows-x64.exe
if ((Get-AuthenticodeSignature -LiteralPath $installer).Status -ne 'Valid') {
  throw 'The PostgreSQL installer signature is not valid.'
}

$prefix = 'D:\DevTools\MuMain\PostgreSQL\18'
$data = 'D:\DevTools\MuMain\PostgreSQL\data'

& $installer --mode unattended --unattendedmodeui minimal `
  --prefix $prefix --datadir $data --serverport 5432 `
  --superaccount postgres --superpassword admin `
  --serviceaccount postgres --servicepassword admin `
  --enable-components server,commandlinetools `
  --disable-components pgAdmin,stackbuilder `
  --enable_acledit 1 --create_shortcuts 0
```

In this environment, the installer command returned success while its `Setup`
window remained on the "Initialising the database cluster" screen for more than 10 minutes.
The process was idle, the data directory was empty, and no Windows service was
registered. Do not treat the progress bar or exit code as proof that setup
finished. Check the cluster and service before assuming the installation is
ready:

```powershell
Test-Path "$data\postgresql.conf"
Get-Service *postgres*
```

If the service account exists but the cluster and service do not, register the
service and initialize the empty data directory. Run these commands from an
Administrator PowerShell; the service account password below must match the
`postgres` Windows account created by the installer. Once confirmed that no
PostgreSQL service is running, close the stalled `Setup` window before using
this recovery sequence:

```powershell
$pgCtl = "$prefix\bin\pg_ctl.exe"
if (-not (Get-Service -Name postgresql-x64-18 -ErrorAction SilentlyContinue)) {
  & $pgCtl register -N postgresql-x64-18 -U '.\postgres' -P admin -D $data -S auto
}

icacls.exe $data /grant 'BUILTIN\Administrators:(OI)(CI)F' /T
icacls.exe $data /grant "$env:COMPUTERNAME\postgres:(OI)(CI)F" /T

# Only initialize an empty data directory.
if ((Get-ChildItem -LiteralPath $data -Force | Measure-Object).Count -ne 0) {
  throw 'The data directory is not empty; inspect it instead of reinitializing it.'
}
$passwordFile = 'D:\DevTools\MuMain\PostgreSQL\postgres-superuser.pw'
Set-Content -LiteralPath $passwordFile -Value 'admin' -NoNewline
icacls.exe $passwordFile /inheritance:r `
  /grant "$env:COMPUTERNAME\postgres:R" 'BUILTIN\Administrators:R'

$securePassword = ConvertTo-SecureString 'admin' -AsPlainText -Force
$credential = [System.Management.Automation.PSCredential]::new(
  "$env:COMPUTERNAME\postgres", $securePassword)
$process = Start-Process -FilePath "$prefix\bin\initdb.exe" `
  -ArgumentList @("--pgdata=$data", '--username=postgres', `
    "--pwfile=$passwordFile", '--encoding=UTF8') `
  -Credential $credential -LoadUserProfile -Wait -PassThru `
  -RedirectStandardOutput 'D:\DevTools\MuMain\PostgreSQL\initdb.stdout.log' `
  -RedirectStandardError 'D:\DevTools\MuMain\PostgreSQL\initdb.stderr.log'

# initdb tightens permissions on the password file; grant delete access before cleanup.
icacls.exe $passwordFile /grant 'BUILTIN\Administrators:F'
Remove-Item -LiteralPath $passwordFile -Force
if ($process.ExitCode -ne 0) { throw 'initdb failed; inspect the logs on D:.' }
```

`initdb` on this machine selected the Chinese Windows locale and warned that it
had no text-search configuration for it; it successfully used the `simple`
configuration. It also created `trust` authentication rules. Replace active
`trust` rules in `pg_hba.conf` with `scram-sha-256` before using the server, then
start it and reload the settings:

```powershell
$hbaPath = Join-Path $data 'pg_hba.conf'
$lines = [System.IO.File]::ReadAllLines($hbaPath)
$lines = $lines | ForEach-Object {
  if ($_ -match '^\s*(local|host)\s+' -and $_ -match '\strust\s*$') {
    $_ -replace '\s+trust\s*$', ' scram-sha-256'
  } else { $_ }
}
[System.IO.File]::WriteAllLines($hbaPath, $lines, [System.Text.UTF8Encoding]::new($false))

Start-Service postgresql-x64-18
& $pgCtl reload -D $data
& "$prefix\bin\pg_isready.exe" -h 127.0.0.1 -p 5432
```

Create the database named in `ConnectionSettings.xml`, then confirm password
authentication over TCP:

```powershell
$env:PGPASSWORD = 'admin'
& "$prefix\bin\createdb.exe" -h 127.0.0.1 -p 5432 -U postgres openmu
& "$prefix\bin\psql.exe" -h 127.0.0.1 -p 5432 -U postgres `
  -d openmu -c 'SELECT current_user, inet_server_addr(), inet_server_port()'
```

On this machine the service is `postgresql-x64-18`, set to automatic start,
and is now accepting connections on port 5432. OpenMU can create its roles and
schemas when it starts. If you change the database credentials from the local
defaults, update `ConnectionSettings.xml` or set the documented `DB_ADMIN_USER`
and `DB_ADMIN_PW` variables accordingly.

## Troubleshooting from this build

### NuGet restore reports NU1301 or an SSL authentication error

The first restore attempt could not reach `api.nuget.org` and reported
`NU1301`, `The SSL connection could not be established`, and `Authentication
failed`. This was a network-access problem, not a project or package
configuration problem. Retry restore from a shell that can reach NuGet, while
keeping `NUGET_PACKAGES` pointed at the D: cache. No credentials need to be
added to the project.

### A persistence source generator executable is missing

An error naming
`src/Persistence/SourceGenerator/bin/Debug/MUnique.OpenMU.Persistence.SourceGenerator.exe`
means the persistence pre-build target ran before the source generator had
finished building. Use the ordered commands above: explicitly build the
source-generator project, then build the solution.

### Packet description files disappear after a failed build

The Network Packets build target first runs `npx rimraf` over generated
`docs/Packets/C*.md` files, then recreates the descriptions with `xslt3`. A
failure between those steps can leave the generated files deleted. Fix the
reported `npx`/`xslt3` or network issue and rerun the solution build so the
target regenerates them. With the npm cache configured above, those tools are
cached under `D:\DevTools\MuMain\npm-cache`.

### Build completes with package security warnings

The successful build completed with 0 errors and 322 warnings. Among them were
NuGet vulnerability advisories for the existing versions of
`System.Security.Cryptography.Xml` 8.0.2, `OpenTelemetry.*` 1.10.0, and
`System.Linq.Dynamic.Core` 1.3.5. They did not block compilation; review and
update dependency versions separately rather than changing them as part of a
build-only task.

## Generated-file check

The build regenerates packet descriptions and other generated outputs. After a
successful build, run `git status --short` to check the result. In the recorded
build, the generated packet descriptions were restored successfully and the
working tree ended clean.
