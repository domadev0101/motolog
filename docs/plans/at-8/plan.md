# Plan: AT-8, Foundation: Recorded data survives a restart

Status: Accepted, 2026-12-24 (changed after the test plan; first accepted 2026-12-22 after review rounds 1 and 2)

- Research: [research.md](research.md). Review: [review.md](review.md). Tests: [test-plan.md](test-plan.md)
- Decision records: [ADR 0001](../../adr/0001-model-boundaries.md), [ADR 0002](../../adr/0002-work-without-coverage.md)
- Model rules: [model-rules.md](../../domain/model-rules.md)

## Outcome

A fake item (MotorcycleState) and a fake visit with jobs (History) are read back unchanged after the app restarts. A failed save, or data that cannot be opened, is visible on a trial page. The data is in one SQLite file outside the repository.

## Decisions

| Choice | Chosen option | Why | Decided by |
| --- | --- | --- | --- |
| Way of storing data | SQLite with EF Core | One person uses the app; storage tests run without Docker. The packages needed are accepted. | expert |
| Place of the storage code | Inside each module, in a hidden `Storage` folder, with an architecture test that keeps EF Core out of the rest of the module | No change to the accepted module rules | expert |
| Sample record | A small real item; a small real visit with at least one job; fake values; no field that is not needed here | Proves storage on data AT-1 needs | expert |
| Where a failed save is visible | A trial page, in Development only, removed in AT-1 | The expert can see the failure and check the restart herself | expert |
| Data cannot be opened at start, or read later | The app starts and keeps running; the page says so, with the reason, and shows no lists and no save button | Missing access must not look like an empty database | expert |
| Item saved, visit not | Two separate messages; the item stays | Saving both together belongs to AT-3 | expert |
| AT-3 | Not decided here. Contracts pass no transaction now. The trial proves only what the database can do; saving both modules together while keeping AR4 stays unproven until AT-3 | Nothing is built before the decision that needs it | expert |
| Order of issues | AT-8, then AT-9, then AT-1 | The browser trial comes before more tables | expert |
| Creating migrations | `dotnet-ef` may generate migration files, and only those; the result is reviewed in the diff before the commit; the exception goes into `CLAUDE.md` in phase 2, which needs it first | Writing migrations by hand makes a mismatch between code and tables easier | expert |
| Tests | D1 to D9 of the [test plan](test-plan.md#sources): who writes which test, where, and what runs in CI | The tests exist before the code, and the Coder cannot change them | expert |
| Package references of the modules | The Coder adds them to MotorcycleState and History already in phase 1; no module type uses them yet | The Tester's empty contracts build in phases 2 and 3, also with `IServiceCollection` | expert |
| Database file | One file; own tables, table prefix and migration history table per module; connection pooling off | One file allows one shared transaction; own tables keep AR4; without pooling a file problem shows at once | plan |
| Fields | Item: identifier, name. Visit: identifier, date, odometer reading, jobs. Job: item identifier, kind (replacement or check) | The smallest set for the expert's choice; R4 needs one or more jobs | plan |
| Results | Each module has its own result types in `Contracts`: saved or not saved, read or not read, ready or not ready, with a reason; a visit without a job is refused, also with a reason | Web can show a failure without knowing EF Core (AR8) | plan |
| Data location | Setting `Storage:DataDirectory`; default: a `MotoLog` folder in the user's local application data; a folder inside the repository is refused | Outside the repository without any setup | plan |

Type names below are proposals; behaviour and placement are binding. Test names are binding.

## Phases

"Full check" means, in this order, all with exit code 0: `dotnet restore MotoLog.slnx --locked-mode`, `dotnet build MotoLog.slnx --no-restore -warnaserror`, `dotnet test --solution MotoLog.slnx --no-build`. The whole check runs in CI. On the server it leaves out the browser tests of phase 4 and is then reported as "without browser tests", never as a full pass. In the Claude Code sandbox add `-m:1` to each, or run the built test file directly: `dotnet artifacts/bin/<test project>/debug/<test project>.dll`. All build output is in `artifacts/` (`Directory.Build.props`), not in the project folders.

**When packages change:** the maintainer runs the restore that updates the lock files (`CLAUDE.md`), outside the sandbox, because the locked test folders are read-only for shell commands. Whoever changed the packages stops and waits for it before building.

**Tests:** the Tester writes the gate tests of phases 2 to 4 in `tests/MotoLog.AcceptanceTests` and `tests/MotoLog.ArchitectureTests`; both folders are locked for the Coder. What each test must catch, and how it is seen red before the code, is in the [test plan](test-plan.md#tests). "Second proof" in a gate is a temporary violation the Coder makes in his own files, never in the tests, and undoes; the failure text goes in the pull request. The [checks of the diff](test-plan.md#to-check-in-the-diff) are part of every gate.

**Pull request:** one for the issue. The maintainer opens it as a draft after the commit of phase 1, because CI runs only on pull requests and on `main` (`.github/workflows/ci.yml:3-6`). Phase 1 is one push. Phases 2, 3 and 4 have two pushes each: first the red tests with the empty contracts they need (the build passes, CI is red only because of the new tests); then, after that run has finished, the code. A newer push cancels a running check (`ci.yml:11-13`). The next phase starts only when CI is green on the last one. It is merged after the expert's look in phase 4. If it is squashed, the way back after the merge is the whole issue, not one phase.

### Phase 1. Two sets of tables can be saved together or not at all

Files:
- `Directory.Packages.props`: add `Microsoft.EntityFrameworkCore.Sqlite` and `Microsoft.EntityFrameworkCore.Design`. Exact versions: to check (newest stable 10.0.x that works with the pinned SDK).
- `.config/dotnet-tools.json` (new): local tool `dotnet-ef`, same version as EF Core; to check.
- `src/MotoLog.Modules.MotorcycleState/MotoLog.Modules.MotorcycleState.csproj` and `src/MotoLog.Modules.History/MotoLog.Modules.History.csproj`: references to both packages (Design is for development only and must not flow to other projects). No module type uses them yet.
- `tests/MotoLog.Modules.Tests/MotoLog.Modules.Tests.csproj` (new): xUnit v3 test project of the Coder; references both packages, so the vulnerability check sees both. It references no module before phase 3.
- `tests/MotoLog.Modules.Tests/SharedSaveTrialTests.cs` (new): the trial, by the Coder, with two contexts that exist only in the tests.
- `MotoLog.slnx`: add the test project. `CLAUDE.md`, Layout: one line for it.
- Lock files that restore creates or changes: of both modules, of the new test project, and of the projects that reference the modules, also in the locked test folders.

Steps:
1. For both packages, the tool and everything they bring in, write the exact version, licence and known vulnerabilities in the pull request. Stop and ask the expert if a licence is not permissive or a vulnerability has no fixed version.
2. Add the packages, the references in both modules and the test project; the maintainer runs the restore (see "When packages change").
3. Write the trial: two contexts with different tables, one temporary SQLite file, one connection and one transaction opened outside both contexts. Test a commit, and a failure of the second save. The assertions do not name the trial contexts or their tables directly, so that phase 3 can keep them.

Gate:
- Seen red first: let each context use its own transaction; `BothSaves_WhenSecondFails_StoreNothing` fails because the first record stays. Restore the shared transaction; it passes, and so does `BothSaves_WhenCommitted_StoreBoth`.
- `dotnet list MotoLog.slnx package --vulnerable --include-transitive` lists no vulnerable package. The command does not see the tool: its version is checked separately on nuget.org and in the GitHub advisories, with the result in the pull request.
- With the new references in both modules, the whole solution builds and all architecture tests pass, without any change to the tests.
- Full check passes here and in CI, which also proves the native SQLite files work on `ubuntu-latest`.
- If the shared save cannot work: stop, build nothing further, return to the expert with the result.

Way back: revert the commit, which also removes the package references from both modules. Nothing is lost; no module type uses the packages yet.

### Phase 2. An item survives a restart

Files, by the Tester, before the code:
- `src/MotoLog.Modules.MotorcycleState/Contracts/`, empty (names and types, no behaviour): `IItemList` (add an item, list the items), the item view, the result types, and the registration and start-up entry that Web calls.
- `tests/MotoLog.AcceptanceTests/` (new project), with `ItemStorageTests.cs` and `ItemStartupTests.cs`, and its lock file; `MotoLog.slnx`: add the project.
- `tests/MotoLog.ArchitectureTests/StorageRules.cs` (new): the guard.

Files, by the Coder:
- `CLAUDE.md`: in Layout, one line for the new test project; in Rules for working in this repo, the exception for `dotnet-ef`, next to the rule about editor tools.
- `src/MotoLog.Modules.MotorcycleState/`: the behaviour behind the contracts; `Item.cs`, internal, no EF Core; `Storage/`, with the internal context, mapping, `IItemList` implementation, registration and first migration. The project file does not change: the package references are there since phase 1, and no internals are visible to tests in this phase.

Steps:
1. Tester: the empty contracts, the guard and the red tests of this phase; the guard covers the module types outside `Storage` and the Web types. How the chosen EF Core version stores the migration lock: to check here.
2. Coder, from here on: add the item and its storage, and fill in the contracts. The contract shows no EF Core type. The guard is not changed, only made to pass.
3. Write the exception in `CLAUDE.md`, then create the first migration with `dotnet-ef`; whether it finds the build output in `artifacts/` without extra options: to check here. With the editor, make the generated classes internal (AR4) and give them file-scoped namespaces (`.editorconfig` makes this a build error).
4. Start-up creates or updates the module's own tables and checks that the file can be written. It has a time limit of 10 seconds per module. Any failure gives "not ready" with a reason and a log entry; the file is never deleted or replaced.
5. A storage error during a save becomes "not saved" with a reason and is logged; it is never reported as saved. A storage error while reading the list becomes "not read" with a reason and is logged; it is never returned as an empty list.

Gate:
- `EfCore_IsUsedOnlyInStorage` and `Storage_UsesEfCore` pass. Second proof: a field of the EF Core context type in `Item.cs`, outside `Storage`; the first test fails and names that type.
- `Item_SavedThenReopened_IsUnchanged` passes.
- `Item_WhenFileIsReadOnly_IsNotSaved` passes. If the next save does not work after write permission is restored (Q1), use an SQLite journal mode without the `-wal` and `-shm` files.
- `Item_WhenFileIsDamagedAfterStart_IsNotRead` passes. Second proof: return an empty list on a read error.
- `Startup_WhenFileIsReadOnly_IsNotReady`, `Startup_WhenFileIsNotADatabase_IsNotReady` and `Startup_WhenMigrationLockIsLeft_IsNotReady` (Q2) pass for MotorcycleState.
- The diff is reviewed before the commit: `dotnet-ef` created or changed only migration files in the module's `Storage` folder, and they create only the module's own tables.
- All AR tests pass without any change to them. Full check passes.

Way back: revert both commits, the code and the red tests. The app does not use the storage yet; only temporary test files are lost.

### Phase 3. A visit with its jobs survives a restart, and each module uses only its own tables

Files, by the Tester, before the code:
- `src/MotoLog.Modules.History/Contracts/`, empty: `IVisits` (record a visit, list the visits), the views, the job kind, the result types, the registration and start-up entry.
- `tests/MotoLog.AcceptanceTests/`: `VisitStorageTests.cs`, the start-up tests for History, `StoredDataOwnershipTests.cs` (new).
- `tests/MotoLog.ArchitectureTests/StorageRules.cs`: `Storage_UsesEfCore` also covers History.

Files, by the Coder:
- `src/MotoLog.Modules.History/`: `Storage/` as in phase 2; `Visit.cs` and `Job.cs`, internal, no EF Core; the behaviour behind the contracts.
- Project files of MotorcycleState and History: internals visible to `MotoLog.Modules.Tests`, only for the shared save trial and for the test that compares the connection settings of both modules. The package references are there since phase 1.
- `tests/MotoLog.Modules.Tests/`: the project references both modules, and its lock file changes; `SharedSaveTrialTests.cs` uses their real storage instead of the trial contexts. `StorageSettingsTests.cs` (new): both modules open the shared file with the same settings.

Steps:
1. Tester: the empty contracts, the extended guard and the red tests of this phase.
2. Coder, from here on: add the visit and its jobs. A visit without a job is refused, with a reason (R4).
3. Store the visit and its jobs as one whole. The item is only an identifier: no database relation to a MotorcycleState table. Start-up, failed saves and failed reads behave as in phase 2.
4. Create the migration as in phase 2, with the same review of the diff before the commit.
5. Move the shared save trial to the real storage of both modules. Only the contexts are replaced: the names and all assertions of both tests stay as after phase 1; any other change: stop and ask the expert. The trial uses internals of the modules, so it says nothing about AR4 in production; a comment in the test says so and is the only addition.

Gate:
- `Visit_SavedThenReopened_IsUnchanged` and `Visit_WithoutJob_IsRefused` pass.
- `Visit_WhenSecondJobFails_StoresNothing` passes. Second proof: save the visit and the jobs separately; the visit stays.
- `Visit_WhenFileIsReadOnly_IsNotSaved` passes, and `Visit_WhenFileIsDamagedAfterStart_IsNotRead`, with the second proof as in phase 2.
- `Startup_WhenFileIsReadOnly_IsNotReady`, `Startup_WhenFileIsNotADatabase_IsNotReady` and `Startup_WhenMigrationLockIsLeft_IsNotReady` pass for History.
- `Module_MapsOnlyItsOwnTables` and `Module_WorksWithOnlyItsOwnTables` pass for each module. Second proof: map a History type to a MotorcycleState table, and the first fails and names it; read a MotorcycleState table in a History operation, and the second fails because the table is missing.
- `Storage_UsesEfCore` passes for both modules.
- `Startup_OfHistory_KeepsJournalModeDelete` passes, on an empty file and on a file created by MotorcycleState.
- `BothSaves_WhenCommitted_StoreBoth` and `BothSaves_WhenSecondFails_StoreNothing` pass on the real storage of both modules. The diff of the migration is reviewed. Full check passes.

Way back: revert both commits. The item storage from phase 2 stays and works.

### Phase 4. The expert can save, restart and see the same data, or see what failed

Files, by the Tester, before the code:
- `Directory.Packages.props`: add `Microsoft.Playwright`. Exact version: to check; version, licence and known vulnerabilities are shown to the expert before it is added.
- `tests/MotoLog.AcceptanceTests/`: `StorageCheckTests.cs`, `StorageLocationTests.cs` and the browser tests (new). Lock files that restore changes.

File, by the maintainer, together with the red tests: `.github/workflows/ci.yml`, a step that installs the browser ([test plan](test-plan.md#what-must-run-in-ci)).

Files, by the Coder:
- `src/MotoLog.Web/Program.cs`: register both modules, run their start-up one after the other through the contracts, pass the database path.
- `src/MotoLog.Web/StorageLocation.cs` (new): turns `Storage:DataDirectory` or the default into a full path; "not ready" when no folder is found or it lies inside the repository, and no file is created then.
- `src/MotoLog.Web/Components/Pages/StorageCheck.razor` (new): the trial page, address `/dev/storage-check`.
- `.gitignore`: `*.db`, `*.db-wal`, `*.db-shm`, as a second line of protection.

Steps:
1. Tester: the red tests of this phase. The browser tests can be seen red only in CI. The browser installation command and the option that leaves out the browser tests on the server: to check here.
2. Coder, from here on: settle the data location, register the modules, keep the result of the start-up for the page.
3. Build the page: the full path of the database file; one button saves a fake item and then a fake visit for it; one message for each, "saved" or "not saved" with the reason; two lists read from the database after every save.
4. If the item is not saved, the visit is not tried and the page says so. If only the visit fails, the item stays in the list.
5. If the location or a module is not ready, the page shows only "The data cannot be opened" and the reason: no lists, no button. If either list is not read later, it shows the same instead of both lists and the button; the messages about the last save stay.
6. Outside Development the page answers "not found" and offers no save. The page says "Trial page, removed in AT-1".

Gate, automatic:
- Page with fake contracts: `StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord` passes (second proof: the page always shows "saved"), `StorageCheck_WhenListIsNotRead_ShowsCannotBeOpenedAndNoLists` passes (second proof: the page shows an empty list), and so do `StorageCheck_WhenOnlyVisitFails_ShowsItemSavedAndVisitNotSaved` and `StorageCheck_WhenNotReady_ShowsNoListsAndNoButton`.
- Running app, without a browser: `StorageCheck_OutsideDevelopment_IsNotFound`, `DefaultLocation_IsOutsideTheRepository` and `Location_InsideTheRepository_IsRefused` pass.
- Running app in a browser, in CI: `SavedRecords_AfterRestart_AreShownUnchanged`, `Save_WhenFileIsLocked_ShowsNotSavedAndKeepsLists` and `Restart_WhenFileIsLocked_CannotBeOpenedUntilUnlocked` pass; none is skipped.
- Full check passes on the server without browser tests, and in CI as a whole.

Gate, one look by hand, by the expert, from another computer, after CI is green:
1. On the server, in the repository folder: `dotnet run --project src/MotoLog.Web --launch-profile http`. This profile sets Development and listens only on `localhost:5080`.
2. On her computer: `ssh -L 5080:localhost:5080 <user>@<server>`; leave the window open. If port 5080 is taken there, use `-L 5090:localhost:5080` and port 5090 in the browser. Real names and addresses are never written in the repository or in Linear.
3. In her browser: `http://localhost:5080/dev/storage-check`. Expected: she says that the messages, the reasons and the path are understandable. There is no scenario to click through.

Way back: revert both commits; the maintainer removes the browser step from `ci.yml`; delete the data folder. Only fake data is lost.

## Acceptance criteria

| Criterion | Phase | Check |
| --- | --- | --- |
| Given a sample record was saved, when the app is stopped and started again, then the record is read back unchanged. | 2, 3, 4 | `Item_SavedThenReopened_IsUnchanged`, `Visit_SavedThenReopened_IsUnchanged`, `SavedRecords_AfterRestart_AreShownUnchanged` |
| Given a save fails, when the app reports the result, then the failure is visible and the record is not shown as saved. | 2, 3, 4 | `Item_WhenFileIsReadOnly_IsNotSaved`, `Visit_WhenFileIsReadOnly_IsNotSaved`, `Visit_WhenSecondJobFails_StoresNothing`, `StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord`, `StorageCheck_WhenOnlyVisitFails_ShowsItemSavedAndVisitNotSaved`, `Save_WhenFileIsLocked_ShowsNotSavedAndKeepsLists` |
| Each module reads and writes only its own data; no module reads the stored data of another one (AR4). | 3 | `Module_MapsOnlyItsOwnTables`, `Module_WorksWithOnlyItsOwnTables`; the existing AR4 tests |
| The stored data is kept outside the files tracked by the repository. | 4 | `DefaultLocation_IsOutsideTheRepository`, `Location_InsideTheRepository_IsRefused`, `SavedRecords_AfterRestart_AreShownUnchanged` (the path on the page) |

## Rules and invariants touched

- **AR1, AR2, AR3, AR7:** item in MotorcycleState, visit in History, no shared type, no new dependency between modules, no new project under `src`. Guard: the tests of these rules.
- **AR4:** everything outside `Contracts` is internal, also migrations; own tables only. Guard: the AR4 tests and `StoredDataOwnershipTests`.
- **AR8, AR9:** Web uses contracts only; the trial page holds no domain rule. Guard: the AR8 and AR9 tests.
- **New guard:** EF Core only in `Storage`. It serves ADR 0002, section 8, and is not a new rule in `model-rules.md`. **Invariants:** none is implemented; they come with their features.

## Not doing

- Screens for items and visits, and removing the trial page: AT-1 (the removal is in its acceptance criteria).
- Place, cost, check result and notes of a visit; rules, readings and last times done of an item: the slices that need them.
- "Record jobs done", saving both modules together and passing a transaction through contracts: AT-3 and AT-12.
- Running MotorcycleState in the browser: AT-9. Storage for DocumentIntake and Reminders: the slices that need it.
- Hosting, HTTPS, backups, removing trial data in one step, and repairing a damaged database: AT-11. SQLite can keep recent changes in a second file, so copying only the main file may miss them.
- Changes to module rules, existing architecture tests or CI, except the browser step of phase 4, which the maintainer adds; replacing the `ModuleMarker` types.

## Risks

1. Saving both modules together may not be possible within AR4, although the database can do it. AT-8 does not show this; it shows up in AT-3. If even the database part fails, it shows up in phase 1: stop and ask the expert.
2. EF Core in MotorcycleState may get in the way in the browser. Storage then has to move to a separate project, with a change of the module rules by the expert. It shows up in AT-9, which therefore comes before AT-1 and its tables. The guard from phase 2 keeps the move small.
3. A package has an unsuitable licence or a vulnerability (phases 1 and 4), or EF Core tooling or generated code does not fit the build, for example a generated type outside the module's namespace breaks an AR1 test (phase 2). The code changes, never the test.
4. The trial page grows into the screens of AT-1. Shows up in phase 4; "Not doing" is the limit.

## Open questions

None. Done in Linear on 2026-12-22: AT-9 waits for AT-8, AT-1 waits for AT-9, and AT-1 has criteria for a failed save and for removing the trial page.

## Review log

| Finding | Changed or rejected | Where or why |
| --- | --- | --- |
| F1 | changed | Phase 3, step 4 and gate: `Visit_WhenSecondJobFails_StoresNothing`, seen red with separate saves |
| F2 | changed | Phase 4: a folder inside the repository is refused; the page shows the path; by hand, steps 3, 5 and 7 |
| F3 | changed, by the expert's decision | Decisions (AT-3), phase 3 step 6, risk 1: unproven until AT-3; no transaction through contracts now |
| F4, F5 | changed | F4: phase 1, the test project references Design and the tool is checked separately. F5: phase 3, gate, both ownership tests are seen red |
| F6 | changed | Question dropped: AT-1 has the criterion. The removal of the trial page is now in AT-1 too (checked in Linear) |
| F7 | changed | Decisions (start or read later, Results); phase 2, steps 5 and 7 and gate; phase 3, step 4 and gate; phase 4, step 4 and gate: both modules and the page, all seen red first |
| E1 | changed | Decisions; phase 2, step 4 and start-up tests; phase 4, step 4 and by hand, step 6 |
| E2 | changed | Phases, "Pull request": a draft after phase 1, one push per phase |
| E3 | changed | Decisions; phase 4, step 3 and `StorageCheck_WhenOnlyVisitFails_ShowsItemSavedAndVisitNotSaved` |
| Q1 | answered by a check | Phase 2, gate of `Item_WhenFileIsReadOnly_IsNotSaved`; phase 4, by hand, step 6 |
| Q2 | answered by a check | Phase 2, step 7 and `Startup_WhenMigrationLockIsLeft_IsNotReady`; phase 4 starts the modules one after the other |
| Test plan | changed, 2026-12-24 | Change after the test plan: all rows of its list "Changes needed in plan.md". The rows above keep the step numbers of 2026-12-22; the steps by hand in them are now the three browser tests of phase 4 |
