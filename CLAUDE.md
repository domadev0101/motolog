# MotoLog

A motorcycle service log. Blazor Web App on .NET 10, Interactive Server render mode.

## Layout

- `src/MotoLog.Web`: the Blazor Web App (UI components live under `Components/`).
- `tests/MotoLog.Web.Tests`: component tests (xUnit v3 + bUnit).
- `tests/MotoLog.ArchitectureTests`: architecture rules (xUnit v3 + ArchUnitNET).
- Domain modules do not exist yet; they come after the domain model is designed.

## Commands

The SDK is pinned in `global.json` (10.0.1xx feature band). Tests run on Microsoft Testing Platform (`"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`), so `dotnet test` takes `--solution` / `--project` flags, not a positional path.

```bash
dotnet restore MotoLog.slnx --locked-mode
dotnet build MotoLog.slnx --no-restore -warnaserror
dotnet test --solution MotoLog.slnx --no-build
```

Single project:

```bash
dotnet build tests/MotoLog.Web.Tests/MotoLog.Web.Tests.csproj
dotnet test --project tests/MotoLog.Web.Tests/MotoLog.Web.Tests.csproj
```

Debug is the only configuration used so far. ArchUnitNET analyses the Debug build; do not add a Release build until deployment.

In a sandbox where `dotnet test` cannot create its IPC socket, run the test executable directly after building, for example `dotnet tests/MotoLog.Web.Tests/bin/Debug/net10.0/MotoLog.Web.Tests.dll`.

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

When domain modules arrive, extend the rules next to `WebStructureRules`:

- slice rules over the module namespaces (for example `Modules.(*)`) that forbid cycles;
- rules that a module may depend on another module only through its contract namespace.

Keep every rule positive on the current code (it must match real types) so it cannot pass vacuously.

## Rules for working in this repo

- No secrets, no personal data, no real vehicle data anywhere in the repo. Use obviously fake sample data.
- Do not commit or push; the maintainer commits.
- Create and change files with the editor tools, not with scripts run through the shell.
- Do not write or edit CI configuration (`.github/`); the maintainer owns it, because CI is the gate that checks the work.
- Never change, skip or weaken a test or an architecture rule to make the build green. If a rule looks wrong, stop and ask.
- Before a larger change (several files, a new project, or a structural change such as DI registrations or module boundaries), show the plan and the list of files and wait for approval.
