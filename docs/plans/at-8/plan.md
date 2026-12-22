# Plan: AT-8, Foundation: Recorded data survives a restart

Status: Proposed, 2026-12-22

- Research: [research.md](research.md)
- Decision records: [ADR 0001](../../adr/0001-model-boundaries.md), [ADR 0002](../../adr/0002-work-without-coverage.md)
- Model rules: [model-rules.md](../../domain/model-rules.md)

## Outcome

A fake item (MotorcycleState) and a fake visit with jobs (History) are read back unchanged after the app restarts, and a failed save is visible on a trial page. The data is in one SQLite file outside the repository.

## Decisions

| Choice | Chosen option | Why | Decided by |
| --- | --- | --- | --- |
| Way of storing data | SQLite with EF Core | One person uses the app; storage tests run without Docker. The packages needed are accepted. | expert |
| Place of the storage code | Inside each module, in a hidden `Storage` folder, with an architecture test that keeps EF Core out of the rest of the module | No change to the accepted module rules | expert |
| Sample record | A small real item; a small real visit with at least one job; fake values; no field that is not needed here | Proves storage on data AT-1 needs | expert |
| Where a failed save is visible | A trial page, in Development only, removed in AT-1 | The expert can see the failure and check the restart herself | expert |
| AT-3 | Not decided here; its option 1 (save together or not at all) stays possible | Expert decision recorded in the research | expert |
| Creating migrations | `dotnet-ef` may generate files from the command line, for migration files only; the result is reviewed in the diff before the commit; the exception is written in `CLAUDE.md` in phase 2, the first phase that needs it | An exception to the `CLAUDE.md` rule that files are created with the editor tools; writing migrations by hand makes a mismatch between code and tables easier | expert |
| Database file | One file for both modules; own tables, table prefix and migration history table per module | One file allows one shared transaction; own tables keep AR4 | plan |
| Shared save | Each module's storage can work on a connection and transaction given from outside, as `System.Data.Common` types | Neither module has to know the other's data or EF Core types | plan |
| Fields | Item: identifier, name. Visit: identifier, date, odometer reading, jobs. Job: item identifier, kind (replacement or check) | The smallest set for the expert's choice; R4 needs one or more jobs | plan |
| Result of a save | Each module has its own result type in `Contracts`: saved, or not saved with a reason | Web can show the failure without knowing EF Core (AR8) | plan |
| Data location | Setting `Storage:DataDirectory`; default: a `MotoLog` folder in the user's local application data | Outside the repository without any setup | plan |
| Connection pooling | Off | Each save opens the file again, so a real file problem shows at once; the cost is small for one user | plan |

Type names below are proposals; behaviour and placement are binding.

## Phases

In the Claude Code sandbox add `-m:1` to restore, build and test, or run the built test file directly (`CLAUDE.md`). "Full check" means, in this order, all with exit code 0:

```bash
dotnet restore MotoLog.slnx --locked-mode
dotnet build MotoLog.slnx --no-restore -warnaserror
dotnet test --solution MotoLog.slnx --no-build
```

### Phase 1. Two sets of tables can be saved together or not at all

Files:

- `Directory.Packages.props`: add `Microsoft.EntityFrameworkCore.Sqlite` and `Microsoft.EntityFrameworkCore.Design`. Exact versions: to check (newest stable 10.0.x that works with the pinned SDK).
- `.config/dotnet-tools.json` (new): local tool `dotnet-ef`, same version as EF Core; to check.
- `tests/MotoLog.Modules.Tests/MotoLog.Modules.Tests.csproj` (new): xUnit v3 test project; references the EF Core SQLite package.
- `tests/MotoLog.Modules.Tests/SharedSaveTrialTests.cs` (new): the trial, with two contexts that exist only in the tests.
- `MotoLog.slnx`: add the test project. `CLAUDE.md`, Layout: one line for it.
- `packages.lock.json` of the new project, and of every project that restore changes.

Steps:

1. For both packages, the tool and everything they bring in, write down the exact version, the licence and known vulnerabilities. Stop and ask the expert if a licence is not permissive or a vulnerability has no fixed version.
2. Add the packages and the test project; update the lock files as `CLAUDE.md` describes.
3. Write the trial: two contexts with different tables, one temporary SQLite file, one connection and one transaction opened outside both contexts.
4. Test that both sets are stored after a commit.
5. Test that nothing is stored in either set when the second save fails.

Gate:

- Seen red first: let each context use its own transaction; `BothSaves_WhenSecondFails_StoreNothing` fails because the first record stays. Restore the shared transaction; it passes.
- `BothSaves_WhenCommitted_StoreBoth` passes.
- `dotnet list MotoLog.slnx package --vulnerable --include-transitive` lists no vulnerable package.
- Full check passes here and in CI, which also proves the native SQLite files work on `ubuntu-latest`.
- If the shared save cannot work: stop, build nothing further, return to the expert with the result.

Way back: revert the commit. Nothing is lost; no module uses the packages yet.

### Phase 2. An item survives a restart

Files:

- `CLAUDE.md`, Rules for working in this repo: add the exception next to the rule about editor tools: `dotnet-ef` may generate migration files, and only those; the result is reviewed in the diff before the commit.
- `src/MotoLog.Modules.MotorcycleState/MotoLog.Modules.MotorcycleState.csproj`: package references (Design is for development only and must not flow to other projects); internals visible to `MotoLog.Modules.Tests`.
- `src/MotoLog.Modules.MotorcycleState/Contracts/`: `IItemList` (add an item, list the items), the item view, the save result, and the registration and start-up entry that Web calls.
- `src/MotoLog.Modules.MotorcycleState/Item.cs`: internal, no EF Core.
- `src/MotoLog.Modules.MotorcycleState/Storage/`: internal context, mapping, `IItemList` implementation, registration, first migration.
- `tests/MotoLog.ArchitectureTests/StorageRules.cs` (new): the guard.
- `tests/MotoLog.Modules.Tests/MotorcycleState/ItemStorageTests.cs` (new); the test project references the module.
- Lock files that restore changes, also in projects that reference the module.

Steps:

1. Write the guard: module types outside `MotoLog.Modules.<module>.Storage`, and Web types, do not depend on `Microsoft.EntityFrameworkCore` or `Microsoft.Data.Sqlite`. A second test asserts that the `Storage` types of MotorcycleState do depend on EF Core, so the guard cannot pass on nothing.
2. Add the item, its contract and its storage. The contract shows no EF Core type.
3. Write the exception in `CLAUDE.md`, then create the first migration with `dotnet-ef`. With the editor, make the generated classes internal (AR4) and give them file-scoped namespaces (`.editorconfig` makes this a build error).
4. Start-up creates or updates the module's own tables.
5. A storage error becomes "not saved" with a reason and is logged; it is never reported as saved.
6. Test on a temporary file: save, dispose everything, build everything again on the same file, read.
7. Test a real failure: remove write permission from the database file, then save.

Gate:

- Guard seen red on a real violation: temporarily add a field of the EF Core context type to `Item.cs`, outside `Storage`; `StorageRules` fails and names that type. Remove the field; it passes. Put the failure text in the pull request.
- `Item_SavedThenReopened_IsUnchanged` passes: same identifier and name.
- `Item_WhenFileIsReadOnly_IsNotSaved` passes: the result is "not saved" and the list does not contain the item. Run it as a normal user; root ignores the permission.
- The diff is reviewed before the commit: `dotnet-ef` created or changed only migration files in the module's `Storage` folder, and they create only the module's own tables.
- All AR tests pass without any change to them. Full check passes.

Way back: revert the commit. The app does not use the storage yet; only temporary test files are lost.

### Phase 3. A visit with its jobs survives a restart, and each module uses only its own tables

Files:

- `src/MotoLog.Modules.History/MotoLog.Modules.History.csproj`: as in phase 2.
- `src/MotoLog.Modules.History/Contracts/`: `IVisits` (record a visit, list the visits), the views, the job kind, the save result, the registration and start-up entry.
- `src/MotoLog.Modules.History/Visit.cs`, `Job.cs`: internal, no EF Core.
- `src/MotoLog.Modules.History/Storage/`: as in phase 2.
- `tests/MotoLog.Modules.Tests/History/VisitStorageTests.cs`, `tests/MotoLog.Modules.Tests/StoredDataOwnershipTests.cs` (new).
- `tests/MotoLog.Modules.Tests/SharedSaveTrialTests.cs`: use the real storage of both modules instead of the trial contexts.
- `tests/MotoLog.ArchitectureTests/StorageRules.cs`: the "does depend on EF Core" test also covers History.
- Lock files that restore changes.

Steps:

1. Add the visit and its jobs. A visit without a job is refused (R4).
2. Store the visit and its jobs as one whole. The item is only an identifier: no database relation to a MotorcycleState table.
3. Create the migration as in phase 2, with the same review of the diff before the commit.
4. Test the restart and the read-only file as in phase 2, with a visit of two jobs.
5. Test ownership in two ways: every table a module maps has its own prefix; and all contract operations of a module work on a file that holds only that module's tables.
6. Move the shared save trial to the real modules. It stays a test: no production code saves both together before AT-3 is answered.

Gate:

- `Visit_SavedThenReopened_IsUnchanged` passes: date, odometer reading and both jobs are equal.
- `Visit_WhenFileIsReadOnly_IsNotSaved` passes: no visit and no job is stored.
- Ownership seen red first: temporarily map one History type to a MotorcycleState table; `Module_UsesOnlyItsOwnTables` fails and names the table. Undo; it passes.
- `BothSaves_WhenSecondFails_StoreNothing` passes on the real modules, with no reference from MotorcycleState to History.
- Full check passes.

Way back: revert the commit. The item storage from phase 2 stays and works.

### Phase 4. The expert can save, restart and see the same data, or see that a save failed

Files:

- `src/MotoLog.Web/Program.cs`: register both modules and run their start-up through the contracts; pass the database path.
- `src/MotoLog.Web/StorageLocation.cs` (new): reads `Storage:DataDirectory` or uses the default; stops the start with a clear message if no folder can be found.
- `src/MotoLog.Web/Components/Pages/StorageCheck.razor` (new): the trial page, address `/dev/storage-check`.
- `tests/MotoLog.Web.Tests/Components/StorageCheckTests.cs`, `tests/MotoLog.Web.Tests/StorageLocationTests.cs` (new).
- `.gitignore`: `*.db`, `*.db-wal`, `*.db-shm`, as a second line of protection.

Steps:

1. Settle the data location and register the modules.
2. Build the page: one button saves a fake item and a fake visit for it; a message for each says "Saved" or "Not saved" with the reason; two lists show what is read from the database after every save, never what was only sent.
3. Outside Development the page answers "not found" and offers no save.
4. Write "Trial page, removed in AT-1" on the page.
5. Test the page with fake contracts: a success, a failure, and outside Development.

Gate, automatic:

- `StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord` passes. Seen red first: make the page always show "Saved".
- `StorageCheck_OutsideDevelopment_IsNotFound` and `DefaultLocation_IsOutsideTheRepository` pass. Full check passes.

Gate, by hand, by the expert, from another computer:

1. On the server, in the repository folder: `dotnet run --project src/MotoLog.Web --launch-profile http`. This profile sets Development and listens only on `localhost:5080`.
2. On her computer: `ssh -L 5080:localhost:5080 <user>@<server>`; leave the window open. Real names and addresses are never written in the repository or in Linear.
3. In her browser: `http://localhost:5080/dev/storage-check`. If port 5080 is taken on her computer, use `-L 5090:localhost:5080` and port 5090 in the browser.
4. Save. Expected: "Saved" twice, and both records in the lists.
5. Stop the app with Ctrl+C, start it again as in 1, reload the page. Expected: the same records with the same values.
6. With the app running, on the server: `chmod a-w <database file>`, then save. Expected: "Not saved" twice, lists unchanged. Afterwards `chmod u+w <database file>`.
7. `git status` on the server. Expected: no database file is listed.

Way back: revert the commit; delete the data folder. Only fake data is lost.

## Acceptance criteria

| Criterion | Phase | Check |
| --- | --- | --- |
| Given a sample record was saved, when the app is stopped and started again, then the record is read back unchanged. | 2, 3, 4 | `Item_SavedThenReopened_IsUnchanged`, `Visit_SavedThenReopened_IsUnchanged`; by hand, steps 4 and 5 |
| Given a save fails, when the app reports the result, then the failure is visible and the record is not shown as saved. | 2, 3, 4 | The two `WhenFileIsReadOnly` tests; `StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord`; by hand, step 6 |
| Each module reads and writes only its own data; no module reads the stored data of another one (AR4). | 3 | `StoredDataOwnershipTests`; the existing AR4 tests |
| The stored data is kept outside the files tracked by the repository. | 4 | `DefaultLocation_IsOutsideTheRepository`; by hand, step 7 |

## Rules and invariants touched

- **AR1:** item in MotorcycleState, visit in History, no shared type. Guard: the AR1 tests.
- **AR2, AR3, AR7:** no new dependency between modules and no new project under `src`. Guard: the AR2, AR3 and AR7 tests.
- **AR4:** everything outside `Contracts` is internal, also migrations; own tables only. Guard: the AR4 tests and `StoredDataOwnershipTests`.
- **AR8, AR9:** Web uses contracts only; the trial page holds no domain rule. Guard: the AR8 and AR9 tests.
- **New guard:** EF Core only in `Storage`. It serves ADR 0002, section 8, and is not a new rule in `model-rules.md`.
- **Invariants:** none is implemented. INV1 to INV5, INV8 and INV9 come with their features.

## Not doing

- Screens for items and visits, and removing the trial page: AT-1.
- Place, cost, check result and notes of a visit; rules, readings and last times done of an item: the slices that need them.
- "Record jobs done" and saving both modules together in production code: AT-3 and AT-12.
- Running MotorcycleState in the browser: AT-9.
- Hosting, HTTPS, backups and removing trial data in one step: AT-11. Note for AT-11: SQLite can keep recent changes in a second file next to the database, so copying only the main file may miss them.
- Storage for DocumentIntake and Reminders.
- Changes to module rules, existing architecture tests or CI.
- Replacing the `ModuleMarker` types.

## Risks

1. The shared save of two modules does not work without one seeing the other's data; option 1 of AT-3 would be closed. Shows up in phase 1, on the real modules in phase 3. Then stop and ask the expert.
2. AT-9 shows that the EF Core dependency gets in the way in the browser. Storage then has to move to a separate project, with a change of the module rules by the expert. AT-9 should therefore be done early, before more tables are added. The guard from phase 2 keeps the move small.
3. EF Core tooling or generated code does not fit the build: internal migrations, or a compiler-generated type outside the module's namespace that breaks an AR1 test. Shows up in phase 2. The code changes, never the test.
4. A package has an unsuitable licence or a vulnerability. Shows up in phase 1.
5. The trial page grows into the screens of AT-1. Shows up in phase 4; "Not doing" is the limit.

## Open questions

1. For the expert, does not block AT-8: should AT-1 get a criterion about a failed save? It has none today, and the trial page disappears there.

## Review log

| Finding | Changed or rejected | Where or why |
| --- | --- | --- |
| No review yet | | |
