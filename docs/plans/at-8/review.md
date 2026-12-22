# Plan review: AT-8, Foundation: Recorded data survives a restart

- Issue: AT-8
- Reviewed file: [plan.md](plan.md)
- Date: 2026-12-22
- Round: 1

## Verdict

**Ready after changes.** No blocker, but three checks would also pass with a wrong implementation or do not prove what the plan says they prove.

## Findings

### F1 (major): nothing checks that a visit and its jobs are saved as one whole

- Wrong: the only failure test makes the database file read-only, so it fails before the first write (`plan.md:122`, `:129`).
- Evidence: step 2 requires one whole (`plan.md:120`); `docs/domain/model-rules.md:109` says "one visit as a whole".
- Breaks: code that saves the visit and then the jobs separately passes every gate and can leave a visit without jobs.
- Settles it: a test where writing the second job fails and neither the visit nor any job is stored, seen red with two separate saves.

### F2 (major): the checks for "data outside the repository" miss wrong wiring

- Wrong: phase 4 adds `*.db` to `.gitignore` (`plan.md:144`), so `git status` (`:167`) lists no database even when it lies inside the repository. `DefaultLocation_IsOutsideTheRepository` (`:178`) covers only the default.
- Breaks: a `Program.cs` that does not use `StorageLocation`, or a relative `Storage:DataDirectory`, passes the gates and fails the fourth acceptance criterion.
- Settles it: check the path the started app really uses; refuse a folder inside the repository; say in manual step 6 where the database file is.

### F3 (major): the shared save trial goes around AR4

- Wrong: the trial uses internals of both modules (`plan.md:76`, `:113`, `:124`). In production History can use only the contract of MotorcycleState (`docs/domain/model-rules.md:32`), and the plan puts no way to pass a connection and transaction into a contract (`plan.md:24`).
- Breaks: the trial proves that SQLite can do it, not that the modules can. Option 1 of AT-3 is not shown to stay possible, and risk 1 (`plan.md:202`) may not show up.
- Settles it: run the trial through the contracts, or state that this part stays unproven until AT-3.

### F4 (minor): the vulnerability gate of phase 1 does not cover everything

- Evidence: only the test project references a package in phase 1, and only SQLite (`plan.md:46-48`, `:65`).
- Breaks: `dotnet list package` does not see `Microsoft.EntityFrameworkCore.Design` or the `dotnet-ef` tool, so the gate passes without checking them.
- Settles it: reference Design where the gate can see it, and check the tool separately.

### F5 (minor): the second ownership test is never seen red

- Evidence: the red proof covers only the table prefix test (`plan.md:123`, `:130`).
- Breaks: the test that a module works on a file with only its own tables, which covers reading (third acceptance criterion), may pass without checking anything.
- Settles it: a red run with a temporary read of the other module's table.

### F6 (minor): the plan is out of date against AT-1

- Evidence: open question 1 says AT-1 has no criterion about a failed save (`plan.md:210`); AT-1 now has one ("From the planning of AT-8"). AT-1 does not mention removing the trial page, which `plan.md:191` assigns to it.
- Breaks: the expert is asked a settled question, and the removal of the trial page is tracked nowhere in the issue.
- Settles it: drop the question; add the removal to AT-1.

## Questions (not findings: from knowledge of EF Core and SQLite, not checked)

- Q1: Can the read-only test leave `-wal` or `-shm` files read-only, so that saving stays broken after `chmod u+w`?
- Q2: Can the EF Core migration lock table, shared by both modules, block the start after an interrupted migration?

## Decisions for the expert

1. F3: should the plan show the shared save through the contracts now, or do you accept that option 1 of AT-3 stays unconfirmed?
2. The plan says AT-9 should be done early (`plan.md:203`), but AT-1 waits only for AT-8. Should AT-9 come before AT-1?

## Checked and fine

- The four acceptance criteria are word for word as in AT-8.
- Architecture tests, `Program.cs`, packages and CI match what the research and the plan say about them.
- No new dependency between modules, and no change to existing tests or CI, is planned.

---

# Round 2 (last), 2026-12-22

Line numbers below refer to the corrected plan.

## Verdict

**Ready after changes.** One gap is left: a failed read after start-up.

## Closed

- F1, F2, F4, F5: closed in the changed places of the plan.
- F3: closed by the expert's decision; the shared save within AR4 stays unproven until AT-3.
- F6: closed; AT-1 has both criteria and waits for AT-8 and AT-9, and AT-9 waits for AT-8.
- E2, E3 (from outside this report): closed. E1: closed for start-up, the rest is F7.

## New finding

### F7 (major): a failed read after start-up is not handled

- Wrong: the plan covers a failure at start-up (`plan.md:75`, `:129`) and during a save (`:76`), not during a read of the lists. The result types are only saved or not saved, ready or not ready (`:28`).
- Evidence: the expert decided that missing access must not look like an empty database (`plan.md:21`). The lists are read after every save (`:127`).
- Breaks: an implementation that returns an empty list on a read error, or lets the page crash, passes every gate (`plan.md:80-86`, `:132-135`).
- Settles it: a list can answer "not read" with a reason, and the page then shows "The data cannot be opened" instead of the lists. A module test on a file damaged after start-up and a page test, both seen red first.

## Decision for the expert

F7: add it to the plan now (recommended, because AT-1 builds on these contracts) or move it to AT-1 knowingly. There is no third round.
