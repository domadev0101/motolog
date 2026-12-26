# Code review: AT-8, Foundation: Recorded data survives a restart

- Issue: AT-8, PR #18
- Commit: `834de84462328414233d39358d6d4e8c862c17cd`
- Date: 2026-12-26
- Round: 1
- Local gates: GREEN (96 of 96, without browser tests). CI: build-and-test success.

## Verdict

**Not ready.** No wrong behaviour was found, but two failure paths of the start have no test (C1). The expert has decided on every finding; C1, M1 and M2 are to be fixed in this PR.

## What changes for the user of the app

In Development a trial page, `/dev/storage-check`, saves a sample item and visit in a SQLite file outside the repository, shows them after a restart, and says when the data cannot be saved or opened.

## Acceptance criteria

Paths are under `src/`.

| Criterion | Code | Test | Result |
| --- | --- | --- | --- |
| A saved record is read back unchanged after a restart | `MotoLog.Modules.MotorcycleState/Storage/ItemList.cs:21`, `MotoLog.Modules.History/Storage/Visits.cs:30` | `Item_SavedThenReopened_IsUnchanged`, `Visit_SavedThenReopened_IsUnchanged`, `SavedRecords_AfterRestart_AreShownUnchanged` | met |
| A failed save is visible and not shown as saved | `ItemList.cs:24`, `Visits.cs:33`, `MotoLog.Web/Components/Pages/StorageCheckRecords.razor:128` | `Item_WhenFileIsReadOnly_IsNotSaved`, `Visit_WhenSecondJobFails_StoresNothing`, `StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord`, `Save_WhenFileIsLocked_ShowsNotSavedAndKeepsLists` | met |
| Each module reads and writes only its own data | `MotorcycleStateContext.cs:11`, `HistoryContext.cs:11` (table prefixes) | `Module_MapsOnlyItsOwnTables`, `Module_WorksWithOnlyItsOwnTables` | met |
| Data is kept outside the tracked files | `MotoLog.Web/StorageLocation.cs:29-65` | `DefaultLocation_IsOutsideTheRepository`, `Location_InsideTheRepository_IsRefused` | met |

## Serious findings

### C1 (S5): two failure paths of `StorageStartUp` have no test

- **History does not start, MotorcycleState does** (`src/MotoLog.Web/StorageStartUp.cs:48-51`). No test makes only History fail at the start of the app. `Restart_WhenFileIsLocked_CannotBeOpenedUntilUnlocked` locks the whole file, so the method returns at MotorcycleState (`:43-46`).
  - How it fails: code that ignores the answer of History passes every test. The page would then offer the save button instead of "The data cannot be opened".
- **The data folder cannot be created** (`:34-40`), for example `Storage:DataDirectory` points below an existing file. No test causes this; the mutation report lists these lines as not covered.
  - How it fails: a wrong `catch` could stop the app at its start, against the decision that it keeps running (`plan.md:21`).
- The code of this commit handles both cases, as read. What is missing is the guard against a regression.
- Settles it: one test for each case on the started app. The code already exists, so each test should be seen red against a temporary wrong solution.
- Effort: quick.
- **Decision of the expert: fix now. The Tester writes both tests, in this PR.**

## Minor findings

| ID | Path | Remark | Effort | Proposal | Decision |
| --- | --- | --- | --- | --- | --- |
| M1 | `.gitignore:52-54` | `*.db-journal` is missing. The file is kept in journal mode `DELETE`, so this is the side file that appears, and it can hold data. | quick | fix now | **fix now** |
| M2 | `CLAUDE.md:11-12`, section Commands | The descriptions of the modules ("no features yet") and of the acceptance tests are out of date. The filter for `Category=Browser` on the server is missing. | quick | fix now | **fix now** |
| M3 | `Visits.cs:59`, `ItemList.cs:43` | A single damaged value (for example an unknown job kind) is not a SQLite error, so the read is not caught and the page fails instead of showing a message. | think | new issue | **new issue, before the first real data** |
| M4 | `src/MotoLog.Web/Program.cs:12-14` | A relative `Storage:DataDirectory` depends on the folder of the start. A start from another place gives a new, empty database. | think | new issue (AT-11) | **to AT-11** |
| M5 | `src/MotoLog.Web/StorageLocation.cs:58` | A folder in any git repository is refused, while `plan.md:31` says "the repository". If the home folder is a repository, the default location is refused. | quick | reject | **rejected: the stricter rule is safer** |
| M6 | `StorageFailure.cs:28-40` (both modules) | The tests check only that a reason is not empty. A wrong reason text passes. | quick | reject | **rejected: D18 does not fix the wording** |

## Files outside the plan, and planned files that are missing

- `StorageCheckRecords.razor`: the content of the trial page when both modules are ready.
- `StorageStartUp.cs`: creates the data folder and starts the modules one after the other.
- `Web/Contracts/StorageStatus.cs`: not in the plan, decided in D17 of the test plan.
- `MotoLog.Web.csproj`: internals visible to `MotoLog.Web.Tests`.
- `tests/MotoLog.Web.Tests/StorageLocationTests.cs`, `Components/StorageCheckPrerenderingTests.cs`: helper tests of the Coder.
- No planned file is missing.

## Checked outside this review

Stated by the expert on 2026-12-26; the Reviewer did not verify these.

- She looked at the trial page on 2026-12-26 (`plan.md:158-161`); the record is in AT-8 in Linear. The description of AT-8 read for this review does not show it, and comments were not read.
- The gate tests did not change after the red commits of phases 2, 3 and 4.
- The shared save trial has the same assertions as after phase 1.

## Not checked

- Lock files and generated migration files: left out of the diff files.
- Licences, vulnerabilities and the "second proof" failure texts: they belong to the PR text, which is not in the evidence.
- The CI log: only the result "success" is in the evidence.
- Question, not a finding: can an interrupted start leave the EF Core migration lock for good, also on later starts without new migrations? The source of EF Core was not read.

## Next

- Tester: the two tests of C1. Coder or maintainer: M1 and M2.
- To record in Linear, not done by the Reviewer: the new issue for M3, and M4 in AT-11.
- Then new evidence for the new commit, and round 2 on the fixes only.
