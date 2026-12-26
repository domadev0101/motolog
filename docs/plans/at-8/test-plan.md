# Test plan: AT-8, Foundation: Recorded data survives a restart

Status: Written 2026-12-24 with the expert's answers of that day. Changed 2026-12-25 with her answers for phase 3 (D10 to D13), and 2026-12-26 with her answers for phase 4 (D14 to D18).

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
  - **D9** Package references in the project files of the modules stay with the Coder. The check of the locked test folders leaves out `packages.lock.json`, because restore generates it.
- Decisions of the expert, 2026-12-25, for phase 3:
  - **D10** `__EFMigrationsLock` is the only table without a module prefix that T17 accepts, and it must be empty after the start.
  - **D11** T29 is added: History keeps the journal mode `DELETE` of the shared file, on an empty file and on a file made by MotorcycleState.
  - **D12** A visit without a job gets its own answer, "refused" with a reason, separate from "not saved".
  - **D13** The order of the jobs is part of the visit and is read back unchanged.
- Decisions of the expert, 2026-12-26, for phase 4:
  - **D14** `Microsoft.Playwright` 1.66.1 is accepted (check below, in "What must run in CI").
  - **D15** T26 to T28 have the trait `Category=Browser`. The gate on the server leaves them out with `--filter-not-trait "Category=Browser"`; the maintainer adds this option there. CI has no filter.
  - **D16** The step that installs the browser in `ci.yml` is accepted; the maintainer adds it together with the red tests. The browser opens only our own application on `localhost`.
  - **D17** Web gets the type `StorageStatus` in `src/MotoLog.Web/Contracts/`: ready, with the path of the file, or not ready, with a reason. Only its shape, no behaviour.
  - **D18** The texts on the trial page, exactly as written here; `<...>` is filled in by the app:
    - heading `Storage check`; `Trial page, removed in AT-1`; `Database file: <full path>`; button `Save sample item and visit`
    - `Item: saved` or `Item: not saved. <reason>`
    - `Visit: saved`, `Visit: not saved. <reason>` or `Visit: not tried, because the item was not saved`
    - headings of the lists `Items` and `Visits`; an empty list says `No items yet` or `No visits yet`
    - `The data cannot be opened`, and the reason below it. The wording of a reason is not fixed.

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
| T9 | 3 | integration | `Visit_SavedThenReopened_IsUnchanged` | criterion 1, `plan:109`, D13 | Only the first job is stored, the job kinds are mixed up, or the jobs come back in another order | Tester |
| T10 | 3 | integration | `Visit_WhenSecondJobFails_StoresNothing` | criterion 2, `plan:110` | The visit and its jobs are saved separately | Tester |
| T11 | 3 | integration | `Visit_WhenFileIsReadOnly_IsNotSaved` | criterion 2, `plan:111` | As T2, for a visit | Tester |
| T12 | 3 | integration | `Visit_WhenFileIsDamagedAfterStart_IsNotRead` | `plan:21`, `plan:111` | As T3, for visits | Tester |
| T13 | 3 | integration | `Visit_WithoutJob_IsRefused` (new) | D8, D12, `plan:101` | A visit with no job is stored, refused without a reason, or reported as a failed save | Tester |
| T14 | 3 | integration | `Startup_WhenFileIsReadOnly_IsNotReady` (History) | `plan:111` | As T4 | Tester |
| T15 | 3 | integration | `Startup_WhenFileIsNotADatabase_IsNotReady` (History) | `plan:111` | As T5 | Tester |
| T16 | 3 | integration | `Startup_WhenMigrationLockIsLeft_IsNotReady` (History) | `plan:111`, D6 | As T6 | Tester |
| T17 | 3 | integration | `Module_MapsOnlyItsOwnTables` (each module) | criterion 3, `plan:112`, D10 | History maps a type to a MotorcycleState table, or a table has no module prefix | Tester |
| T18 | 3 | integration | `Module_WorksWithOnlyItsOwnTables` (each module) | criterion 3, `plan:112` | A History operation reads a MotorcycleState table | Tester |
| T29 | 3 | integration | `Startup_OfHistory_KeepsJournalModeDelete` (empty file; file made by MotorcycleState) (new) | D11 | History puts the shared file in WAL mode, so saving stays broken in both modules after a lost write permission is given back | Tester |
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
| T30 | 4 | app | `Startup_WhenOnlyHistoryFails_ShowsCannotBeOpened` (after the code review) | C1 of [code-review.md](code-review.md) | The answer of History is ignored, so the page offers the lists and the button | Tester |
| T31 | 4 | app | `Startup_WhenDataFolderCannotBeCreated_ShowsCannotBeOpened` (a file is in the way; no write permission) (after the code review) | C1 of [code-review.md](code-review.md), `plan:21` | The app stops at its start, or handles only one of the two errors | Tester |

Count: phase 1: 0 by the Tester, 2 by the Coder. Phase 2: 8. Phase 3: 11, and T8 extended. Phase 4: 12, two of them after the code review. Together 31 by the Tester.

### Notes for writing the tests

- Every failure test also checks that a reason is given. T2 to T6, T11, T12 and T14 to T16 also check that a log entry was written (`plan:75-76`).
- T2, T4, T11, T14, T27 and T28 lock the file with file permissions. They must fail with a clear message, not pass, when run as root.
- T6 and T16: the limit is 10 seconds per module. The test allows 2 seconds more for a slow machine. How this EF Core version stores the lock: to check in phase 2.
- T10 makes the second job fail inside the test's own database file, for example with a trigger, so it needs no internals of the module.
- T17 and T18 start one module on an empty file and look at the tables in it, so they need no internals either.
- T17, found in phase 2: EF Core 10.0.16 keeps the migration lock for SQLite in a table with the fixed name `__EFMigrationsLock`, one for the whole file. Both modules share it, and it has no module prefix. T17 accepts exactly this name (D10); the table stays after the start, but without a row, because a row would stop the other module. T17 also leaves out the tables of SQLite itself (`sqlite_...`).
- T17 and T18 for MotorcycleState are green from the start, because its storage exists since phase 2. Only the cases for History are red before the code.
- T29 reads the mode from the file, so it sees WAL, which stays in the file. A mode set only for one connection, for example `MEMORY`, it cannot see.
- T7 must fail when no `Storage` type exists; otherwise it is green before the code.
- T19 to T22 find the page by its address, `/dev/storage-check`, so they compile before the page exists. The test gives the page its state, ready or not ready, through `StorageStatus` (D17).
- T23 also checks that the page answers in Development. Before the code the address gives 404 in both environments, so without this the test would be green from the start.
- The tests that start the app call it by the name `localhost`: `AllowedHosts` refuses `127.0.0.1` with 400.
- T24 runs with the user's data folder pointed at a temporary folder. T25 also checks that no file was created.
- T26 to T28 start the built app as a separate process on a free port, with a temporary data folder, and stop and start it again. T26 also checks that the path on the page is the file in that folder. The browser blocks every request to another address than the app under test (D16).
- T30 starts the app on a file that has only the tables of History, with triggers that refuse new rows. That MotorcycleState did start is checked in the same run: its tables are new in the file, and only History logged a problem.
- T31 locks a folder with file permissions, so it must fail with a clear message, not pass, when run as root.

### Seen red

1. **Behaviour missing.** Before the code, the Tester shows each test of the phase red because the behaviour is missing.
2. **Wrong solution, by the Tester, before the code.** For the tests below the Tester runs the test against a small temporary fake in `tests/MotoLog.AcceptanceTests`. The test must fail on the assertion that names the problem, not on an exception or in the setup. The fake is removed before the commit with the red tests, and the failure text goes in the Tester's report.
3. **Wrong solution, by the Coder, in the finished code.** The temporary violations of the plan (`plan:81`, `:84`, `:110-112`, `:134-135`) stay as a second proof. The Coder makes them in his own files, puts the failure text in the pull request and undoes them. He does not touch the tests.

| Test | Temporary fake of the Tester |
| --- | --- |
| T1 | Gives the item a new identifier after reopening |
| T2, T11 | Always answers "saved" |
| T3, T12 | Returns an empty list when the file cannot be read |
| T9 | Returns the visit without its second job |
| T10 | Answers "not saved", but the list shows the visit without its second job |
| T19 | Page that always shows "saved" |
| T20 | Page that shows an empty list when the list is not read |
| T21 | Page with one common message for both saves |
| T22 | Page that shows empty lists and the button when not ready |

- **T19 to T22 can be proven without the real page.** The fake contracts give the page its data; they do not prove the comparison. For the proof, the temporary wrong page is a component in the acceptance test project with the same address, and the test is pointed at that project instead of Web.
- **What the fakes do not prove:** that the way a real failure is caused works on the real storage, above all the failing second job in T10, because the tables do not exist yet. They also do not prove that the real page is connected correctly. The Coder's second proof and T26 to T28 cover this.
- The other tests get proof 1 from the Tester, and proof 3 where the plan asks for it (T7, T17, T18).
- **T30 and T31 were written after the code**, so they are green from the start and proof 1 is not possible. They were seen red against a wrong `StorageStartUp.cs` in a temporary copy of the repository, one fault at a time. The maintainer of the repository ran this proof, not the Tester, with the Tester's test files; only T30 and T31 were run. On the good code all 3 cases were green.
  1. The answer of History is ignored: only T30 is red, `The page does not say "The data cannot be opened"`. The page showed empty Items, the stored visit and the save button.
  2. History starts first: only T30 is red, `MotorcycleState did not create its tables, so it was not started.`
  3. The error of the folder is not caught: only T31 is red, in both cases, `The app did not start: The app stopped during its start.`, once with `DirectoryNotFoundException` and once with `UnauthorizedAccessException`.
  4. Only `IOException` is caught: only T31 is red, and only without write permission, with `UnauthorizedAccessException`.

## Order of commits in a phase

The same in phases 2, 3 and 4. The maintainer commits and pushes.

1. Commit and push with the red tests and the empty contracts they need. The build passes in CI, and CI is red only because of the new tests.
2. When that run has finished, the commit and push with the code. A newer push cancels a running check (`plan:37`), so the red result would be lost.
3. The next phase starts only when CI is green.

Phase 1 has no tests by the Tester: the trial is test and code in one (D2), so it stays one commit.

## To check in the diff

- [ ] **Phase 3, condition of D2:** in `tests/MotoLog.Modules.Tests/SharedSaveTrialTests.cs` only the contexts are replaced by the real ones. The names of C1 and C2 and all their assertions are the same as after phase 1. The only other change is the comment required by `plan:106`. Any other change: stop and ask the expert.
- [ ] Phase 1, so that this is possible: the assertions of C1 and C2 do not name the trial contexts or their tables directly.
- [ ] Phases 2, 3 and 4, at the end of the phase: after the commit with the red tests, `git diff <that commit> -- 'tests/*.AcceptanceTests/*' 'tests/*.ArchitectureTests/*' ':(exclude)tests/*/packages.lock.json'` is empty. Lock files are generated by restore; the maintainer runs the restore outside the sandbox when packages change, because the locked folders are read-only for shell commands, and looks at the lock file changes separately.

## What must run in CI

- All tests of the solution run in CI, without a filter. T26 to T28 are proven only there, because the server has no browser. A missing browser makes them fail; they are never skipped.
- `ci.yml` needs a step between Build and Test that installs Chromium with its system libraries. Accepted (D16), with `shell: pwsh`: `./artifacts/bin/MotoLog.AcceptanceTests/debug/playwright.ps1 install --with-deps --only-shell chromium`. The options were read in the package; the step itself first runs in CI.
- That script exists only after `Microsoft.Playwright` is in the test project and the project is built. The step therefore goes in with the phase 4 tests, not earlier; earlier it fails.
- T26 to T28 can be seen red only in CI, in the run of the commit with the red tests of phase 4.
- On the server the full check leaves out T26 to T28 with `dotnet test --solution MotoLog.slnx --no-build --filter-not-trait "Category=Browser"` (D15). Checked on 2026-12-26 by running the test files directly: the option leaves out T26 to T28 and none of the other tests. The result is reported as "without browser tests", never as a full pass.
- The Node.js inside the package needs the system library `libatomic.so.1` (package `libatomic1` on Ubuntu). The server does not have it. The installation step needs it too, so `--with-deps` cannot add it: if that step fails in CI with this name, the library has to be installed before it.
- `Microsoft.Playwright` 1.66.1 is accepted (D5, D14):
  - Licence: MIT, read in the package description.
  - Checked at the source by the expert, 2026-12-26: it is the newest release. Its Node.js 26.15.1 is the first version with the fix for CVE-2026-143945. The only vulnerability found of Playwright itself concerns versions below 1.55.1.
  - Checked by the Tester, 2026-12-26: the vulnerability list of nuget.org (of 2026-12-24) does not name the package.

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
| `plan:37` | Phases 2, 3 and 4 have two pushes each instead of one: first the red tests with the empty contracts (CI is red because of them), then, after that run has finished, the code. Phase 1 stays one push. The next phase still starts only on green CI |
| `plan:66`, `plan:73` | The Tester creates the empty contracts of MotorcycleState (names and types) before the code; the Coder fills in the behaviour |
| `plan:95`, `plan:101` | The same for the contracts of History |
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

None for the expert. To check while writing: the browser installation step in CI (phase 4).
