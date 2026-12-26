# Code review: AT-8, Foundation: Recorded data survives a restart

- Issue: AT-8, PR #18
- Commit: `7ed2b8140e9016e51653641134a485df7e294794`
- Date: 2026-12-26
- Round: 2 (round 1 reviewed `834de84462328414233d39358d6d4e8c862c17cd`)
- Local gates: GREEN (99 of 99, without browser tests). CI: build-and-test success.

## Verdict

**Ready.** C1, M1 and M2 are fixed, no new finding, and every minor finding has a decision of the expert.

Round 2 covered the fixes of C1, M1 and M2 and what they touch, not the whole code again.

## What changes for the user of the app

In Development a trial page, `/dev/storage-check`, saves a sample item and visit in a SQLite file outside the repository, shows them after a restart, and says when the data cannot be saved or opened.

## Acceptance criteria

Judged in round 1. Paths are under `src/`.

| Criterion | Code | Test | Result |
| --- | --- | --- | --- |
| A saved record is read back unchanged after a restart | `MotoLog.Modules.MotorcycleState/Storage/ItemList.cs:21`, `MotoLog.Modules.History/Storage/Visits.cs:30` | `Item_SavedThenReopened_IsUnchanged`, `Visit_SavedThenReopened_IsUnchanged`, `SavedRecords_AfterRestart_AreShownUnchanged` | met |
| A failed save is visible and not shown as saved | `ItemList.cs:24`, `Visits.cs:33`, `MotoLog.Web/Components/Pages/StorageCheckRecords.razor:128` | `Item_WhenFileIsReadOnly_IsNotSaved`, `Visit_WhenSecondJobFails_StoresNothing`, `StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord`, `Save_WhenFileIsLocked_ShowsNotSavedAndKeepsLists` | met |
| Each module reads and writes only its own data | `MotorcycleStateContext.cs:11`, `HistoryContext.cs:11` (table prefixes) | `Module_MapsOnlyItsOwnTables`, `Module_WorksWithOnlyItsOwnTables` | met |
| Data is kept outside the tracked files | `MotoLog.Web/StorageLocation.cs:29-65` | `DefaultLocation_IsOutsideTheRepository`, `Location_InsideTheRepository_IsRefused` | met |

## Serious findings

None open.

### C1 (S5): two failure paths of `StorageStartUp` had no test. Closed

Decision of the expert: fix now, in this PR. Tests are in `tests/MotoLog.AcceptanceTests/StorageStartUpTests.cs`.

- **Only History does not start** (`:19-48`). Triggers refuse new rows of History. The test also checks that MotorcycleState did start in the same run. Code that ignores the answer of History would show the lists and the button, and the assertions at `:96-98` would fail.
- **The data folder cannot be created** (`:50-78`), in two cases: a file is in the way, and no write permission. The app has to answer, say that the data cannot be opened, and keep no database elsewhere.
- Seen red: `test-plan.md:122-127` records four temporary faults, run by the maintainer. The Reviewer did not see these runs; by reading, each fault would fail the test named there.

## Minor findings

| ID | Path | Remark | Decision | Status |
| --- | --- | --- | --- | --- |
| M1 | `.gitignore:55` | `*.db-journal` was missing. | fix now | fixed |
| M2 | `CLAUDE.md:9-12`, `:24` | Descriptions were out of date and the browser test filter was missing. The filter matches the trait at `StorageCheckBrowserTests.cs:12`; CI runs without it. | fix now | fixed |
| M3 | `Visits.cs:59`, `ItemList.cs:43` | A damaged value is not caught, so the page fails instead of showing a message. | new issue, before the first real data | AT-41 |
| M4 | `src/MotoLog.Web/Program.cs:12-14` | A relative `Storage:DataDirectory` depends on the folder of the start. | to AT-11 | added to AT-11 |
| M5 | `src/MotoLog.Web/StorageLocation.cs:58` | A folder in any git repository is refused. | rejected: the stricter rule is safer | closed |
| M6 | `StorageFailure.cs:28-40` (both modules) | A wrong reason text passes the tests. | rejected: D18 does not fix the wording | closed |

AT-41 and AT-11 are as stated by the expert; the Reviewer did not read them.

## Files outside the plan, and planned files that are missing

- As in round 1: `StorageCheckRecords.razor`, `StorageStartUp.cs`, `Web/Contracts/StorageStatus.cs`, `MotoLog.Web.csproj` (internals visible to `MotoLog.Web.Tests`), and two helper test files of the Coder in `tests/MotoLog.Web.Tests`.
- New: `StorageStartUpTests.cs`, listed as T30 and T31 in the test plan.
- No planned file is missing.

## Checked outside this review

Stated by the expert on 2026-12-26; the Reviewer did not verify these.

- Between `834de84` and `7ed2b81` nothing changed in `src/`.
- Of the earlier test files only `RunningApp.cs` changed: reading of the log was added.
- She looked at the trial page (`plan.md:158-161`); the record is in AT-8 in Linear.
- The gate tests did not change after the red commits of phases 2, 3 and 4.
- The shared save trial has the same assertions as after phase 1.

## Not checked

- The mutation report still lists `StorageStartUp.cs:34-38` as not covered. The new tests run the app as its own process, which the report says it may not see, so it neither confirms nor refutes them.
- Lock files and generated migration files: left out of the diff files.
- Licences, vulnerabilities and the "second proof" failure texts: they belong to the PR text, which is not in the evidence.
- The CI log: only the result "success" is in the evidence.
- Question from round 1, not a finding: can an interrupted start leave the EF Core migration lock for good? The source of EF Core was not read.
