# MotoLog

A motorcycle service log. Blazor Web App on .NET 10, Interactive Server render mode.

## Layout

- `src/MotoLog.Web`: the Blazor Web App (UI components live under `Components/`).
- `tests/MotoLog.Web.Tests`: component tests (xUnit v3 + bUnit).
- `tests/MotoLog.Modules.Tests`: the Coder's tests of the modules (xUnit v3 + EF Core with SQLite).
- `tests/MotoLog.ArchitectureTests`: architecture rules (xUnit v3 + ArchUnitNET).
- `tests/MotoLog.AcceptanceTests`: the Tester's acceptance tests, through the module contracts, the pages and the running app (xUnit v3, bUnit, Playwright).
- `src/MotoLog.Modules.{MotorcycleState,DocumentIntake,History,Reminders}`: the domain modules. MotorcycleState and History store their data in `Storage/` (EF Core with SQLite); DocumentIntake and Reminders are still skeletons.

## Commands

The SDK is pinned in `global.json` (10.0.1xx feature band). Tests run on Microsoft Testing Platform (`"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`), so `dotnet test` takes `--solution` / `--project` flags, not a positional path.

```bash
dotnet restore MotoLog.slnx --locked-mode
dotnet build MotoLog.slnx --no-restore -warnaserror
dotnet test --solution MotoLog.slnx --no-build
```

On a machine without a browser, such as the server, add `--filter-not-trait "Category=Browser"` to the last command and report the result as "without browser tests". CI runs all tests.

Single project:

```bash
dotnet build tests/MotoLog.Web.Tests/MotoLog.Web.Tests.csproj
dotnet test --project tests/MotoLog.Web.Tests/MotoLog.Web.Tests.csproj
```

Debug is the only configuration used so far. ArchUnitNET analyses the Debug build; do not add a Release build until deployment.

In a sandbox where `dotnet test` cannot create its IPC socket, run the test executable directly after building, for example `dotnet artifacts/bin/MotoLog.Web.Tests/debug/MotoLog.Web.Tests.dll`.

## Conventions

- Everything in the repo is English: names, code, comments, docs, commit messages.
- Nullable reference types on, warnings are errors (`Directory.Build.props`). Do not suppress warnings to get green.
- Package versions live only in `Directory.Packages.props` (central package management). Project files reference packages without versions.
- NuGet lock files (`packages.lock.json`) are committed. CI restores in locked mode. After an intentional package change run `dotnet restore` (without `--locked-mode`) and commit the updated lock files.
- Do not add a NuGet package that is not already listed in `Directory.Packages.props` without asking first.
- Namespace equals folder. Blazor components live only under `MotoLog.Web.Components`.
- Component tests derive from `BunitContext` (bUnit 2.x), not `TestContext`.
- xUnit v3 does not add an implicit `using Xunit;`; add it per file.

## Architecture rules

Rules live in `tests/MotoLog.ArchitectureTests`. `ArchitectureFixture` loads the production assemblies once; add new assemblies there when new projects appear.

Keep every rule positive on the current code (it must match real types) so it cannot pass vacuously.

## Module rules

The rules AR1 to AR9 and invariants INV1 to INV11 are in [docs/domain/model-rules.md](docs/domain/model-rules.md); do not copy them here. Tests for AR1 to AR5 and AR7 to AR9 are in `tests/MotoLog.ArchitectureTests` (`ModuleBoundaryRules`, `ProjectReferenceRules`, `ModuleLoadingRules`); AR6 and the invariants are written together with the feature.

- Allowed dependencies (section 4): DocumentIntake -> MotorcycleState, History; History -> MotorcycleState; Reminders -> MotorcycleState, History; Web -> all four, contracts only. MotorcycleState depends on nothing. Everything else is forbidden.
- The one table is `ModuleTable.cs`; forbidden directions are computed from it. A new module needs a table row, a project reference only where the table allows it, and a line in `ArchitectureFixture`; add the dependency to section 4 first (the expert decides).
- Neither the rules nor their tests are changed to make a build pass; a rule that looks wrong is a question for the expert.
- AR3 does not use `Slices()`: its pattern never joins a module's root namespace and its `Contracts` namespace, so a real cycle stayed unseen. It is checked on the module graph built from type dependencies.
- Sandbox: add `-m:1` to `dotnet restore`, `build` and `test` (parallel MSBuild nodes fail there without a message). After changing a `ProjectReference`, run `dotnet restore <project> --force-evaluate` for every project; plain restore leaves stale lock files.

## Rules for working in this repo

- No secrets, no personal data, no real vehicle data anywhere in the repo. Use obviously fake sample data.
- Do not commit or push; the maintainer commits.
- Create and change files with the editor tools, not with scripts run through the shell.
- The only exception: `dotnet-ef` may generate migration files, and only those. The diff is reviewed before the commit.
- Do not write or edit CI configuration (`.github/`); the maintainer owns it, because CI is the gate that checks the work.
- Acceptance and architecture tests (`tests/*.AcceptanceTests`, `tests/*.ArchitectureTests`) are written before the code and are read-only for whoever writes the code. If one looks wrong, stop and ask.
- Never change, skip or weaken a test or an architecture rule to make the build green. If a rule looks wrong, stop and ask.
- Before a larger change (several files, a new project, or a structural change such as DI registrations or module boundaries), show the plan and the list of files and wait for approval.
