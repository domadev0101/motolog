# Test plan: AT-41, One damaged value in the data is reported, not a broken page

Status: Written 2026-12-28 with the answers of the decision maker of that day. Changed the same day after its review (PF9 to PF12 in [review.md](review.md)), and again when phase 1 was finished: the cases and breaks of phase 2. Changed after the code review (CF1 in [code-review.md](code-review.md)): two more identifiers in T2 and T9, B13 and B14. Both phases are in detail.

## In short

- Highest risks: a damaged value shown as a good one, good data refused so that every read of History stops, and a stored value that reaches the log.
- Phase 1 has 8 tests by the Tester. T1 to T6 must be red before the code. T7 and T8 are green at once and are ready only after the Coder's breaks B4 to B9 turned them red.
- Phase 2 adds T9, T10 and the MotorcycleState case of T6. T10 is green at once and is ready only after break B11 turned it red.
- The cases of CF1 in T2 and T9 were written after the code, so they are green at once and are ready only after B13 and B14 turned them red.
- The Coder needs the exact texts of TD1 and TD2 before writing code.
- The table "Accepted form of each column" in the plan matches what the app stores. The extreme values were not in that check; T8 stores them.
- Stays unproven: a later read that goes past the check. Only the code review can see it.

## Sources

- [plan.md](plan.md) (accepted 2026-12-27), [review.md](review.md), [research.md](research.md), [model-rules.md](../../domain/model-rules.md). `plan:N` is a line of `plan.md` as accepted.
- The issue in Linear was not read. The criteria come from `plan:129-131`; `review.md` confirms that they are word for word as in the issue.
- Step 1 of phase 1 (`plan:88`), done 2026-12-28: the existing tests `Visit_SavedThenReopened_IsUnchanged` and `Item_SavedThenReopened_IsUnchanged` saved 2 visits, 5 jobs and 2 items through the modules, and the raw values were read from their database files.
  - All identifiers: text, 36 characters, upper case. Dates: text, `yyyy-MM-dd`. Odometer readings and positions: integer. Kinds: the text `Replacement` or `Check`. Names: text.

## Risks, highest first

1. A damaged value is shown as a good one, or a damaged record is left out silently: the rider trusts a wrong history.
2. Good data is called damaged: the rider can read no visit at all, because one refusal stops every read of the module.
3. A stored value, which can be personal data, reaches the log.
4. A damaged value still ends in an exception: the page breaks without a reason.
5. The reason or the log does not say what is damaged, or names only the first place: nobody can put the data right.
6. A new column is added without a check, and risk 1 comes back unnoticed.
7. Reading changes the file.

Misuse:

- **Reaching the data of somebody else:** does not apply; the app holds the data of one person and `ListAsync` takes no identifier.
- **Data that is not what it claims to be:** this is the issue itself; T1 to T6.
- **Private data in a log or message:** T1 to T4 and T9 look for the planted value in the reason and in the whole log.
- **An expensive operation repeated without end:** the cost of one read is accepted (`plan:64-69`); no test.

## Tests

Kind **integration** means the module through its contract, with a real temporary SQLite file.

| ID | Phase | Kind | Test name | Source | Wrong solution it must catch | Author |
| --- | --- | --- | --- | --- | --- | --- |
| T1 | 1 | integration | `Visit_WithUnknownKind_IsNotRead` | criterion 1, `plan:43`, `plan:97` | The kind is checked with `Enum.TryParse`, so `0` is read as `Replacement`; or without regard to case | Tester |
| T2 | 1 | integration | `Visit_WithDamagedValue_IsNotRead` | criterion 3, PD10, `plan:38-42`, `plan:97` | Only the SQLite type is checked, so `2001-02-30` passes; or text in the odometer reading is shown as 0 | Tester |
| T3 | 1 | integration | `Job_WithoutItsVisit_IsNotRead` | criterion 3, PD3 | The lost job is left out and the other visits are shown | Tester |
| T4 | 1 | integration | `StoredVisit_WithoutJob_IsNotRead` | criterion 3, PD3 | The visit is shown with an empty list of jobs | Tester |
| T5 | 1 | integration | `SeveralDamagedPlaces_AreAllLogged` | PD9, `plan:91` | The check stops at the first damaged place | Tester |
| T6 | 1, 2 | integration | `EveryStoredColumn_WhenDamaged_IsNamedInLog` | PD2, `plan:90`, `plan:100` | A column has no check, or only the PD3 condition notices the damage | Tester |
| T7 | 1 | integration | `EveryKind_SavedThenReopened_IsUnchanged` | `plan:101`, risk 2 of the plan | The check has its own list of kinds and refuses one that the app writes | Tester |
| T8 | 1 | integration | `ExtremeValues_SavedThenReopened_AreUnchanged` | PD4, PD10, `plan:40-41`, `plan:101` | The check refuses a negative reading, or is wrong by one at a limit | Tester |
| C1 | 1, 2 | the Coder decides | the Coder names it | PD1, 4B, `plan:102` | A mistake in the code is reported as damaged data | Coder (4B) |
| T9 | 2 | integration | `Item_WithDamagedValue_IsNotRead` | criteria 2 and 3, `plan:38-39`, `plan:118`, PF12 | The check only asks whether the identifier can be parsed, so another form passes; or bytes are shown as a name | Tester |
| T10 | 2 | integration | `Item_WithEmptyName_IsReadUnchanged` | `plan:39`, `plan:118` | The check refuses an empty name that `AddAsync` accepts | Tester |

### Cases

- **T1:** `Repair`, `check`, `0`, `7`, each a separate case.
- **T2**, each a separate case:
  - `History_Jobs.ItemId`: text that is no identifier; a good identifier in lower case, in braces, without hyphens, and with a NUL character and more text at the end; 36 characters with a `G`, and 36 characters with a hexadecimal digit in the place of a hyphen (CF1).
  - `History_Visits.Id` and `History_Jobs.VisitId`, the same damage in both, so that job and visit still match and only the check of the content can see it: the identifier in lower case; text that is no identifier (PF10); the same two values of 36 characters (CF1). The log names both columns.
  - `History_Visits.Date`: text that is no date, `2001-02-30`, `0000-01-01`, a date with a time, a good date with a NUL character and more text at the end (PF10).
  - `History_Visits.OdometerReading`: text, `12.5`, `2147483648`, `-2147483649`.
  - `History_Jobs.Position`: `-1`, `1.5` (PF9), `2147483648`, text.
- **T3:** the row of a visit is removed, its job stays. **T4:** the jobs of a visit are removed, the visit stays.
- **T5:** in one file a damaged `ItemId`, a damaged odometer reading in another visit, and a visit without a job. The log has all three places.
- **T7:** the cases come from `JobKind` itself, so a new kind is covered without a change of the test.
- **T8:** the readings `-1`, `-2147483648` and `2147483647`; the dates `0001-01-01` and `9999-12-31`. Each is a separate case.
- **T6:** one case per module, each on a file with only the tables of that module.
- **T9**, each a separate case:
  - `MotorcycleState_Items.Id`: text that is no identifier; a good identifier in lower case (PF12), in braces, without hyphens, and with a NUL character and more text at the end; 36 characters with a `G`, and 36 characters with a hexadecimal digit in the place of a hyphen (CF1).
  - `MotorcycleState_Items.Name`: bytes that are readable as text, so only a check of the type can see them. Bytes that are not text are in T6.
- **T10:** an item with an empty name next to another one, saved and read after a restart.

### Notes for writing the tests

- T1 to T4 plant one damage next to an undamaged visit, in a running module, and check all of this:
  - the answer is "not read", not an exception, and the reason is as in TD1;
  - the log of the module names the place: `table.column`, or the name of TD2. T3 and T4 also check that the other name of TD2 is not in the log;
  - the planted value is not in the reason and not in any log entry of any category, also not inside an exception (TD3);
  - the file is the same, byte for byte, before and after the read;
  - after the value is put right, the same running module reads the full list.
- T9 checks the same five things for an item. Every value planted in T9 is distinctive, so it is always looked for in the log.
- T3 and T4 plant no value; they look for the identifier of the visit instead.
- The host records log entries of all levels, from `Trace` up (PF11): `HistoryHost.cs` in phase 1, `MotorcycleStateHost.cs` in phase 2.
- Each test reads the planted value back and compares it and its SQLite type before the module reads, so a failed setup shows itself.
- The NUL cases: SQLite's `length()` stops at a NUL character. Tried in SQLite 3.45.1: such a value has length 36 and matches a `GLOB` pattern of an identifier, although it has 38 bytes.
- T6 follows `plan:90`: tables and columns come from the database file, bytes go into one column at a time with foreign keys off. A table without a row fails the test. The list of migrations and `__EFMigrationsLock` are left out.
- An integer column turns text such as `12` into a number, so the planted text must not look like a number.
- Files of phase 1, all in `tests/MotoLog.AcceptanceTests/`: `DamagedVisitTests.cs` (T1 to T5), `StoredColumnTests.cs` (T6), `VisitStorageTests.cs` (T7, T8 are added, nothing else changes), `LogRecorder.cs` and `HistoryHost.cs` (access to the text and the exception of the entries).
- Files of phase 2, in the same project: `DamagedItemTests.cs` (T9), `ItemStorageTests.cs` (T10 is added, nothing else changes), `StoredColumnTests.cs` (T6 gets the module as a case), `MotorcycleStateHost.cs`, and `DamagedData.cs`: planting a value and the comparisons, moved there from `DamagedVisitTests.cs` and used by both phases. The cases and comparisons of T1 to T6 for History stay the same.
- No new package and no new contract are needed.

### Seen red

- **T1 to T6, by the Tester, before the code.** Some cases end in an exception today, others are read as good data. Both mean that the behaviour is missing. A failure while the damage is planted is not a red test.
- **T7 and T8 are green at once,** because saving and reading good data already works. They are ready only after B4 to B9.
- **T9 and the MotorcycleState case of T6, by the Tester, before the code of phase 2,** in the same way as T1 to T6.
- **T10 is green at once,** like T7 and T8. It is ready only after B11.
- **The cases of CF1 in T2 and T9 are green at once,** because the check already works. They are ready only after B13 and B14.

## Break after the code

The Coder makes these breaks in the finished code of the phase, B1 to B9 in phase 1, B10 to B12 in phase 2, and B13 and B14 after the code review in both modules, one at a time, runs the named test, puts the failure text in the pull request and undoes the break. The tests are not touched. If the named test stays green, stop and tell the Tester.

| ID | Break | Must turn red |
| --- | --- | --- |
| B1 | Take away the check of one ordinary column | T6, naming that column |
| B2 | Take away the check of `History_Jobs.VisitId` | T6, naming that column |
| B3 | Add a column that the check does not know | T6, naming that column |
| B4 | The check accepts only `Replacement` | T7, case `Check` |
| B5 | The check has a list written by hand, `Replacement` and `Check`, and `JobKind` gets a new member `Adjustment` | T7, case `Adjustment` |
| B6 | The check accepts odometer readings only from 0 up | T8, cases `-1` and `-2147483648` |
| B7 | The check refuses `2147483647` (`<` instead of `<=`) | T8, case `2147483647` |
| B8 | The check refuses the day `0001-01-01` | T8, case `0001-01-01` |
| B9 | The check refuses the day `9999-12-31` | T8, case `9999-12-31` |
| B10 | Take away the check of the name of an item (`plan:119`) | T6, case `MotorcycleState`, naming `MotorcycleState_Items.Name`; and T9, the case of the name |
| B11 | The check refuses an empty name | T10 |
| B12 | The check of the identifier of an item also accepts lower case | T9, case lower case |
| B13 | In each module, for every identifier column: the condition `Id = upper(Id)`, with the name of the column, in place of the `GLOB` pattern. The checks of type and length stay | Both cases of CF1: in T2 for `ItemId` and for `Id` with `VisitId`, in T9 for `Id` |
| B14 | In each module, for every identifier column: a `GLOB` pattern that accepts `0-9`, `A-F` or a hyphen in each of the 36 places. The checks of type and length stay | The case with a digit in the place of a hyphen: in T2 for `ItemId` and for `Id` with `VisitId`, in T9 for `Id`. The case with `G` stays green |

PD3 does not apply to phase 2: an item has no other record of the module that it must fit. The existing page test for a list that is not read stays unchanged (`plan:121`).

## Not tested and why

- **An empty value (NULL):** all columns are `NOT NULL`, so the database refuses to store it. The code review looks for it in the check.
- **A later read that goes past the check:** no guard, by decision 3B; the code review (`plan:60`).
- **No `catch` in the check and in the method for reading:** the code review (`plan:102`).
- **The time of the check:** accepted by the decision maker with the measurement in `plan:67`.
- **The page for "not read":** the existing component test covers it; it is not repeated here.
- **Is the reason clear to the rider?** One look by a person at the text in the pull request.

## Decisions

| ID | Decision | Decided by | To carry to requirements |
| --- | --- | --- | --- |
| TD1 | The reason for damaged data contains the words `stored record` and `damaged`. The rest of the sentence is free | decision maker, 2026-12-28 | no |
| TD2 | When records do not fit together, the log contains exactly `job without its visit` or `visit without a job` | decision maker, 2026-12-28 | no |
| TD3 | The planted value is looked for in the log and the reason only when it is distinctive. `0`, `7`, `check` and `-1` are left out, because they can be there for another reason; `12.5` and `1.5` too | Tester; for `0`, `7` and `check` shown to the decision maker, no objection | no |
| TD4 | T7 and T8 are proven by the Coder's breaks B4 to B9. T10 is proven in the same way by B11, and the cases of CF1 by B13 and B14 | decision maker, 2026-12-28; B11 added by the Tester | no |

## Where plan.md says something else

The Tester does not change the plan. These are for its author. The rows about phase 1 are already in the plan (its review log, 2026-12-28); the last row, about phase 2, is new.

| Place | plan.md now | This test plan |
| --- | --- | --- |
| `plan:29`, `plan:98` | The reason says that a stored record is damaged; no required words | TD1 names the words |
| `plan:29`, `plan:98` | The log has "the name of the PD3 condition"; the names are not given | TD2 gives them |
| `plan:98` | In each case no log entry holds the planted value | Not checked for the short values of TD3 |
| `plan:79-81` | Of the existing test files only `LogRecorder.cs` changes | `HistoryHost.cs` changes too, and `VisitStorageTests.cs` gets T7 and T8 |
| `plan:97` | A shorter list of damaged values | T2 adds more forms from the plan's own table, `Position`, and the NUL character; T5 adds several damages at once |
| `plan:93`, `plan:100` | Second proofs only for the guard | B4 to B9 are added for T7 and T8 |
| `plan:101` | Every kind and a negative reading | T8 adds the limits of the reading and of the date |
| `plan:34` | An empty value (NULL) is damaged data | True, but no test can store one; the code review checks it |
| `plan:118`, `plan:119` | An identifier that cannot be parsed and bytes in the name; one second proof, for the name | T9 adds the other forms from the plan's own table; B11 and B12 are added |

None of these changes a decision PD1 to PD10.

## Open questions

None.
