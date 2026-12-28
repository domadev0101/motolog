# Plan: AT-41, One damaged value in the data is reported, not a broken page

Status: Accepted, 2026-12-27 (changed after review round 1)

- Research: [research.md](research.md). Review: [review.md](review.md). Source: finding M3 in [the code review of AT-8](../at-8/code-review.md)
- Decision records: [ADR 0001](../../adr/0001-model-boundaries.md), [ADR 0002](../../adr/0002-work-without-coverage.md). Model rules: [model-rules.md](../../domain/model-rules.md)
- Route: full, because two modules change

## In short

- After the last phase, one damaged value in the data of History or MotorcycleState gives "not read" with a reason and a log entry. The app keeps running and the file is not changed.
- Before a read, each module runs one check query on its own tables. If it finds nothing, today's EF Core read runs unchanged.
- Phase 1: History, also with records that do not fit together. Phase 2: MotorcycleState.
- Biggest risk: a later read that does not go through the check. One shared way to read makes this harder; only the code review can stop it.
- Not done: repairing data, and judging whether a readable value makes sense.

## Decisions

| ID | Choice | Chosen option | Why | Decided by | To carry to requirements |
| --- | --- | --- | --- | --- | --- |
| PD1 | What counts as damaged data | Only what the module's own check finds, reported with its own error type | A mistake in the code stays visible | decision maker | no |
| PD2 | New fields | A test fails when a stored column has no check | Nobody has to remember it | decision maker | no |
| PD3 | Records that do not fit together | A job without its visit and a visit without a job give "not read" with a reason | Otherwise a lost job is left out silently | decision maker | no |
| PD4 | Sense of a readable value, for example a negative odometer reading | Not checked | There is no rule for it; it would be a new requirement | decision maker | no |
| PD5 | How damage is found | One check query per module in `Storage`, then the EF Core read unchanged | No hand-written reading of records | decision maker (1B) | no |
| PD6 | How reads call the check | Through one method per module that checks first and only then runs the read | See "How later queries read" | plan | no |
| PD7 | Check for PD3 | Two more conditions in the same check query | No second query | plan | no |
| PD8 | Place of the check | A separate one in `Storage` of each module | A shared project would need a change of the module rules | plan | no |
| PD9 | Reason and log | Reason: a stored record is damaged and cannot be read. Log: every damaged place as `table.column`, or the name of the PD3 condition; never a stored value. Required words and names: TD1 and TD2 in [test-plan.md](test-plan.md#decisions) | The value can be personal data | plan | no |
| PD10 | Strictness | Only the form the app writes, see "Accepted form of each column" | A looser check lets damage through | decision maker (2A) | no |

### Accepted form of each column

Everything else in the column is damaged data, also an empty value (NULL). No test can store a NULL, because all columns are `NOT NULL`; the code review looks for it in the check. Sources: the two migrations, `VisitConfiguration.cs:28-29`, `Visit.cs:46`, `JobKind.cs:6-13`, and [data types of Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/types).

| Column | SQLite type of the value | Accepted content | Damaged, for example |
| --- | --- | --- | --- |
| `MotorcycleState_Items.Id`, `History_Visits.Id`, `History_Jobs.VisitId`, `History_Jobs.ItemId` | text | 36 characters, groups of 8-4-4-4-12 joined by `-`, only `0-9` and `A-F` in upper case | lower case, braces, no hyphens, 16 bytes |
| `MotorcycleState_Items.Name` | text | any text, also empty, because `AddAsync` accepts it (`ItemList.cs:14-16`) | bytes |
| `History_Visits.Date` | text | `yyyy-MM-dd`, 10 characters, a real day from `0001-01-01` to `9999-12-31` | `2001-02-30`, `0000-01-01`, a date with a time, a number |
| `History_Visits.OdometerReading` | integer | -2147483648 to 2147483647 (`int`); a negative number is accepted (PD4) | `2147483648`, `12.5`, `abc` |
| `History_Jobs.Position` | integer | 0 to 2147483647; gaps are not checked | -1, text |
| `History_Jobs.Kind` | text | exactly `Replacement` or `Check` | `Repair`, `check`, `0`, `7` |

Upper case in identifiers is the one point that the code and the documentation do not state directly. The [official conversion of old identifiers](https://learn.microsoft.com/ef/core/what-is-new/ef-core-3.x/breaking-changes) builds them with `hex()`, which gives upper case. SQLite compares text with regard to case by default ([collation](https://learn.microsoft.com/dotnet/standard/data/sqlite/collation)), so an identifier in lower case would not be found by a query either. Step 1 of phase 1 confirms it on a saved record; if it is not so, stop and correct this table first.

### Why not through EF Core

The records are read through EF Core, as today. Only the check is SQL, because it has to see the type and content that SQLite really holds. EF Core asks for a .NET type and gets a value that is already converted: text in the odometer reading arrives as 0 (trial of the decision maker, see [review.md](review.md)).

**Rejected: value converters in the EF Core mapping.** This is the simplest variant without SQL, and every later query would get it for free. But a converter also gets the converted value, so that damage stays invisible, and it sees one value at a time, so PD3 would need a separate query anyway.

**Rejected after the review: a hand-written reader of the records** (the first version of this plan). It needs its own mapping and grouping, and SQL that grows with every query (PF5).

### How later queries read

- Each module gets one internal method in `Storage` for reading. It opens the context, runs the check query and, only when nothing is damaged, runs the read it was given. The read is ordinary EF Core LINQ, with no SQL.
- `ListAsync` of both modules uses it from this issue on. A later read, for example "when was this item last replaced or checked" in AT-1, is one more LINQ query passed to the same method.
- A change of a stored record also starts with a read through this method. Saving a new record does not read and stays as it is.
- To make it hard to miss: a comment at the `DbSet` of each context says that reads go through this method, and the code review looks for a read of the context anywhere else in `Storage`. No test stops such a read: the guard for new operations was rejected (3B).
- A new field or table adds conditions to the check query. The guard of PD2 fails until they are there.
- One damaged record stops every read of its module. This follows from the third criterion.

### Cost of every read

- One more query. It goes through all rows of the module's tables and looks up each job's visit and each visit's jobs by primary key. The cost grows with the number of records, also when the read itself needs only a few.
- Reported by the decision maker for History, not repeated here: 11 ms with 2000 visits and 6000 jobs. For the data of one person that is not noticeable.
- The check and the read are two statements without a shared transaction. A save of the app between them writes only good data. A default transaction takes the write lock, so it is not added: reading has to work on a file without write permission, as an existing test requires.
- If a table becomes large or the check slow, decide again then. Files such as invoice photos (AT-16) would make the tables heavy.

## Phases

"Full check" is as in [the plan of AT-8](../at-8/plan.md#phases). On the server the browser tests are left out and the result is reported as "without browser tests"; CI runs all.

Each phase is two commits: the red tests of the Tester, then the code and tests of the Coder. Names and details of tests belong to the test plan. Phase 2 starts when CI is green.

### Phase 1. Damaged data in History is reported

Files, by the Tester, in `tests/MotoLog.AcceptanceTests/`:
- Tests of damaged visits and jobs, and the guard for stored columns, for History (new files). `VisitStorageTests.cs`: only T7 and T8 are added.
- `LogRecorder.cs` and `HistoryHost.cs`: also keep the text and the exception of an entry, at every log level, so that a test can look for a place and for a planted value.

Files, by the Coder:
- `src/MotoLog.Modules.History/Storage/`: the check query with the method for reading, and the error type for damaged data (new, internal). `Visits.cs`: `ListAsync` passes its LINQ query, unchanged, to that method. `StorageFailure.cs`: the reason for the new error type. `HistoryContext.cs`: the comment.
- `tests/MotoLog.Modules.Tests/`: the test that a mistake in the code is not reported as damaged data (4B).

Steps:
1. Tester: save a record, look at the stored values and confirm the table of accepted forms.
2. Tester: write the red tests of the gate.
3. Tester: write the guard. It takes the tables and columns from the database file, puts bytes into one column at a time, with foreign keys off, and expects "not read" and that column in the log. A table without a row fails the guard. The list of migrations and the migration lock are left out.
4. Coder: write the check query. It returns every damaged place, not only the first, and no stored value. The names of the kinds come from `JobKind`, not from a second list.
5. Coder: write the method for reading, use it in `ListAsync`, and turn the new error type into "not read" with the reason and the log entry of PD9. The filter of `catch` accepts no other new exception.
6. Coder: write the test of PD1, run the second proofs (breaks B1 to B9 in [test-plan.md](test-plan.md#break-after-the-code)) and put the failure texts in the pull request.

Gate:
- Seen red first: an unknown kind of job ends in an exception instead of "not read".
- Each damaged value in the cases of T1 to T4 in [test-plan.md](test-plan.md#cases) gives "not read": unknown kinds, forms outside the table above in every other column, a job without its visit, a visit without a job. With several damaged places in one file, the log names all of them (T5).
- In each case the reason has the words of TD1, and is not the general "unexpected error". The log of the module names the table and column, or the PD3 condition as in TD2. No log entry holds the planted value, also not inside an exception; the tests do not look for the short values listed in TD3.
- In each case the file is the same, byte for byte, before and after the read, and after the value is put right the same running module reads the full list.
- The guard passes for every column of History. Second proofs, B1 to B3: take away the check of one column, once an ordinary one and once `History_Jobs.VisitId`, and add a column that the check does not know. The guard fails each time and names the column.
- Every kind in `JobKind` can be saved and read back (T7). A negative odometer reading and the limits of the reading and of the date are read (T8). Both tests are green at once, so they count only after B4 to B9 turned them red (TD4).
- An `InvalidOperationException` that does not come from the check leaves `ListAsync` as it is (the Coder's test). The code review confirms that the check and the method for reading have no `catch`, and that `ListAsync` catches only the errors of the database and the new type.
- The existing tests pass unchanged. Full check passes. The diff has no change in migrations, contracts, packages or project files.

Way back: revert both commits. No stored data changes; a damaged value breaks the page again.

### Phase 2. Damaged data in MotorcycleState is reported

Files: as in phase 1, for `src/MotoLog.Modules.MotorcycleState/Storage/` (`ItemList.cs`, `StorageFailure.cs`, `MotorcycleStateContext.cs` and the new files). The Tester adds tests of damaged items and extends the guard; the Coder adds the test of PD1.

Steps:
1. Tester: write the red tests of the gate and extend the guard.
2. Coder: write the check query, the method for reading and the test of PD1 as in phase 1. PD3 does not apply here.
3. Coder: run the second proofs and put the failure texts in the pull request.

Gate:
- Seen red first: an identifier that cannot be parsed ends in an exception instead of "not read".
- An identifier that cannot be parsed and bytes instead of a name each give "not read", with the same proof of reason, log, unchanged file and later read as in phase 1. An empty name is read.
- The guard passes for every column of both modules; second proof: take away the check of the name.
- The test and the review check of PD1 are as in phase 1.
- The existing page test for a list that is not read passes unchanged for both lists. Full check passes, in CI with the browser tests. The diff has no change in migrations, contracts, packages or project files.

Way back: revert both commits. History keeps its check from phase 1.

## Acceptance criteria

| Criterion | Phase | Check |
| --- | --- | --- |
| Given a stored visit has an unknown kind of job, when the visits are read, then the answer is "not read" with a reason, a log entry is written and the app keeps running. | 1 | The tests of unknown kinds; the same module reads again after the value is put right |
| Given a stored item has a value that cannot be read, when the items are read, then the answer is the same: "not read" with a reason, a log entry, and the app keeps running. | 2 | The tests of a damaged identifier and name; the existing page test |
| In both cases the data file is not changed, and no list is shown that silently leaves the damaged record out. | 1, 2 | The file compared byte for byte; the tests of PD3; the guard for every column |

## Rules and invariants touched

- **AR1, AR4, AR7:** new types are internal, each check names only its own tables, no shared code. Guard: the tests of these rules and `StoredDataOwnershipTests`.
- **AR8:** the contracts and Web do not change. Guard: the AR8 tests.
- **EF Core and SQLite only in `Storage`:** the check is there. Guard: `StorageRules`.
- **R4, a visit has at least one job:** now also checked before reading. **INV1 to INV9:** none is touched.

## Not doing

- Repairing damaged data and restoring it from a backup: AT-11.
- Showing the undamaged records next to a message; this would be a new decision.
- Checking at start-up, and checks across modules, for example a job for an item that does not exist.
- Finding a record or a last job that was removed completely; nothing in the data shows it.
- Queries for AT-1; this plan only says how they read.
- Changes in `context/`, `docs/domain/` and `docs/reviews/`: AT-40 works there.

## Risks

1. A mistake in the check query gives an `SqliteException`, so "not read" with the reason "unexpected error". The tests of a correct read catch it (phases 1 and 2).
2. The check refuses something the app writes, so good data is called damaged and all reads of the module stop; one identifier in another form is enough (accepted, 2A). The tests of saved and read records show the first case (phases 1 and 2).
3. The guard proves a check of the type for every column, not of the content. A new field with its own format also needs its own test (from AT-1 on).
4. A later read uses the context directly and goes past the check. Only the code review sees it (from AT-1 on).

## Open questions

None.

## Review log

Round 1, 2026-12-27.

| Finding | Changed or rejected | Where or why |
| --- | --- | --- |
| PF1 | changed | The check returns every damaged place, and the guard expects the damaged column in the log. Second proof also with `VisitId`: phase 1, steps 3 and 4, gate |
| PF2 | changed | "Accepted form of each column"; the gate of phase 1 has `0`, `check` and `2147483648` |
| PF3 | changed | PD9; the gate checks the reason, the place in the log and that no planted value is there; `LogRecorder.cs` keeps the text and the exception |
| PF4 | changed | Gate of both phases: no `catch` in the check and the method for reading, confirmed by the code review |
| PF5 | changed, by decision 1B | PD5 to PD7, the three sections after the table of forms, steps, gates and risks; no hand-written reader and no `FULL JOIN` |
| PF6 | changed, by decision 4B | The test of PD1 is in the Coder's files and steps; the code review guards PD1 |
| PF7 | changed, by decision 3B | PD11, its second proof and its part of the risk are removed; what remains is stated in risk 4 |
| PF8 | not changed, by decision 2A | The strict form stays and its effect is accepted: risk 2 |

Review of the test plan, 2026-12-28. The plan was also aligned with the table "Where plan.md says something else" in [test-plan.md](test-plan.md#where-planmd-says-something-else): PD9, the note on NULL, and the files, step 6 and gate of phase 1. PD1 to PD10 stay as decided.

| Finding | Changed or rejected | Where or why |
| --- | --- | --- |
| PF9 | changed in the test plan | `1.5` in `Position`: cases of T2. The gate of phase 1 refers to them; the table of accepted forms already allows only integers |
| PF10 | changed in the test plan | Text that is no identifier in both visit columns, and a date with a NUL character: cases of T2. The gate of phase 1 refers to them |
| PF11 | changed | Files of phase 1: every log level is recorded, in `HistoryHost.cs`. For phase 2 the test plan names `MotorcycleStateHost.cs` |
| PF12 | changed in the test plan | An item identifier in lower case: T9, phase 2. The table of accepted forms already refuses it |
