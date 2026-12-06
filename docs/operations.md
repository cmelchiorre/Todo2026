# Build, install and operate Todo2026

Operational notes for building, publishing, installing and running Todo2026. For the project overview, see the [README](../README.md).

## Prerequisites

Install the .NET 10 SDK (system-wide, needs a UAC approval):

```
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget --silent --accept-package-agreements --accept-source-agreements
```

## Run from source

```
.\run              # Debug build
.\run release      # Release build
```

## Build and test

```
scripts/verify.ps1
```

Runs `dotnet build Todo2026.slnx` and the full test suite. Prints `VERIFY PASSED` on success. Warnings are errors.

## Publish

```
scripts/publish.ps1
```

Produces a self-contained `Todo2026.exe` in `artifacts/publish/win-x64`.

## Install

```
install D:\Apps                      # data in D:\Apps\Todo2026\Data
install D:\Apps E:\Todo              # data in E:\Todo
```

`install.cmd` is the short form of `scripts/install.ps1 -Folder <folder> [-DataFolder <folder>]`. It publishes the current sources and copies the result into `<folder>\Todo2026`. Run it again with the same folder to update: program files are overwritten, data is never moved or deleted.

## Smoke test

```
scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All
```

Copies the published output into a temp sandbox and drives the real window with UI Automation. `-Scenario` takes a named scenario or `All`.

## Where things live

- Settings are stored in `%APPDATA%\Todo2026\settings.yaml`. They hold only the Data Path.
- The default Data Path is the `Data` folder next to `Todo2026.exe`. Put the application in a folder you can write to, not under `Program Files`.

## If the Data Path is unavailable

When the folder that holds your data cannot be used, Todo2026 shows a "Data Path unavailable" notice that names the folder and the cause. It then opens on the SETTINGS PAGE, which shows the cause and how to recover. The BACKLOG and ARCHIVE entries stay disabled until the data can be read. Nothing is created, changed or deleted on the way.

To recover, do one of these, then restart Todo2026:

- Reconnect the drive, or restore the folder.
- Or set `dataPath` in `%APPDATA%\Todo2026\settings.yaml` to another folder you can write to, for example `dataPath: 'D:\Todo2026\Data'`.

The Data Path can also be changed from the SETTINGS PAGE.

## Where to put Todo2026

Put the application in a folder you can write to. The default Data Path is the `Data` folder next to `Todo2026.exe`, so the application folder must be writable. Avoid cloud-synced folders for the Data Path: sync clients can lock the data file while Todo2026 is running.
