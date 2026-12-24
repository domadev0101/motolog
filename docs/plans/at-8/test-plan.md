# Test plan: AT-8, Foundation: Recorded data survives a restart

Status: Written 2026-12-24 with the expert's answers of that day. No test exists yet.

## Sources

- [plan.md](plan.md) (accepted 2026-12-22), [research.md](research.md), [review.md](review.md), [model-rules.md](../../domain/model-rules.md), [ADR 0002](../../adr/0002-work-without-coverage.md). `plan:N` below is a line of `plan.md` as accepted, before the changes listed at the end.
- The issue in Linear was not read. The acceptance criteria come from `plan:154-157`; `review.md` confirms they are word for word as in AT-8.
- Decisions of the expert, 2026-12-24:
  - **D1** The Tester writes every test that is a gate. The Coder may add only helper tests of his own.
  - **D2** Exception: the shared save trial stays with the Coder, in `tests/MotoLog.Modules.Tests`, in phase 1 and in phase 3 (condition below).
  - **D3** The Tester's tests are in `tests/MotoLog.AcceptanceTests`, architecture rules in `tests/MotoLog.ArchitectureTests`. Both folders are locked for the Coder.
  - **D4** Before each phase, only the tests of that phase are written.
  - **D5** The scenarios by hand of phase 4 run in a browser with Playwright. One look by hand remains.
  - **D6** Start-up has a limit of 10 seconds per module.
  - **D7** Browser tests run in CI. The maintainer adds the browser installation to `ci.yml`.
  - **D8** A visit without a job is refused, with its own test.

## Risks, highest first

1. The app says "saved", but the data is not stored or only a part is, for example a visit without its second job.
2. Data that cannot be opened looks like an empty database: the rider believes her records are gone.
3. The tests pass, but the running app uses another file, for example inside the repository.
4. Data does not survive a restart, or comes back changed.
5. One module reads or writes the tables of another, so a later change in one breaks the other without a warning.
6. The start hangs on a lock left by an interrupted update.
7. EF Core spreads outside `Storage`, and moving MotorcycleState to the browser (AT-9) becomes expensive.

## Tests

Kinds: **integration** = a module through its contract, with a real temporary SQLite file; **architecture** = a boundary in the code; **component** = the page with fake contracts (bUnit); **app** = the running application over HTTP, without a browser; **browser** = the running application in Chromium (Playwright).

| ID | Phase | Kind | Test name | Source | Wrong solution it must catch | Author |
| --- | --- | --- | --- | --- | --- | --- |
| C1 | 1, 3 | integration | `BothSaves_WhenCommitted_StoreBoth` | `plan:54` | The shared transaction is never committed | Coder (D2) |
| C2 | 1, 3 | integration | `BothSaves_WhenSecondFails_StoreNothing` | `plan:54`, `plan:113` | Each context uses its own transaction, so the first record stays | Coder (D2) |
| T1 | 2 | integration | `Item_SavedThenReopened_IsUnchanged` | criterion 1, `plan:82` | Items are kept in memory only, or a new identifier is given on reading | Tester |
| T2 | 2 | integration | `Item_WhenFileIsReadOnly_IsNotSaved` | criterion 2, `plan:83` | The error is swallowed and "saved" returned; or saving stays broken after write permission is back | Tester |
| T3 | 2 | integration | `Item_WhenFileIsDamagedAfterStart_IsNotRead` | `plan:21`, `plan:84` | An empty list is returned on a read error | Tester |
| T4 | 2 | integration | `Startup_WhenFileIsReadOnly_IsNotReady` (MotorcycleState) | `plan:85` | Start-up checks only that the file can be read | Tester |
| T5 | 2 | integration | `Startup_WhenFileIsNotADatabase_IsNotReady` (MotorcycleState) | `plan:75`, `plan:85` | The file is deleted or replaced by a new empty database | Tester |
| T6 | 2 | integration | `Startup_WhenMigrationLockIsLeft_IsNotReady` (MotorcycleState) | `plan:85`, D6 | Start-up waits for the lock without end | Tester |
| T7 | 2 | architecture | `EfCore_IsUsedOnlyInStorage` (modules and Web) | `plan:18`, `plan:72` | `Item.cs` or a contract uses an EF Core or `Microsoft.Data.Sqlite` type | Tester |
| T8 | 2, 3 | architecture | `Storage_UsesEfCore` (MotorcycleState; from phase 3 also History) | `plan:72`, `plan:98` | T7 passes because there is no storage code to check | Tester |
| T9 | 3 | integration | `Visit_SavedThenReopened_IsUnchanged` | criterion 1, `plan:109` | Only the first job is stored, or the job kinds are mixed up | Tester |
| T10 | 3 | integration | `Visit_WhenSecondJobFails_StoresNothing` | criterion 2, `plan:110` | The visit and its jobs are saved separately | Tester |
| T11 | 3 | integration | `Visit_WhenFileIsReadOnly_IsNotSaved` | criterion 2, `plan:111` | As T2, for a visit | Tester |
| T12 | 3 | integration | `Visit_WhenFileIsDamagedAfterStart_IsNotRead` | `plan:21`, `plan:111` | As T3, for visits | Tester |
| T13 | 3 | integration | `Visit_WithoutJob_IsRefused` (new) | D8, `plan:101` | A visit with no job is stored, or refused without a reason | Tester |
| T14 | 3 | integration | `Startup_WhenFileIsReadOnly_IsNotReady` (History) | `plan:111` | As T4 | Tester |
| T15 | 3 | integration | `Startup_WhenFileIsNotADatabase_IsNotReady` (History) | `plan:111` | As T5 | Tester |
| T16 | 3 | integration | `Startup_WhenMigrationLockIsLeft_IsNotReady` (History) | `plan:111`, D6 | As T6 | Tester |
| T17 | 3 | integration | `Module_MapsOnlyItsOwnTables` (each module) | criterion 3, `plan:112` | History maps a type to a MotorcycleState table, or a table has no module prefix | Tester |
| T18 | 3 | integration | `Module_WorksWithOnlyItsOwnTables` (each module) | criterion 3, `plan:112` | A History operation reads a MotorcycleState table | Tester |
| T19 | 4 | component | `StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord` | criterion 2, `plan:134` | The page always shows "saved"; or it tries the visit after the item failed | Tester |
| T20 | 4 | component | `StorageCheck_WhenListIsNotRead_ShowsCannotBeOpenedAndNoLists` | `plan:130`, `plan:135` | The page shows an empty list, or loses the messages about the last save | Tester |
| T21 | 4 | component | `StorageCheck_WhenOnlyVisitFails_ShowsItemSavedAndVisitNotSaved` | `plan:22`, `plan:136` | One common message for both saves, or the item disappears from the list | Tester |
| T22 | 4 | component | `StorageCheck_WhenNotReady_ShowsNoListsAndNoButton` | `plan:130`, `plan:136` | Empty lists or a working button when the data cannot be opened | Tester |
| T23 | 4 | app | `StorageCheck_OutsideDevelopment_IsNotFound` | `plan:20`, `plan:131` | The page is only hidden from the menu, or answers 200 with an error text | Tester |
| T24 | 4 | app | `DefaultLocation_IsOutsideTheRepository` | criterion 4, `plan:137` | `Program.cs` ignores the default and writes next to the app | Tester |
| T25 | 4 | app | `Location_InsideTheRepository_IsRefused` (full and relative path) | criterion 4, `plan:121`, `plan:137` | A relative path is not resolved before the check; or the file is created and only then refused | Tester |
| T26 | 4 | browser | `SavedRecords_AfterRestart_AreShownUnchanged` (new) | D5, criterion 1, `plan:142-143` | The page keeps the records in memory, or the app uses another file than the page shows | Tester |
| T27 | 4 | browser | `Save_WhenFileIsLocked_ShowsNotSavedAndKeepsLists` (new) | D5, criterion 2, `plan:144` | The running app reports "saved" although the file is locked | Tester |
| T28 | 4 | browser | `Restart_WhenFileIsLocked_CannotBeOpenedUntilUnlocked` (new) | D5, `plan:21`, `plan:145` | The app stops or shows empty lists on a locked file; or the old records are lost after unlocking | Tester |

Count: phase 1: 0 by the Tester, 2 by the Coder. Phase 2: 8. Phase 3: 10, and T8 extended. Phase 4: 10. Together 28 by the Tester.

### Notes for writing the tests

- Every failure test also checks that a reason is given. T2 to T6, T11, T12 and T14 to T16 also check that a log entry was written (`plan:75-76`).
- T2, T4, T11, T14, T27 and T28 lock the file with file permissions. They must fail with a clear message, not pass, when run as root.
- T6 and T16: the limit is 10 seconds per module. The test allows 2 seconds more for a slow machine. How this EF Core version stores the lock: to check in phase 2.
- T10 makes the second job fail inside the test's own database file, for example with a trigger, so it needs no internals of the module.
- T17 and T18 start one module on an empty file and look at the tables in it, so they need no internals either.
- T7 must fail when no `Storage` type exists; otherwise it is green before the code.
- T19 to T22 find the page by its address, `/dev/storage-check`, so they compile before the page exists. If the page needs a type of its own for "not ready", it goes on the file list of phase 4 for the expert's yes.
- T24 runs with the user's data folder pointed at a temporary folder. T25 also checks that no file was created.
- T26 to T28 start the built app as a separate process on a free port, with a temporary data folder, and stop and start it again. T26 also checks that the path on the page is the file in that folder.

### Seen red

- Before the code: the Tester shows each test of the phase red because the behaviour is missing.
- The plan also asks to see some tests red against a wrong solution (`plan:81`, `:84`, `:110-112`, `:134-135`). That needs finished code, so the Coder makes the temporary change in his own files, puts the failure text in the pull request and undoes it. He does not touch the tests.

## To check in the diff

- [ ] **Phase 3, condition of D2:** in `tests/MotoLog.Modules.Tests/SharedSaveTrialTests.cs` only the contexts are replaced by the real ones. The names of C1 and C2 and all their assertions are the same as after phase 1. The only other change is the comment required by `plan:106`. Any other change: stop and ask the expert.
- [ ] Phase 1, so that this is possible: the assertions of C1 and C2 do not name the trial contexts or their tables directly.
- [ ] Every phase: nothing in the two locked test folders was changed by the Coder.

## What must run in CI

- All tests of the solution run in CI, without a filter. T26 to T28 are proven only there, because the server has no browser. A missing browser makes them fail; they are never skipped.
- `ci.yml` needs a step between Build and Test that installs Chromium with its system libraries. Proposal, to check in phase 4: `pwsh artifacts/bin/MotoLog.AcceptanceTests/debug/playwright.ps1 install --with-deps chromium`.
- That script exists only after `Microsoft.Playwright` is in the test project and the project is built. The step therefore goes in with the phase 4 tests, not earlier; earlier it fails.
- T26 to T28 have to be seen red in CI before the code. Phase 4 therefore needs two pushes: first the tests, then the code.
- On the server the full check leaves out T26 to T28 through a test category (`Browser`); the exact option is to check in phase 4. The result is reported as "without browser tests", never as a full pass.
- `Microsoft.Playwright` is accepted by D5. Its version, licence and known vulnerabilities are shown to the expert before it is added.

## Not tested and why

- **Is the page clear?** Only a person can judge it. One look by hand by the expert after CI is green: are the messages, the reasons and the path understandable? No scenario to click through.
- **Saving both modules together through contracts:** not decided until AT-3 (`plan:23`). C1 and C2 prove only what the database can do.
- **Only migration files come from `dotnet-ef`:** review of the diff (`plan:86`).
- **Licences and vulnerabilities:** a command and a check by hand in phase 1 (`plan:55`).
- **`.gitignore` entries:** only a second line of protection; T24 to T26 check where the file really is.
- **Loss of power during a write, copying and backup:** not in this issue; backup is AT-11.
- **Removal of the trial page:** a criterion of AT-1.

## Changes needed in plan.md (for the Planner)

The Tester does not change the plan. Phase 2 starts after these changes.

| Place | Change |
| --- | --- |
| `plan:35` | Full check on the server is without browser tests; the whole check is in CI |
| `plan:37` | Phase 4 has two pushes: tests first (red in CI), then the code |
| `plan:65` | No internals visible for the tests in phase 2; only the shared save trial needs them, in phase 3, for both modules |
| `plan:68`, `plan:72` | The Tester writes `StorageRules.cs`; the Coder only makes it pass |
| `plan:69`, `plan:77-78` | `ItemStorageTests` and `ItemStartupTests` go to `tests/MotoLog.AcceptanceTests`, by the Tester. Add the new project to the solution and to Layout in `CLAUDE.md`. `MotoLog.Modules.Tests` references the modules only from phase 3 |
| `plan:75`, `plan:85` | The time limit is 10 seconds per module |
| `plan:96`, `plan:104-105` | The visit and ownership tests go to `tests/MotoLog.AcceptanceTests`, by the Tester |
| `plan:97`, `plan:106` | Add the condition of D2: only the contexts are replaced |
| `plan:98` | The Tester extends `StorageRules.cs` |
| `plan:108-113` | Add `Visit_WithoutJob_IsRefused` to the gate |
| `plan:123` | The page and location tests go to `tests/MotoLog.AcceptanceTests`, by the Tester. Add `Microsoft.Playwright` to `Directory.Packages.props` |
| `plan:133`, `plan:136-137` | T23 to T25 run on the running app, not with fake contracts |
| `plan:139-146` | Replace the seven steps by T26 to T28 in CI and one look by hand. Keep the instructions for starting the app and the SSH tunnel for that look |
| `plan:154-157` | Replace "by hand, steps ..." by the test names above |

## Open questions

None for the expert. To check while writing: the migration lock (phase 2), the browser installation command and the local test filter (phase 4).
