# Plan: AT-41, One damaged value in the data is reported, not a broken page

Status: Proposed, 2026-12-27

- Research: [research.md](research.md). Source: finding M3 in [the code review of AT-8](../at-8/code-review.md)
- Decision records: [ADR 0001](../../adr/0001-model-boundaries.md), [ADR 0002](../../adr/0002-work-without-coverage.md). Model rules: [model-rules.md](../../domain/model-rules.md)
- Route: full, because two modules change

## In short

- After the last phase, one damaged value in the data of History or MotorcycleState gives "not read" with a reason and a log entry. The app keeps running and the file is not changed.
- Phase 1: History, with the riskier part: records that do not fit together. Phase 2: MotorcycleState.
- Each module reads its tables in one place, which checks every stored value. Later queries use the checked records, not SQL of their own.
- A mistake in the code is never reported as damaged data.
- To accept with this plan: PD5 to PD11, chosen by the plan.
- Biggest risk: a mistake in the hand-written SQL gives "not read" with the reason "unexpected error", as any database error does today.
- Not done: repairing data, and judging whether a readable value makes sense.

## Decisions

| ID | Choice | Chosen option | Why | Decided by | To carry to requirements |
| --- | --- | --- | --- | --- | --- |
| PD1 | What counts as damaged data | Only what the module's own check of a stored value finds, reported with its own error type | A mistake in the code stays visible | decision maker | no |
| PD2 | New fields | A test fails when a stored column has no check | Nobody has to remember it | decision maker | no |
| PD3 | Records that do not fit together | A job without its visit and a visit without a job give "not read" with a reason | Otherwise a lost job is left out silently | decision maker | no |
| PD4 | Sense of a readable value, for example a negative odometer reading | Not checked | There is no rule for it; it would be a new requirement | decision maker | no |
| PD5 | How the stored values are read | One hand-written `SELECT` per module, values taken as SQLite holds them | See "Why not through EF Core" | plan | no |
| PD6 | How later queries read | From the checked records of the module, filtered in memory | See "How later queries read" | plan | no |
| PD7 | Check for PD3 | A `FULL JOIN` of visits and jobs in the same `SELECT` | No second query, so no save can fall between two reads | plan | no |
| PD8 | Place of the check | A small copy in `Storage` of each module | A shared project would need a change of the module rules | plan | no |
| PD9 | Reason and log | Reason: a stored record is damaged and cannot be read. Log: table and column, never the value | The value can be personal data | plan | no |
| PD10 | Strictness | Only the form the app writes itself: identifier and date as text in one fixed format, number as an integer in range, kind by its exact name | A looser check lets damage through, for example the kind "7" | plan | no |
| PD11 | New read operations | The guard also fails when a contract gets an operation that it does not know as reading or writing | Otherwise a new query could go past the check unseen | plan | no |

### Why not through EF Core

The check has to see what SQLite really holds: the type and the content. SQLite ties the type to the value, not to the column, and a read as `object` returns that type ([data types](https://learn.microsoft.com/dotnet/standard/data/sqlite/types)). EF Core asks for a .NET type, so the value is converted before our code sees it.

**Rejected: a value converter for each property in the EF Core mapping.** It is the simplest variant that keeps PD1: the converter checks the value and throws our error, and every LINQ query gets the check without any SQL. That is a real advantage. Reasons against it:

1. It gets the value already converted. By the assumptions in the research, a text in the odometer column arrives as 0 and bytes in a name arrive as some text. The damage is then invisible, and the guard of PD2 cannot work for every column.
2. To see the odometer reading as text, the mapping of the column has to change. That can require a migration; this was not checked.
3. It sees one value at a time, so PD3 needs a separate query anyway.

Saving stays in EF Core, and so do the tables and migrations. **If the red tests of phase 1 show that reason 1 is wrong, stop and return to the decision maker:** the converter is then the better choice.

### How later queries read

- Each module has one internal reader in `Storage`. It is the only place that reads the module's tables, and the only place with SQL for them. It returns whole checked records.
- A later query, for example "when was this item last replaced or checked" in AT-1, takes the records from the reader and filters them with ordinary LINQ in memory. It has no SQL and no check of its own.
- A new field adds one column to the `SELECT` and one check. A new table adds one `SELECT` to the reader, not one to every query.
- A change of a stored record also starts from the reader, not from an EF Core query. Saving a new record does not read and stays as it is.
- One damaged record stops every query of that module. This follows from the third criterion: no answer may leave it out silently.
- Limit: every query reads all records of the module. This suits the data of one person. Files such as invoice photos (AT-16) must not go through the reader. If reading becomes noticeably slow, the reader gets a filter as a parameter; the check stays in it.

### Cost of every read

- History: still one query. `FULL JOIN` looks up the jobs of each visit by the primary key, which starts with `VisitId`, and then goes once more through the jobs to find those without a visit. The added work grows with the number of jobs.
- MotorcycleState: no added query or pass.
- Both: one check per value in memory. For the data of one person this should not be noticeable; it was not measured.

## Phases

"Full check" is as in [the plan of AT-8](../at-8/plan.md#phases): restore in locked mode, build with `-warnaserror`, all tests, each with exit code 0. On the server the browser tests are left out and the result is reported as "without browser tests". CI runs all.

Each phase is two commits: the red tests of the Tester, then the code of the Coder. Names and details of the tests belong to the test plan. The next phase starts when CI is green.

### Phase 1. Damaged data in History is reported

Files, by the Tester:
- `tests/MotoLog.AcceptanceTests/`: tests of damaged visits and jobs, and the guard for stored columns, for History.
- `tests/MotoLog.Modules.Tests/`: the test that a mistake in the code is not reported as damaged data. The module's internals are already visible there.

Files, by the Coder, in `src/MotoLog.Modules.History/Storage/`:
- A new reader of visits with their jobs, a new check of stored values, and a new error type for damaged data. All internal.
- `Visits.cs`: `ListAsync` uses the reader; `RecordAsync` does not change.
- `StorageFailure.cs`: the new error type is a known failure with its own reason.

Steps:
1. Tester: write the red tests of the gate and record what each damaged column gives today. This answers the assumptions of the research.
2. Tester: if text in the odometer reading is already refused today and bytes in a text column too, stop (see "Why not through EF Core").
3. Tester: write the guard. It takes the tables and columns from the database file, puts bytes instead of the value into one column at a time, with foreign keys off, and expects "not read". A table without a row fails the guard. The list of migrations and the migration lock are left out.
4. Coder: write the reader with one constant `SELECT` and `FULL JOIN`, over the connection of the module's own context. If SQLite does not support the join, stop and ask.
5. Coder: check every value by PD10, and a missing visit or job by PD3. Only these checks throw the new error type.
6. Coder: turn the new error type into "not read" with the reason and the log entry of PD9. No other exception is added to the filter.
7. Coder: run the second proofs of the gate and put the failure texts in the pull request.

Gate:
- Seen red first: an unknown kind of job ends in an exception instead of "not read".
- Each of these gives "not read" with a reason and a log entry of the module: a kind that is an unknown name; the kind "7"; an identifier and a date that cannot be parsed; text in the odometer reading; a job without its visit; a visit without a job.
- In each case the file is the same, byte for byte, before and after the read, and after the value is put right the same running module reads the full list.
- An `InvalidOperationException` that does not come from the check leaves `ListAsync` as it is. Second proof: catch every exception in `ListAsync`; this test fails.
- The guard passes for every column of History. Second proofs: take away the check of one column, and add a column that the reader does not know; the guard fails both times and names the column. Add an operation to the contract; the guard fails and names it.
- The existing tests of History pass unchanged, above all a visit read back unchanged with its jobs in order. Full check passes.
- The diff has no change in migrations, contracts, packages or project files.

Way back: revert both commits. No stored data changes; a damaged value breaks the page again.

### Phase 2. Damaged data in MotorcycleState is reported

Files, by the Tester:
- `tests/MotoLog.AcceptanceTests/`: tests of damaged items; the guard also covers MotorcycleState.
- `tests/MotoLog.Modules.Tests/`: the test of a mistake in the code, for this module.

Files, by the Coder, in `src/MotoLog.Modules.MotorcycleState/Storage/`:
- A new reader of items, check of stored values and error type, as in phase 1.
- `ItemList.cs`: `ListAsync` uses the reader; `AddAsync` does not change. `StorageFailure.cs`: as in phase 1.

Steps:
1. Tester: write the red tests of the gate and extend the guard.
2. Coder: write the reader, the check and the answer as in phase 1. There is no join here.
3. Coder: run the second proofs and put the failure texts in the pull request.

Gate:
- Seen red first: an identifier that cannot be parsed ends in an exception instead of "not read".
- An identifier that cannot be parsed and bytes instead of a name each give "not read" with a reason and a log entry; the file is unchanged, and the module reads again after the value is put right.
- The guard and the test of a mistake in the code pass for both modules, with the same second proofs as in phase 1.
- The existing page test for a list that is not read passes unchanged for both lists: the page shows the reason and no lists.
- Full check passes, in CI with the browser tests. The diff has no change in migrations, contracts, packages or project files.

Way back: revert both commits. History keeps its check from phase 1.

## Acceptance criteria

| Criterion | Phase | Check |
| --- | --- | --- |
| Given a stored visit has an unknown kind of job, when the visits are read, then the answer is "not read" with a reason, a log entry is written and the app keeps running. | 1 | The tests of an unknown name and of "7"; the same module reads again after the value is put right |
| Given a stored item has a value that cannot be read, when the items are read, then the answer is the same: "not read" with a reason, a log entry, and the app keeps running. | 2 | The tests of a damaged identifier and name; the existing page test |
| In both cases the data file is not changed, and no list is shown that silently leaves the damaged record out. | 1, 2 | The file compared byte for byte; the tests of a job without its visit and a visit without a job; the guard for every column |

## Rules and invariants touched

- **AR1, AR7:** no shared code between modules and no new dependency. Guard: the tests of these rules.
- **AR4:** new types are internal, and each reader names only its own tables. Guard: the AR4 tests and `StoredDataOwnershipTests`.
- **AR8:** the contracts and Web do not change. Guard: the AR8 tests.
- **EF Core and SQLite only in `Storage`:** the readers are there. Guard: `StorageRules`.
- **R4, a visit has at least one job:** now also checked at reading. Guard: phase 1.
- **Invariants INV1 to INV9:** none is touched.

## Not doing

- Repairing damaged data and restoring it from a backup: AT-11.
- Showing the undamaged records next to a message: the third criterion asks for no silent gap, and a partial list would be a new decision.
- Checking the data at start-up, and checks across modules, for example a job for an item that does not exist.
- Queries for AT-1; this plan only says how they read.
- Changes in `context/`, `docs/domain/` and `docs/reviews/`: AT-40 works there.

## Risks

1. A mistake in the SQL gives an `SqliteException`, so "not read" with the reason "unexpected error", not "damaged". It is in the log but does not break the page. The tests of a correct read catch it (phases 1 and 2).
2. The check is stricter than what the app writes, so good data is called damaged. The existing tests of a record read back unchanged show it (phases 1 and 2).
3. The guard proves that every column has a check of its type, not that the content is checked. A new field with its own format also needs its own test (from AT-1 on).
4. A later query uses EF Core directly and goes past the reader. PD11 makes a new contract operation visible, but only a review sees such a query inside an existing operation (from AT-1 on).

## Open questions

None that blocks a phase.

## Review log

No review yet.
