# Code review: AT-41, One damaged value in the data is reported, not a broken page

**Current verdict: Ready (round 2, commit `4741059`). Round 1 below is kept as written.**

- Issue: AT-41. Commit: `bbaf7afcf5697c2da6db4d88935abeff765cc121`. Date: 2026-12-28. Round: 1
- Local gates: GREEN, without browser tests. CI for this commit: build-and-test: success

## Verdict

**Not ready.** No wrong behaviour of the reads was found, but no test would fail if the check of the characters and hyphens of an identifier broke (CF1).

## What changes for the user of the app

- A damaged stored value, or a job and visit that do not fit together, gives "The data cannot be opened" with a reason, instead of a broken page.
- The log names the damaged column or condition, without the stored value.
- One damaged record stops every read of its module. The data file is not changed.

## Acceptance criteria

Test files are in `tests/MotoLog.AcceptanceTests/`, code is in `src/`.

| Criterion | Code | Test | Result |
| --- | --- | --- | --- |
| Unknown kind of job: "not read", reason, log, app runs | `MotoLog.Modules.History/Storage/CheckedRead.cs:47-48`, `Visits.cs:61-65`, `StorageFailure.cs:23-31` | `DamagedVisitTests.cs:25` (T1) | met |
| Item value that cannot be read: the same | `MotoLog.Modules.MotorcycleState/Storage/CheckedRead.cs:26-30`, `ItemList.cs:45` | `DamagedItemTests.cs:22` (T9), `StoredColumnTests.cs:27` (T6) | met, test gap CF1 |
| File not changed, no list that leaves a damaged record out | both `CheckedRead.RunAsync`; History `CheckedRead.cs:50-54` | `DamagedVisitTests.cs:69`, `:96`, `:117` (T2 to T4), `DamagedItemTests.cs:22` | met, test gap CF1 |

## Serious findings

### CF1 (S1, S5): nothing shows it when the accepted characters or hyphen places of an identifier are not checked

- **What is wrong:** PD10 accepts only `0-9` and `A-F`, in groups of 8-4-4-4-12. No case plants a value of 36 characters that breaks only this.
- **Evidence:** `DamagedVisitTests.cs:48-55` and `DamagedItemTests.cs:15-19` have a short text, lower case, braces, no hyphens and a NUL character. T6 plants only bytes.
- **How it fails:** a check of "36 bytes and `Id = upper(Id)`" in place of the `GLOB` passes these tests. Then `GGGGGGGG-0000-4000-8000-000000000003` passes the check, EF Core cannot parse it, the filter of `ListAsync` does not catch that error, and the page breaks.
- **What would settle it:** the Tester adds to T2 and T9 two values of 36 characters: one with `G`, one with a hexadecimal digit in the place of a hyphen. They are green at once, so each counts after a break of the check turned it red. No change of the code is expected.
- **Effort:** quick.
- **Decision (decision maker, 2026-12-28):** fix now, the Tester adds the cases.

## Minor findings

| ID | Where | Remark | Effort | Proposal | Decision |
| --- | --- | --- | --- | --- | --- |
| M1 | `MotoLog.Modules.History/Visit.cs:38-48`, `Storage/VisitConfiguration.cs:29`, History `CheckedRead.cs:47-48` | `TryRecord` does not check the kind. `(JobKind)7` is saved as `7` and reported as saved; after that no visit can be read. No screen can send it today (`StorageCheckRecords.razor:147`). | think | new issue | Accepted as a criterion in AT-1: a save with an unknown kind is refused (decision maker, 2026-12-28) |
| M2 | `MotoLog.Modules.MotorcycleState/Storage/CheckedRead.cs:29-30` | A name stored as text with bytes that are not valid UTF-8 passes the check and would be shown with replacement characters. The plan accepts any text. | quick | reject | Rejected (decision maker, 2026-12-28) |

## What was checked and found fine

- Conditions of both checks, by reading: type, NULL, NUL character, limits of the numbers, days that do not exist, kinds, both PD3 conditions. No damaged value passes them, apart from M2.
- Good data: no valid value that the app writes is refused. The one saved value that is refused is the invalid kind of M1.
- PD1: neither `CheckedRead.cs` has a `catch`. Both `ListAsync` catch only `SqliteException`, `DbUpdateException` and `DamagedDataException`.
- No other read of a `DbSet` in the `Storage` folders goes past the check.
- Each check names only the tables of its own module. The reason and the exception carry no stored value.

## Files outside the plan, and planned files that are missing

None found. The diff has no change in migrations, contracts, packages or project files.

## Not checked

- Nothing was run. The behaviour of SQLite and EF Core described in CF1, M1 and M2 comes from reading the code and knowledge of the libraries.
- The breaks B1 to B12: their evidence is in the pull request and is checked by the maintainer.
- Whether the Coder's commits left the Tester's tests unchanged: the evidence gives one diff for all commits. The diff shows no weakened test.
- The mutation report lists no survivor in either `CheckedRead.cs`; it does not show whether the SQL conditions were mutated.
- The browser tests did not run locally; CI is reported as green.
- AT-1 was not read, so it is not confirmed that the criterion of M1 is written there.

## Next

- Tester: CF1. No package for the Coder.
- A person: write the criterion of M1 into AT-1.
- Then new evidence for the new commit, and round 2 checks only CF1 and what it touches.

## Round 2

- Issue: AT-41. Commit: `47410597302722675e06686631f6fb65f0b02893`. Date: 2026-12-28
- Local gates: GREEN, without browser tests. CI for this commit: build-and-test: success
- Scope: CF1 and what it touches: the new cases of T2 and T9, and B13 and B14 in the test plan.

### Verdict

**Ready.** CF1 is closed. No new findings.

### What was checked

By reading; test files are in `tests/MotoLog.AcceptanceTests/`.

- The two new values are 36 characters in upper case: one with `G` as the first character, one with `0` in the place of the first hyphen. The type, the length in bytes and upper case do not reject them; only the check of the characters and hyphens does.
- T2 has both for `History_Jobs.ItemId` (`DamagedVisitTests.cs:54-55`) and for `History_Visits.Id` with `History_Jobs.VisitId` (`:59-60`). T9 has both for `MotorcycleState_Items.Id` (`DamagedItemTests.cs:20-21`).
- For the pair of visit columns the log has to name both (`DamagedVisitTests.cs:80`, `:91`), so a break of only one of the two checks also turns the test red.
- B13 and B14 (`test-plan.md:121-122`) fit the cases and the patterns in both `CheckedRead.cs`: under B14 the case with `G` stays green and the case with the digit turns red.

### Limit of the proof

The cases damage only the first character and the first hyphen. A mistake in one other place of the pattern would not be seen. CF1 did not ask for this, and the patterns of both modules are correct as written.

### Reported by the user, not checked in this review

- `src/` has not changed since `bbaf7af`.
- The code commits (`0aa95ec`, `62e6001`) did not touch the acceptance or architecture tests.
- B13 in both modules turned both new cases red. B14 in both modules turned the case with the digit red and left the case with `G` green. Both breaks were undone and the whole set was green. The failure texts were not seen.
- The criterion of M1 is written in AT-1.

### Next

No package for the Tester or the Coder from this review.
