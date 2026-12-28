# Review: product and domain documents, 2026-12-22

Files: context/interview.md, context/prd.md, docs/domain/ (context-map.md, model-rules.md, motolog.es.md, corpus.md), docs/adr/0001 and 0002.
Followed: brake fluid from the manual, through an invoice, to the current state on the phone without coverage; a misread invoice noticed a week later.

## In short

The split into four models and ADR 0002 hold together. Some gaps could show a due point too late or lose an agreement with the mechanic; close them before due points and agreements are built. The expert has answered all questions of this review.

## Contradictions and gaps (most serious first)

| ID | What does not fit, and what goes wrong | Where | Change |
| --- | --- | --- | --- |
| D1 | P4 and INV4 count from "the most recent job", whatever its kind. A replacement on 2026-10-15 and a check on 2027-10-15 would move the replacement from 2028 to 2029. AC7.6 counts a replacement from the last replacement. | motolog.es.md:92, model-rules.md:60 vs prd.md:115 | model-rules, event storming |
| D2 | "No data" appears only when neither a replacement nor a check is known. Brake fluid with a check only has nothing to count its replacement from and can look current. | model-rules.md:63 vs prd.md:115, prd.md:132 | PRD, model-rules |
| D3 | Any matching job closes an agreement, whatever its date. A 2022 invoice from the history import would close "replace pads on 2027-04-01"; pads judged by the mechanic then have no due point. | motolog.es.md:94, prd.md:147 vs prd.md:93 | PRD, model-rules, event storming |
| D4 | A visit correction carries the corrected reading, not a corrected date. With a misread year the visit's reading stays "newest" and can overstate the km left. | model-rules.md:83, context-map.md:104 vs prd.md:29 | model-rules, context map, PRD |
| D5 | A misread rule in the manual's list cannot be corrected before it counts. AC19.2 and AC19.3 record a brake fluid job before brake fluid reaches the item list (only after confirmation). | prd.md:228-232 vs model-rules.md:101, context-map.md:75, motolog.es.md:111 | PRD, model-rules, context map |
| D6 | Agreement "check pads", the mechanic replaces them: another kind of job, so the agreement stays open and later shows new pads as overdue. | model-rules.md:58 vs motolog.es.md:105 | PRD, model-rules |
| D7 | R9 shows only items with a rule or an agreement; AC8.1, AC8.2 and AC10.3 also require pads and tyres judged by the mechanic or by wear. | prd.md:132 vs prd.md:126-127, prd.md:151 | PRD |
| D8 | A booking holds a date but no items, so Reminders cannot stop the "book a visit" reminders for the booked item only (AC12.3). | model-rules.md:146-149 vs prd.md:174 | model-rules |
| D9 | The PRD allows confirming an invoice without coverage; ADR 0002 excludes it. The ADR notes this, the PRD is not yet corrected. | prd.md:278 vs 0002-work-without-coverage.md:56, :65 | PRD |
| D10 | Corpus quotes C85, C87, C88 and C91 no longer match the PRD text; the event storming still says the PRD lists the mechanic as a rule source. | corpus.md:91-97, motolog.es.md:121 vs prd.md:26 | corpus, event storming |

## Decisions of the expert (2026-12-22)

1. A check is known but no replacement date (D2): what is shown? (a) "no data" for the replacement only, next to the check's due point; (b) "no data" for the whole item.
   **Decision: a.**
2. Which job may close an agreement (D3)? (a) only one dated on or after the day the agreement was made; (b) any, after the app asks to confirm.
   **Decision: a.** The agreement therefore has to keep the day it was made.
3. Does a replacement close an agreement to check (D6)? (a) yes; (b) no, she closes it herself.
   **Decision: a.** A check still does not close an agreement to replace.
4. May rows of the manual's list be corrected and removed before confirmation (D5)? (a) yes; (b) no, rules are corrected only after it.
   **Decision: a.**
5. May the date of a confirmed visit be corrected (D4)? (a) yes, and the correction carries the date; (b) no, it is checked only before confirmation.
   **Decision: a.**
6. When is an agreement closed after a visit correction, given decisions 2 and 3? (a) only while a job exists that fulfils it, by kind and date; (b) as C185 words it.
   **Decision: a.** An agreement is closed only while a job exists that fulfils it, counting kind and date; this is checked anew after every correction. **It replaces C185.**

## What decision 6 changes (for the authors)

- Replace the C185 wording in INV2 and section 8 (model-rules.md:58, :184), P24 and event 41 (motolog.es.md) and the context map; check R20 (prd.md:238) against it.
- Any fulfilling job keeps the agreement closed, not only one in the visit that closed it.
- The open point at model-rules.md:196 and context-map.md:133 should no longer apply: the last remaining replacement and check, with their dates, are enough to decide.
- Record all six decisions in the corpus. D5 also needs the order in AC19.2 and AC19.3 fixed.

## Checked and fine

- Module dependencies agree in ADR 0001, the context map and the model rules.
- Offline scope of ADR 0002 matches R9, R11 and R22; its risks for the phone's copy are listed there as open.
- "Newest date, then higher reading" agrees across the PRD and the domain documents.
- A sample of more than 10 quotes from the interview and the PRD matches, except those in D10.

## Round 2, 2026-12-27

Files: context/ and docs/domain/, the corrected places and what they touch, read as they are now (no diff against main was seen). Decisions 9 and 10 and C211 are newer than round 1 and take precedence.
Followed: an agreement made on the day of a visit, a later replacement, a correction of that visit's date, through the PRD, event storming, context map and model rules.

### In short

D1 to D7, D9 and D10 are closed; D8 stays open on purpose as HS21. The example runs the same way in all four documents. New: DF1 (safety, decided below, not yet in the documents) and DF2 (minor).

### Round 1 findings (line numbers as of 2026-12-27)

| ID | Status | Where |
| --- | --- | --- |
| D1 | closed | prd.md:114, AC7.11 to AC7.13; motolog.es.md:95; model-rules.md:63 |
| D2 | closed | prd.md:28, :141, AC9.10, AC9.11; model-rules.md:66 |
| D3 | closed | prd.md:159, AC10.10, AC10.11; motolog.es.md:97; model-rules.md:61 |
| D4 | closed | prd.md:258, AC20.6, AC20.7; model-rules.md:162; context-map.md:104 |
| D5 | closed | prd.md:245, AC19.2 to AC19.7; model-rules.md:64; motolog.es.md:25-28 |
| D6 | closed | prd.md:41, AC10.8, AC10.9; model-rules.md:61 |
| D7 | closed | prd.md:141, AC9.12 |
| D8 | open, on purpose (HS21) | model-rules.md:204; context-map.md:133; AC12.3 (prd.md:191) unchanged |
| D9 | closed | prd.md:96, :304, AC6.10, AC6.11 |
| D10 | closed | corpus.md:92, :94, :95, :98 and C206 to C209; motolog.es.md:124 |

### The example

Brake pads judged by the mechanic. On 2026-10-15 a check and the agreement "check pads on 2026-12-15"; the invoice of that visit leaves it open (AC10.11, P6, INV2). A replacement recorded with 2026-12-10 closes it (AC10.8). Its date is corrected to 2026-10-10: the agreement opens again, and on 2027-01-10 its date 2026-12-15 has passed (prd.md:258, motolog.es.md:115, context-map.md:104, model-rules.md:162). Correcting the date of the 2026-10-15 visit instead does not move the day the agreement was made (C211).

### New findings

| ID | What does not fit, and what goes wrong | Where | Change |
| --- | --- | --- | --- |
| DF1 | An agreed date "appears as the item's next due point", but an item can have an inspection rule and a replacement rule. Coolant replacement due 2027-04-01 and "check coolant on 2027-06-01": read literally, the later date hides the replacement until it has passed. Round 1 did not report this. | prd.md:159 vs prd.md:26, AC7.6 (prd.md:121); model-rules.md:61 | PRD, model-rules, event storming |
| DF2 | The correction carries "the last remaining replacement and the last remaining check", without saying what each holds (event storming mentions only dates). Without the odometer reading a km due point cannot be counted, and MotorcycleState cannot ask History (AR2). | model-rules.md:162, motolog.es.md:161 vs model-rules.md:83 | model-rules, event storming, context map: date, odometer reading, visit identifier |

### Decision of the expert (2026-12-27)

DF1. Does an agreement move only the due point of its own kind of job? (a) yes; (b) no, the agreed date replaces both.
**Decision: a, in both directions.** An agreement moves only the due point of the kind of job it is about. An agreement to check leaves the replacement's due point visible; an agreement to replace leaves the check's due point visible.

For the authors: record the decision in the interview's "Later answers" and in the corpus; word it in R10 with a criterion for each direction, then in the PRD glossary (Agreement), INV2, P5 and the context map. Decisions 3 and 9 on which job fulfils an agreement stay as they are.

### Checked and fine

- Closing and reopening an agreement agree in R10, R20, P6, P24, the context map and INV2.
- The changes that decision 6 asked for are in place.
- Quotes C192 to C201 match the interview notes, C204 to C210 the PRD.
- Q17 to Q20 and HS21 to HS25 are open on purpose and not reported. Code and the AT-8 plans were not checked.
