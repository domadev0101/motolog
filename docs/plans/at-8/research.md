# Research: AT-8

## Issue

- ID and title: AT-8, "Foundation: Recorded data survives a restart"
- Date: 2026-12-22
- Branch and commit: `docs/plan-at-8`, `1b8ddb2`
- Waits for: AT-2 (Done; answered by ADR 0002). Blocks: AT-1, AT-11.

## Questions and answers

1. **Where must the data live?** On the server, which holds all data; the phone has a copy of the current state (`docs/adr/0002-work-without-coverage.md:27`, `:43`). The copy is not part of AT-8: the issue leaves working without coverage to another foundation (AT-9).
2. **What does ADR 0002 mean for the modules AT-8 stores data in?** The calculation is written once, in MotorcycleState, and the phone and the server run the same code (`docs/adr/0002-work-without-coverage.md:53`). MotorcycleState is one project without package or project references (`src/MotoLog.Modules.MotorcycleState/MotoLog.Modules.MotorcycleState.csproj:1-7`), so server-only storage code added to it would share a project with code that must also run in the browser. ADR 0002 does not require History to run in the browser: the history stays on the server (`:27`).
3. **What exists for storing data?** Nothing. A search of the repository, without build output, for database, file, JSON and browser storage terms found no match. No service of a module is registered (`src/MotoLog.Web/Program.cs:5-6`).
4. **Which packages are available?** Only test packages and one security pin (`Directory.Packages.props:10-19`); none stores data. A package that is not listed needs consent first (`CLAUDE.md`, Conventions).
5. **Which tests guard this place?** The architecture tests for AR1 to AR5 and AR7 to AR9 (`tests/MotoLog.ArchitectureTests/ModuleBoundaryRules.cs:26-194`, `ProjectReferenceRules.cs:52-104`). They check types and project references, not stored data: one module reading the stored data of another through a path, a table name or a query would not be seen.
6. **Can the acceptance criteria be tested with today's test projects?** Not directly. There are two test projects: Web components and architecture (`MotoLog.slnx:15-18`). No module has behavior tests, and no `InternalsVisibleTo` exists, while types outside `Contracts` must not be public (`ModuleBoundaryRules.cs:133-142`).
7. **Is there a place that shows a failed save?** No. The error page has one general sentence (`src/MotoLog.Web/Components/Pages/Error.razor:7`) and no error boundary exists. Screens for items and visits belong to AT-1.
8. **Is stored data kept out of the repository today?** Not by itself. `.gitignore` covers local settings and secrets (`.gitignore:24-32`) but has no entry for database or data files, and no setting names a data location (`src/MotoLog.Web/appsettings.json:1-9`).

## What exists

- MotorcycleState: `Contracts/ModuleMarker.cs:7` (public) and `ModuleInternals.cs:6` (internal), no features.
- History: `Contracts/ModuleMarker.cs:7` and `ModuleInternals.cs:6`, no features; it references MotorcycleState (`MotoLog.Modules.History.csproj:8`).
- Web references all four modules (`src/MotoLog.Web/MotoLog.Web.csproj:8-11`) and uses Interactive Server for all pages (`src/MotoLog.Web/Components/App.razor:9`, `:13`).
- Allowed dependencies in code: `tests/MotoLog.ArchitectureTests/ModuleTable.cs:18-26`.
- Component tests: only the sample counter (`tests/MotoLog.Web.Tests/Components/CounterTests.cs:7-27`).
- CI: locked restore, Debug build with warnings as errors, all tests of the solution (`.github/workflows/ci.yml:30-37`).

## Constraints

- **ADR 0002 §7, §8:** the server holds all data; MotorcycleState code must also be able to run in the browser.
- **Expert decision, 2026-12-22 (this research):** AT-3 is not decided before the AT-8 plan. The plan must not close the way to option 1 of AT-3: the visit and the due point data are saved together, or neither is.
- **AR1, AR4** (`docs/domain/model-rules.md:29`, `:32`): each module keeps its own concepts and data; others use only its contract. This holds together with the decision above.
- **AR2, AR7** (`model-rules.md:30`, `:35`; table `:45-51`): MotorcycleState depends on no module; History may depend on MotorcycleState, never the reverse.
- **AR7 test** (`ProjectReferenceRules.cs:53-69`): every project under `src` must be Web or a row of the table. A separate storage project there would fail until the expert changes section 4.
- **AR8** (`model-rules.md:36`): Web sees only contracts, so anything Web must call to set up storage has to be in a contract.
- **Aggregates** (`model-rules.md:74-85`, `:106-114`): Motorcycle and Visit are each held together as a whole; History refers to items by identifier only.
- **C170** (`docs/domain/corpus.md:176`): a lost visit correction is dangerous and must not be lost silently.
- **CLAUDE.md, Conventions:** package versions only in `Directory.Packages.props`; lock files updated and committed after an intentional package change.
- **CLAUDE.md, Rules:** no real data or secrets in the repository; rules and tests are not weakened; CI configuration belongs to the maintainer; structural changes need approval.
- **CLAUDE.md:3** names only Interactive Server, which ADR 0002 says is not enough (`:52`). Whether and when to update that line is for the maintainer.
- **AT-11** later needs an automatic backup, a trial restore, and removal of all trial data in one step, for both modules.

## Assumptions

- One running server process and one user write the data. Rests on C190 and ADR 0002 §3; check with the expert when AT-11 settles hosting.
- "Restart" means stopping and starting the app on the same machine with its disk kept; moving or losing the server belongs to AT-11. Rests on the AT-8 scope; check when the plan is accepted.
- Only MotorcycleState and History store data in this issue. Rests on the "Modules" section of AT-8.

## To check

Nothing about external packages was checked; the repository has no evidence for it.

- For each storage package considered: does its current version support .NET 10, what is its licence, and which transitive packages and known vulnerabilities does it bring (a vulnerability warning other than NU1900 fails the build, `Directory.Build.props:14-16`)?
- Does it need native files, and do they work on the development machine, in CI (`ubuntu-latest`) and on the expert's server?
- Can a project that references it still be used by code running in the browser?
- Can two modules, each with its own data, save in one all-or-nothing operation with it (AT-3, option 1) without one module reading the other's data?
- Does it generate types, and in which namespace and with what visibility (AR1 and AR4 tests)?
- Can the data be copied safely while the app is running (AT-11)?

## Questions for the expert

Open; the plan will propose an answer to each, and the expert decides.

1. What is the "sample record" in the first acceptance criterion? No domain type exists yet, and items and visits get their screens in AT-1.
2. Where is a failed save visible in AT-8, when the screens for items and visits are outside this issue?
