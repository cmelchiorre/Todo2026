# Todo2026

Windows desktop application (WPF, .NET 10) that keeps an ITEM connected to the rest of your work: files, folders, web pages and Outlook emails are attached as LINKs by drag and drop and open with one click.

## Prerequisites

Install the .NET 10 SDK (system-wide, needs a UAC approval):

```
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget --silent --accept-package-agreements --accept-source-agreements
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

## Smoke test

```
scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All
```

Copies the published output into a temp sandbox and drives the real window with UI Automation. `-Scenario` takes a named scenario or `All`.

## Where things live

- Settings are stored in `%APPDATA%\Todo2026\settings.yaml`. They hold only the Data Path.
- The default Data Path is the `Data` folder next to `Todo2026.exe`. Put the application in a folder you can write to, not under `Program Files`.
