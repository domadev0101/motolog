# Research: AT-41, One damaged value in the data is reported, not a broken page

- Issue: AT-41, Linear project MotoLog. Source: finding M3 in [the code review of AT-8](../at-8/code-review.md) (line 48).
- Date: 2026-12-27. Branch: `feat/at-41-damaged-data`, commit `4c964ee`.
- Method: reading the code and the official documentation. Nothing was run, so behaviour without a documented source is an assumption.

Short paths: `MS/` is `src/MotoLog.Modules.MotorcycleState/`, `HI/` is `src/MotoLog.Modules.History/`, `AT/` is `tests/MotoLog.AcceptanceTests/`.

## Questions and answers

1. **Where does a damaged value break the read?** In `ToListAsync` inside `ListAsync`: `MS/Storage/ItemList.cs:36-40` and `HI/Storage/Visits.cs:45-56`. The call is inside `try`, but the filter of `catch` lets the exception through (`ItemList.cs:43`, `Visits.cs:59`).
2. **Why does the filter let it through?** `IsStorageError` accepts only `SqliteException` and `DbUpdateException` (`Storage/StorageFailure.cs:21-24` in both modules). The database has no error here: the value is read, and turning it into a .NET type fails.
3. **Which exception appears?** For an unknown name of a job kind: `InvalidOperationException`, since EF Core 6.0 ([breaking changes](https://learn.microsoft.com/ef/core/what-is-new/ef-core-6.0/breaking-changes)). By default EF Core does not wrap reading a value in its own try-catch ([simple logging](https://learn.microsoft.com/ef/core/logging-events-diagnostics/simple-logging)). For the other columns see Assumptions.
4. **Does start-up find the damage?** No. It migrates the tables, writes one record and rolls it back; it reads no stored record (`StorageStart.cs:69-85` in History, `:69-81` in MotorcycleState).
5. **Who reads the lists?** Only the trial page (`src/MotoLog.Web/Components/Pages/StorageCheckRecords.razor:158-166`). It already shows "not read" with the reason and no lists. It does not catch exceptions.
6. **Can damage pass without an exception?** By the documentation, yes for a number stored as a job kind; see Assumptions for the odometer reading. By the code, also for records that do not fit together: the list starts from visits (`Visits.cs:45-55`), so a job without its visit is not in the result, and a visit without jobs gets an empty list.

## What exists

| Column | Declared in | Type in the code |
| --- | --- | --- |
| `MotorcycleState_Items.Id` | `MS/Storage/Migrations/20261225172814_CreateItems.cs:18` | Guid, TEXT |
| `MotorcycleState_Items.Name` | same file, `:19` | string, TEXT |
| `History_Visits.Id` | `HI/Storage/Migrations/20261225183049_CreateVisits.cs:18` | Guid, TEXT |
| `History_Visits.Date` | same file, `:19` | DateOnly, TEXT |
| `History_Visits.OdometerReading` | same file, `:20` | int, INTEGER |
| `History_Jobs.Position` | same file, `:31` | int, INTEGER |
| `History_Jobs.VisitId`, `ItemId` | same file, `:32-33` | Guid, TEXT |
| `History_Jobs.Kind` | same file, `:34` | JobKind as text, TEXT |

- All nine columns are NOT NULL (same lines).
- The kinds are `Replacement` and `Check` (`HI/Contracts/JobKind.cs:6-13`), stored as text (`HI/Storage/VisitConfiguration.cs:28-29`).
- A foreign key ties a job to its visit (`20261225183049_CreateVisits.cs:39-44`). The primary key of a job is `VisitId`, `Position` (`:38`).
- A visit always has at least one job; an empty one is refused at saving (`HI/Visit.cs:7`, `:38-43`).
- The answers "read" and "not read with a reason" exist in both contracts (`MS/Contracts/ItemListResult.cs:9-12`, `HI/Contracts/VisitListResult.cs:9-12`).
- Tests of a wholly damaged file exist: `AT/ItemStorageTests.cs:62`, `AT/VisitStorageTests.cs:105`. No test damages a single value.
- The page test for "not read" exists for both lists: `AT/StorageCheckTests.cs:53-86`.
- `TemporaryDatabase.ExecuteAsync` and `QueryAsync` work on the file past the modules (`AT/TemporaryDatabase.cs:58`, `:67`). `AssertModuleLoggedProblem` checks the log of the module (`AT/LogRecorder.cs:18-24`).

Facts from the documentation:

- SQLite ties the type to the value, not to the column, so a TEXT column can hold a BLOB. An API that returns a value as `object` returns only one of the four SQLite types ([data types](https://learn.microsoft.com/dotnet/standard/data/sqlite/types); the page names no version).
- A Guid can also be read from a BLOB, and a DateOnly from a REAL (same page).
- `Enum.TryParse` accepts a number that is no member of the enum and returns such a value ([API](https://learn.microsoft.com/dotnet/api/system.enum.tryparse)).
- `EnableDetailedErrors` adds the property to the error of a value that cannot be read ([API, EF Core 10](https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.dbcontextoptionsbuilder.enabledetailederrors?view=efcore-10.0)). It is not used in `src/`.
- Foreign keys are enforced by default with the SQLite library that EF Core uses ([EF Core 3.0 changes](https://learn.microsoft.com/ef/core/what-is-new/ef-core-3.x/breaking-changes)). The module connection strings do not turn this off (`HI/Storage/StorageRegistration.cs:36-46`).
- EF Core supports SQLite 3.46.1 and later ([provider](https://learn.microsoft.com/ef/core/providers/sqlite/); the page already covers EF Core 11).

## Constraints

- **AR4, AR7, AR8:** each module reads only its own tables; no new dependency; Web uses contracts only (`docs/domain/model-rules.md`, section 3).
- **EF Core and SQLite only in `Storage`:** `tests/MotoLog.ArchitectureTests/StorageRules.cs:14`.
- **R4, at least one job per visit:** `docs/plans/at-8/plan.md:29`, `:113`.
- **Read-only for the Coder:** the acceptance and architecture tests (`CLAUDE.md`, "Rules for working in this repo").
- **AT-40 runs in parallel:** no change in `context/`, `docs/domain/` and `docs/reviews/` (user, 2026-12-27).

Decisions of the decision maker, 2026-12-27:

- Damaged data is only what the module's own check of a stored value finds, reported with its own type. A mistake in the code stays visible and must not look like damaged data.
- A test must not let anybody forget the check for a new field.
- A job without its visit and a visit without a job also give "not read" with a reason. The simplest check is wanted, and the plan states its cost for every read.
- Whether a readable value makes sense, for example a negative odometer reading, is not part of this issue.

## Assumptions

- A Guid or a date that cannot be parsed gives `FormatException`. It rests on the .NET documentation of parsing; the pages of `SqliteDataReader` name no exceptions. Check: a red test for each column.
- `Kind` = "7" is read as a kind that does not exist. It rests on `Enum.TryParse`; that EF Core uses it was not verified. Check: a red test.
- Text in `OdometerReading` is read as 0. It rests on general knowledge of SQLite conversions, without a source here. Check: a red test.
- Bytes that are not text, stored in `Name`, are read as some text without an error. Check: a red test.

## To check

- Does the SQLite version in the repository support `FULL JOIN`? The Microsoft documentation does not say. The first test that uses it answers.

## Questions with the role that can answer

None.
