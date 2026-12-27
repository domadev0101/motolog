# Plan review: AT-41, One damaged value in the data is reported, not a broken page

- Issue: AT-41. Reviewed: [plan.md](plan.md) with [research.md](research.md), against the code on `feat/at-41-damaged-data`
- Date: 2026-12-27. Round: 1

## Verdict

**Ready after changes.** The acceptance criteria are copied word for word and both phases can be reverted, but the gates let wrong implementations pass, and decision 1B changes how the data is checked.

## Findings

### PF1 (major): the guard cannot prove the checks of `History_Visits.Id` and `History_Jobs.VisitId`
- Evidence: `plan.md:82`, `:93`. Bytes in either column break the match of job and visit, so the PD3 check answers "not read" without any check of that column.
- Breaks: the second proof "take away the check of one column; the guard fails" cannot succeed for these two. Holds also with 1B.
- Settle: the guard also asserts which column was reported in the log. Effort: quick.

### PF2 (major): the gate passes with wrong checks of content
- Evidence: `plan.md:31`, `:90`, `:116`; `research.md:44`. A kind `"0"` passes `Enum.TryParse` with `IsDefined` as `Replacement`; the test with `"7"` does not catch it. No test puts an integer outside the range of `int`. PD10 names "one fixed format" but does not give it.
- Breaks: a damaged value can be shown as a good one, and the Tester has to guess the format and the range.
- Settle: write the formats and ranges into PD10 (decision 2A) and add those two cases to the gate. Effort: quick.

### PF3 (major): no gate checks the reason or the log of PD9
- Evidence: `plan.md:30`, `:90`; `tests/MotoLog.AcceptanceTests/LogRecorder.cs:35` keeps only category and level; `Visits.cs:61` logs the whole exception.
- Breaks: the general "unexpected error" reason passes, and a stored value, which may be personal data, can reach the log, for example through an inner `FormatException`.
- Settle: the gate asserts a reason for a damaged record, table and column in the log, and no planted value in it. Effort: quick.

### PF4 (major): the test of a mistake in the code does not reach the check
- Evidence: `plan.md:92`. A fault can be injected before the read, for example by the context factory.
- Breaks: a reader or check with `catch (Exception)` that reports everything as damaged passes, against PD1.
- Settle: the gate says that the reader and the check have no `catch`, and the code review checks it. Effort: quick.

### PF5 (major): a simpler design was not weighed
- Evidence: `plan.md:27-29`, `:35-54`; the reads today at `Visits.cs:45-56` and `ItemList.cs:36-40`.
- Breaks: hand-written mapping and grouping, and a rule for all later queries, that the issue does not need.
- Settle: one check query per module, then the EF Core read unchanged. Effort: think. **Decided: 1B.**

### PF6 (major): the gate test of PD1 is in the Coder's project
- Evidence: `plan.md:72`, `:103`; `CLAUDE.md`, "Layout": `MotoLog.Modules.Tests` holds the Coder's tests, which are not read-only for the Coder.
- Breaks: the Coder could change the gate of their own code.
- Settle: **decided: 4B.**

### PF7 (minor): PD11 is more than the issue needs
- Evidence: `plan.md:32`, `:93`, `:153`. Neither the issue nor a decision of the decision maker asks for it, and it does not see a query inside an existing operation.
- Settle: **decided: 3B.**

### PF8 (minor): PD10 can stop reading of data that can be understood
- Evidence: `plan.md:31`, `:53`. One identifier in another form stops every read of the module, and repair is not in this issue.
- Settle: **decided: 2A**, this is accepted.

## Decisions of the decision maker, 2026-12-27

| # | Decision | To change in the plan |
| --- | --- | --- |
| 1B | A check query, then the EF Core read unchanged (PD5) | Rewrite PD5 to PD7, "Why not through EF Core", "How later queries read", "Cost of every read", the steps and gates of both phases, risks 1 and 4 |
| 2A | Only the form the app writes (PD10) | Write the formats and ranges into PD10 |
| 3B | No guard for new operations | Remove PD11 and its second proof |
| 4B | The PD1 test is the Coder's; code review guards PD1 | Move the test from the Tester's files to the Coder's in both phases and name the review check |

Reported by the decision maker for 1B, not verified by the Reviewer: on a trial SQLite database the query found damage in every column of History, a job without its visit and a visit without a job, and reported nothing on good data. With 2000 visits and 6000 jobs it took 11 ms. Text in the odometer reading is read as 0.

Open: PF1 to PF4, for the author of the plan, before phase 1. No open question for the decision maker.

## Checked and fine

- The three acceptance criteria against the issue; PD1 to PD4 against the decisions in the research.
- Both reads and both `StorageFailure` classes are as the research says.
- No change of data, migrations or contracts is planned; reverting a phase is enough.
- Only the trial page reads the lists, and it already shows "not read".

## Not checked

- Nothing was run: SQLite conversions, `FULL JOIN` and the trial of 1B were not reproduced.
- The trial of 1B, as reported, covers History only. The check of MotorcycleState was not tried.
- A second independent review is not asked for: the planned change only reads stored data. The risk for private data is PF3.
