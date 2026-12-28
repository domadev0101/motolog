# PRD: MotoLog, a motorcycle service log

Status: reviewed by expert; updated 2026-12-22 with the expert's answers from Event Storming, model design and model rules; updated 2026-12-27 with her decisions of 2026-12-22 to 2026-12-27 (list of changes at the end of section 7)
Source: context/interview.md; docs/domain/corpus.md (C numbers); decisions marked "expert, 2026-12-22" were given in the PRD update session; the most important are in the corpus as C202 to C205. "Decision 1" to "decision 11" are the numbered rows of "Later answers" in context/interview.md.

All dates, odometer readings, invoice numbers and amounts in the acceptance criteria are fake sample values chosen for illustration. Where a criterion uses a number from the interview (e.g. 6,000 km, 2 years, 3 weeks) the source is given in the requirement.

## 1. Problem

The rider keeps her motorcycle's service history on a handwritten sheet copied from invoices, kept in a folder at home, and the manufacturer's schedule in the owner's manual. When she is at the workshop or on a trip without the folder she cannot answer the mechanic ("when were the pads replaced?", "are we replacing the fluids too?") and has to go home and call back. The sheet is incomplete, nothing reliably reminds her of deadlines, and a missed deadline is a safety risk ("a motorcycle does not forgive mistakes").

## 2. Users and goals

- The rider (the only user, the only rider of the motorcycle): always know the current state of the motorcycle, at the workshop and on the road: what was done and when, and what has to be done and when, so that no deadline is missed.

## 3. Glossary

| Term | Meaning (expert's definition) |
| --- | --- |
| Service book / owner's manual | The manufacturer's plan. Contains the periodic maintenance schedule. A plan, not a record of work done. |
| Periodic maintenance schedule | Table in the manual: item; pre-ride check column; frequency in multiples of 1,000 km (columns 1, 12, 24, 36, 48); an annually column that applies after 48,000 km; a periodic replacement column with time-based intervals (e.g. coolant every 3 years, brake fluid every 2 years). |
| Annually | One year after the item was last actually done. Checked in October means next due in October, even if the season starts in April. |
| Check, clean, adjust, lubricate or replace if necessary | The action the manual gives for many items (e.g. fuel line, coolant). The deadline is for an inspection; replacement only if needed. |
| Item | A part, fluid or task the history and deadlines refer to (e.g. engine oil, brake fluid, coolant, brake pads, tyres, fuel line, roadworthiness test). |
| Item list | The items the app knows. Created from the manual's schedule table and confirmed by the rider once (R19); before confirming she can correct and remove its rows (decision 4); she can extend it; items from invoices are only suggestions she confirms (C133, C134, C159, C160). |
| Rule | How an item's next due point is found: a distance interval, a time interval, or both (then whichever comes first), counted from the last time the item was done, with a source (manufacturer, own rule, law). One item can have an inspection rule and a separate replacement rule. The inspection rule is counted from the later of the last replacement and the last check, the replacement rule only from the last replacement (decision 10). The manual's rules are adopted when the item list is confirmed. The mechanic's recommendations are not recorded; the mechanic appears only in agreements (C127, C128, C162). |
| Due point | The target odometer reading and/or date at which an item is next due. |
| No data | Shown for a rule that has nothing to be counted from: for a replacement rule when no replacement is known, even if a check is; for an inspection rule when neither a replacement nor a check is known. Never looks current (C179; decisions 1 and 10). |
| Latest known odometer reading | The reading with the newest date, from any source (invoice, visit recorded by hand, noted reading, season mark), whatever the order of adding; with the same date, the higher reading wins (C144, C171; expert, 2026-12-22). |
| Visit | One occasion on which work was done on the motorcycle (her workshop, ASO, a testing station, any other mechanic), with a date, odometer reading and list of jobs. It has at least one job, and the order of its jobs is part of it (decisions 7 and 8). Normally created from an invoice; may have no invoice and no cost; can be corrected after it was recorded, including its date (C120, C122, C163; decision 5). |
| Invoice | The document of a visit; carries the odometer reading; recognised by invoice number and workshop, possibly also the date (C49, C139). |
| Job | One piece of work in a visit: replacement, check, installation, repair or upgrade of an item. |
| Check (job) | The item was inspected; result may be "still fine". Not the same as a replacement: a check never counts as a replacement, while a replacement also counts as a check when the next check is worked out (decision 10). |
| Target odometer reading | The odometer reading at which she must be back for a replacement. |
| Season | The riding season. Not fixed; depends on the weather. Starts when she marks it. |
| Big inspection | End-of-season inspection before winter storage, so she can ride out in spring without booking the mechanic first. A normal workshop visit with more jobs than usual (C145, C146). |
| Pre-trip / post-trip inspection | Mechanic's check before a long trip (pads, fluids, chain tension) and after it (bolts, wear). |
| Roadworthiness test | Legal test at a vehicle testing station, not at the mechanic. Now yearly, counted from the last test. |
| ASO | Authorised dealer service. After the warranty used only for accessory installation. |
| Agreement with the mechanic | A decision to do or check a job on a different date than its rule says (e.g. bundle with the big inspection, move to the start of the season to spread costs, "come back in two months and we'll check the pads"). Any item may be deferred. It moves only the due point of the kind of job it is about: an agreement to check leaves the replacement's due point visible, an agreement to replace leaves the check's due point visible (decision 11). That the rule's due point has passed (the date or the odometer reading, whichever has passed) stays visible until the job is done. It keeps the day it was made and is closed only while a job exists that fulfils it (C113, C126, C129; decisions 2, 6 and 9). |
| Job that fulfils an agreement | A job for the same item, dated later than the day the agreement was made, and of the right kind: a replacement for an agreement to replace; a check or a replacement for an agreement to check (decisions 3 and 9). |
| Trip plan | A planned trip with dates and planned km (C147). |
| Cost of the motorcycle | Workshop service (labour and parts), fuel, insurance, roadworthiness test, accessories, riding gear and clothing, cleaning and care, garage and parking, road tolls. In the yearly overview every visit counts as workshop service (C143). |

## 4. Requirements

### R1. Overview of the last time each item was done
- Priority: Must
- Source: N1; S2, S3, S7
- Description: The rider can see, for each item, when and at which odometer reading it was last replaced and, separately, when it was last checked. The order in which visits were added does not matter.
- Acceptance criteria:
  - AC1.1 Given brake fluid was replaced on 2026-10-15 at 52,300 km and on 2024-10-10 at 41,000 km, when the rider opens the overview, then brake fluid shows last replaced on 2026-10-15 at 52,300 km.
  - AC1.2 Given brake pads were replaced on 2025-04-12 at 44,800 km and checked with the result "still fine" on 2026-10-15 at 52,300 km, when the rider opens the overview, then brake pads show last replaced on 2025-04-12 at 44,800 km and last checked on 2026-10-15 at 52,300 km.
  - AC1.3 Given no job has ever been recorded for coolant, when the rider opens the overview, then coolant shows that no replacement or check is recorded.
  - AC1.4 Given brake fluid shows last replaced on 2026-10-15, when the rider adds a visit from 2023-05-10 with "brake fluid replaced", then brake fluid still shows last replaced on 2026-10-15.

### R2. Full history of visits
- Priority: Must
- Source: N1, N6, N7; S9; C122; decision 8 (expert, 2026-12-25, `stated`)
- Description: The rider can see every recorded visit with its date, odometer reading, place, jobs and cost. The jobs of a visit are shown in the order in which they were recorded. A visit may have no cost (C122).
- Acceptance criteria:
  - AC2.1 Given a visit on 2026-06-02 at 48,900 km at the independent workshop with the job "engine oil replaced" costing 350 PLN, when the rider opens the history, then that visit shows date 2026-06-02, 48,900 km, the independent workshop, "engine oil replaced" and 350 PLN.
  - AC2.2 Given the visit from AC2.1 is the last oil change, when the rider looks up engine oil, then she can see that the last oil change cost 350 PLN.
  - AC2.3 Given a visit on 2026-07-10 at 50,100 km at the independent workshop with the job "chain tension: check, still fine", without an invoice and without a cost, when the rider opens the history, then that visit shows date 2026-07-10, 50,100 km, the independent workshop and the job, and shows no cost.
  - AC2.4 Given a visit on 2026-10-15 was recorded with the jobs "engine oil: replacement", "brake pads: check, still fine" and "brake fluid: replacement" in this order, when the rider opens that visit later, then it shows the three jobs in exactly this order.

### R3. Search the history
- Priority: Must
- Source: N6
- Description: The rider can find visits and jobs by a word.
- Acceptance criteria:
  - AC3.1 Given a visit at ASO on 2025-05-20 with the job "quickshifter installed" and 9 other visits without that word, when the rider searches for "quickshifter", then exactly the ASO visit from 2025-05-20 is found.

### R4. Record a visit by hand
- Priority: Should
- Source: N6; S8; C120, C121, C122, C186; decision 7 (expert, 2026-12-24 and 2026-12-25, `stated`)
- Description: A visit is normally created from a confirmed invoice (R6). The rider records a visit by hand only when there is no invoice: a visit without an invoice (e.g. the mechanic checked the chain tension, did nothing, issued no invoice and she paid nothing), or to give the last replacement or check of an item that shows "no data" (R9). A visit recorded by hand has a date, odometer reading, place and one or more jobs, each with an item, a kind (replacement, check, installation, repair, upgrade), an optional result for checks, and an optional cost. A visit without any job is refused and the app says why. What she enters when she does not know the exact date or odometer reading is open (Q10).
- Acceptance criteria:
  - AC4.1 Given no visits are recorded, when the rider records a visit on 2026-10-15 at 52,300 km at the independent workshop with "brake fluid: replacement" and "brake pads: check, still fine", then the history shows one visit with these two jobs.
  - AC4.2 Given the visit from AC4.1 is recorded, when the rider opens the overview (R1), then brake fluid shows last replaced on 2026-10-15 and brake pads show last checked on 2026-10-15 while their last replacement is unchanged.
  - AC4.3 Given a roadworthiness test on 2026-09-01 at 51,700 km at a testing station costing 100 PLN, when the rider records it, then the history shows it as a visit at a testing station with a cost of 100 PLN.
  - AC4.4 Given brake fluid has the rule "replacement every 2 years" and shows "no data", when the rider records by hand a visit on 2025-09-20 at 47,000 km with "brake fluid: replacement" and no cost, then brake fluid no longer shows "no data" and its next due point is 2027-09-20.
  - AC4.5 Given no invoice exists for a visit on 2026-07-10, when the rider records it by hand with "chain tension: check, still fine" and leaves the cost empty, then the visit is recorded without a cost.
  - AC4.6 Given no visits are recorded, when the rider tries to record a visit on 2026-07-10 at 50,100 km at the independent workshop without any job, then the visit is refused, she is told that a visit needs at least one job, and the history contains no visit.

### R5. Keep the invoice with the visit
- Priority: Must
- Source: N8; S8, S9
- Description: The rider can attach a photo of the invoice to a visit and view it later.
- Acceptance criteria:
  - AC5.1 Given the rider attached an invoice photo to the visit of 2026-06-02, when she opens that visit later, then she can view the invoice photo.

### R6. Invoice data without retyping
- Priority: Must
- Source: N8, N11; S8; migration of the whole past history; C139, C158, C159, C175, C182, C191; decision 7 (expert, 2026-12-24 and 2026-12-25, `stated`)
- Description: The rider adds a photo of an invoice and gets its date, odometer reading, list of jobs, prices of the individual items and total without typing them. She reviews the data and can correct or fill it in; nothing is saved until she confirms. While reviewing she matches each invoice line to an item: the app suggests an item and she confirms or changes it; a line that matches no item gives a suggested new item, which is added to the item list only when she confirms it (C158, C159). The same invoice (same invoice number and workshop, possibly also the date, Q15) does not create a second visit; this is checked when the photo is added and again when she confirms, because two copies can wait for review and the number may have been misread (C175, C182). The whole past history will be brought in this way, in any order. Invoices always carry an odometer reading (expert); if one is not read, she fills it in while reviewing. An invoice confirmed without any job is refused and the app says why (decision 7). Adding and confirming an invoice needs mobile coverage; without it both are unavailable and the app says why, and the invoice waits for the network (C191).
- Acceptance criteria:
  - AC6.1 Given a photo of an invoice dated 2026-06-02 at 48,900 km listing "engine oil" 250 PLN and "oil filter" 100 PLN, total 350 PLN, when the rider adds the photo, then she is shown date 2026-06-02, 48,900 km, the two items with 250 PLN and 100 PLN, and total 350 PLN without having typed any of these values.
  - AC6.2 Given the data from AC6.1 is shown and not yet confirmed, when the rider opens the history, then no visit from 2026-06-02 is in it.
  - AC6.3 Given the data from AC6.1 is shown with the odometer reading 49,800 km, when the rider changes it to 48,900 km and confirms, then the history shows the visit with 48,900 km.
  - AC6.4 Given the invoice from AC6.1 was added and confirmed, when the rider adds a photo of the same invoice again, then the history still contains exactly one visit from that invoice.
  - AC6.5 Given an invoice photo from which no odometer reading was read, when the rider reviews the data, then the odometer reading is shown as empty and she can enter 48,900 km before confirming, after which the visit shows 48,900 km.
  - AC6.6 Given an invoice under review with the line "DOT 4 fluid replacement" and the item list contains brake fluid and coolant, when the rider matches the line to brake fluid and confirms the invoice, then the visit shows the job "brake fluid: replacement" and the overview (R1) shows brake fluid last replaced on the invoice date.
  - AC6.7 Given an invoice under review with the line "chain kit" and no item "chain kit" on the item list, when the rider reviews the invoice, then she is offered "chain kit" as a new item, and the item list contains it only after she confirms it.
  - AC6.8 Given two photos of invoice FV/2026/0612 from the independent workshop are both waiting for review, when the rider confirms the first and then the second, then the second is recognised as the same invoice at confirmation and the history contains exactly one visit from invoice FV/2026/0612.
  - AC6.9 Given the history contains invoice FV/2026/0612 from the independent workshop and a new photo of it was read as FV/2026/0621, when the rider corrects the number to FV/2026/0612 and confirms, then no second visit is recorded.
  - AC6.10 Given the phone has no mobile coverage, when the rider wants to add a photo of an invoice, then adding is unavailable and she is told that it needs the network.
  - AC6.11 Given the data from AC6.1 is under review and the phone has lost mobile coverage, when the rider wants to confirm it, then confirming is unavailable, she is told that it needs the network, and once coverage has returned she can confirm that invoice and the history shows the visit of 2026-06-02.
  - AC6.12 Given an invoice under review dated 2026-06-02 at 48,900 km without any job, when the rider confirms it, then it is refused, she is told that a visit needs at least one job, and the history contains no visit from 2026-06-02.

### R7. Deadline rules per item
- Priority: Must
- Source: N3; S4, S5, S12, S14, S15; C127, C128, C162; decision 10 (expert, 2026-12-27, `accepted`)
- Description: When the rider confirms the item list from the manual (R19), the manual's rules are adopted and count at once. She chooses a rule for an item only when she wants a different one (e.g. her own rule, or the law for the roadworthiness test) (C162). A rule has a distance interval, a time interval, or both; with both, the item is due at whichever comes first (C128). It is counted from the last time the item was done (wherever it was done) and has a source (manufacturer, own rule, law). The mechanic's recommendations are not recorded (C127). One item can have a separate inspection rule and replacement rule. A replacement also counts as a check: the next check is counted from the later of two dates, the last replacement or the last check. A check never moves the next replacement (decision 10). The overview (R1) still shows the last recorded replacement and the last recorded check separately.
- Acceptance criteria:
  - AC7.1 Given the own rule "engine oil replacement every 6,000 km" and the last oil change at 50,000 km, when the rider looks at engine oil, then its next due point is 56,000 km.
  - AC7.2 Given the rule "fuel line check annually" (source: manufacturer) and the last check on 2026-10-15, when the rider looks at the fuel line, then its next due point is 2027-10-15.
  - AC7.3 Given the rule "brake fluid replacement every 2 years" (source: manufacturer) and the last replacement on 2026-10-15, when the rider looks at brake fluid, then its next due point is 2028-10-15.
  - AC7.4 Given the rule "roadworthiness test every year" and the last test on 2027-06-19, when the rider looks at the roadworthiness test, then its next due point is 2028-06-19.
  - AC7.5 Given the rule "fuel line check annually", a check on 2026-04-10 and another check on 2026-10-15, when the rider looks at the fuel line, then its next due point is 2027-10-15, not 2027-04-10.
  - AC7.6 Given coolant has the rules "check annually" and "replacement every 3 years", the last check on 2026-10-15 and the last replacement on 2025-10-10, when the rider looks at coolant, then it shows the next check on 2027-10-15 and the next replacement on 2028-10-10.
  - AC7.7 Given the own rule "engine oil every 6,000 km" and the last oil change at 50,000 km at her workshop, when the rider records an oil change at 54,000 km by another mechanic during a trip, then engine oil's next due point is 60,000 km.
  - AC7.8 (illustrative values; the expert named no item) Given the air filter has the rule "replacement every 12,000 km or 2 years" and was last replaced on 2025-05-01 at 44,000 km, and the latest known odometer reading is 55,000 km, when the rider opens the current state on 2027-05-10, then the air filter is shown as overdue, although 1,000 km are left by distance.
  - AC7.9 Given the confirmed item list from the manual has "brake fluid replacement every 2 years", the rider has chosen no rule for brake fluid, and brake fluid was last replaced on 2026-10-15, when she looks at brake fluid, then its next due point is 2028-10-15 with the source manufacturer.
  - AC7.10 Given the situation from AC7.9, when the rider chooses the own rule "brake fluid replacement every year", then brake fluid's next due point is 2027-10-15.
  - AC7.11 Given coolant has the rules "check annually" and "replacement every 3 years", was replaced on 2026-10-15 and no check of it is recorded, when the rider looks at coolant, then it shows the next check on 2027-10-15 and the next replacement on 2029-10-15.
  - AC7.12 Given coolant has the rules from AC7.11, was checked on 2026-04-10 and replaced on 2026-10-15, when the rider looks at coolant, then it shows the next check on 2027-10-15, not 2027-04-10.
  - AC7.13 Given the situation from AC7.11, when the rider records a visit on 2027-10-10 with "coolant: check, still fine", then coolant shows the next check on 2028-10-10 and the next replacement still on 2029-10-15.

### R8. Items judged by the mechanic or by wear, without a deadline
- Priority: Must
- Source: N4; S6; tyres and pads answers in the interview notes
- Description: An item (e.g. brake pads, tyres) can be marked as judged by the mechanic or by wear. It shows no due point unless an agreement (R10) gives it one.
- Acceptance criteria:
  - AC8.1 Given brake pads are marked as judged by the mechanic and were last checked "still fine" on 2026-10-15, when the rider opens the current state (R9), then brake pads show no due date and no target odometer reading, and show that the mechanic judges them.
  - AC8.2 Given tyres are marked as judged by wear and were last replaced on 2025-05-01, when the rider opens the current state on 2031-05-01, then tyres show no due point and are not shown as overdue.

### R9. Current state of the motorcycle
- Priority: Must
- Source: N2; S1, S11; success criterion; C144, C148, C171, C179; expert, 2026-12-22; decision 1 (expert, 2026-12-22, `accepted`); decisions 10 and 11 (expert, 2026-12-27, `accepted`); review of 2026-12-22, D7
- Description: The rider can see each item with a rule, each item with an agreement and each item judged by the mechanic or by wear (R8). For an item with a rule or an agreement she sees its next due point, separately for the check and for the replacement if it has both, and how much is left until then, based on the latest known odometer reading and today's date; a judged item without an agreement shows no due point, only who or what judges it. Overdue items stand out from the others. An item with a rule but without a known last replacement or check shows "no data", separately from the current items, and never looks current, until she gives when it was last done (R6 or R4) (C179). When a check is known but no replacement, the replacement rule shows "no data"; if the item also has an inspection rule, this stands next to the check's due point (decision 1). When a replacement is known but no check, nothing is missing, because the replacement counts as a check (decision 10, R7). The latest known odometer reading is the one with the newest date from any source: invoices, visits recorded by hand, noted readings (R11) and season marks (R17), whatever the order in which they were added; with the same date, the higher reading wins (C144, C171; expert, 2026-12-22). The current state can be viewed without mobile coverage (C148; expert, 2026-12-22).
- Acceptance criteria:
  - AC9.1 Given engine oil is due at 56,000 km and the latest odometer reading is 54,500 km, when the rider opens the current state, then engine oil shows target odometer reading 56,000 km and 1,500 km left.
  - AC9.2 Given brake fluid is due on 2028-10-15 and today is 2028-10-01, when the rider opens the current state, then brake fluid shows due date 2028-10-15 and 14 days left.
  - AC9.3 Given engine oil is due at 56,000 km and the latest odometer reading is 56,400 km, when the rider opens the current state, then engine oil shows that it is overdue by 400 km.
  - AC9.4 Given engine oil is overdue and brake fluid is not, when the rider opens the current state, then engine oil is visibly distinguished from brake fluid.
  - AC9.5 Given brake fluid has the rule "replacement every 2 years" and no replacement or check of brake fluid is recorded, when the rider opens the current state, then brake fluid shows "no data", separately from the current items, and shows no due date and no time left.
  - AC9.6 Given the reading 54,500 km noted on 2027-03-20, when the rider adds and confirms an invoice dated 2024-05-10 at 41,000 km, then the current state still uses 54,500 km.
  - AC9.7 Given the reading 54,500 km noted on 2027-03-20 and a visit on 2027-03-20 at 54,620 km, when the rider opens the current state, then it uses 54,620 km.
  - AC9.8 Given the reading 63,000 km noted on 2027-11-01 and the end of the season marked on 2027-11-05 at 63,200 km, when the rider opens the current state, then it uses 63,200 km.
  - AC9.9 Given the current state shows engine oil with 1,500 km left and the phone has no mobile coverage, when the rider opens the current state, then she sees engine oil with target odometer reading 56,000 km and 1,500 km left.
  - AC9.10 Given coolant has the rules "check annually" and "replacement every 3 years", was checked on 2026-10-15 and no replacement of it is recorded, when the rider opens the current state on 2027-01-10, then coolant shows the next check on 2027-10-15 and, next to it, "no data" for the replacement.
  - AC9.11 Given brake fluid has only the rule "replacement every 2 years", was checked on 2026-10-15 and no replacement of it is recorded, when the rider opens the current state on 2027-01-10, then brake fluid shows "no data" for the replacement, and shows no due date and no time left.
  - AC9.12 Given brake pads are judged by the mechanic, tyres are judged by wear, neither has an agreement, and engine oil is due at 56,000 km, when the rider opens the current state, then it contains engine oil, brake pads and tyres, and brake pads and tyres show no due point.

### R10. Agreements with the mechanic set a due point
- Priority: Must
- Source: N3; S4, S5, S15; C113, C126, C129; decisions 2, 3 and 6 (expert, 2026-12-22, `accepted`); decisions 9 and 11 (expert, 2026-12-27, `accepted`)
- Description: The rider can record an agreement that an item will be checked or replaced on a given date (e.g. "come back in two months and we'll check the pads", "pads at the start of the season"). Any item may be deferred; the app does not block an agreement (C126). The agreed date then appears as the item's next due point for that kind of job only; the due point of the other kind stays visible (decision 11). An agreement to check leaves the replacement's due point visible, and an agreement to replace leaves the check's due point visible. The app clearly shows that the due point of the rule for the agreed kind of job has passed (the date or the odometer reading, whichever has passed), until the job is done, also through winter storage (C113, C129). The agreement keeps the day it was made (decision 2). It is closed only while a job exists that fulfils it: a job for the same item, dated later than the day the agreement was made, and of the right kind. An agreement to replace is fulfilled only by a replacement; an agreement to check is fulfilled by a check or a replacement (decisions 3, 6 and 9). A job from the day the agreement was made, or from an earlier day, does not close it, whenever its invoice is added. While the agreement is closed, the item goes back to its rule, or to "judged by the mechanic" if it has none (confirmed by the expert). What a visit correction does to an agreement is in R20. Until R17 exists, "start of the season" is entered as an approximate date. How an agreement "at the big inspection" gets its date is open (Q14), and so is how to close or withdraw an agreement when no job is done (Q17).
- Acceptance criteria:
  - AC10.1 Given brake pads are judged by the mechanic and the rider records the agreement "check brake pads on 2027-04-01", made on 2027-02-01, when she opens the current state, then brake pads show due date 2027-04-01 for a check.
  - AC10.2 Given brake fluid is due on 2026-12-15 by its rule and the replacement was done early during the big inspection on 2026-10-15, when the rider records that visit, then brake fluid's next due point is 2028-10-15.
  - AC10.3 Given the agreement from AC10.1, made on 2027-02-01, when the rider records a visit on 2027-04-01 with "brake pads: check, still fine", then the agreement is closed and brake pads show no due point and show that the mechanic judges them.
  - AC10.4 Given brake fluid is due on 2026-12-15 by its rule and the rider recorded the agreement "replace brake fluid on 2027-04-01", made on 2026-10-15, when she opens the current state on 2027-01-10, then brake fluid shows due date 2027-04-01 and also shows that the rule's due date 2026-12-15 has passed.
  - AC10.5 Given the situation from AC10.4, with the agreement made on 2026-10-15, when the rider records a visit on 2027-04-01 with "brake fluid: replacement", then the agreement is closed, brake fluid no longer shows a passed rule date, and its next due point is 2029-04-01.
  - AC10.6 Given engine oil is due at 56,000 km by its rule, when the rider records the agreement "replace engine oil on 2027-04-15", then the agreement is recorded without being refused and engine oil shows due date 2027-04-15.
  - AC10.7 Given engine oil is due at 56,000 km by its rule, the agreement "replace engine oil on 2027-04-15" is recorded and the latest known odometer reading is 56,400 km, when the rider opens the current state on 2027-03-20, then engine oil shows due date 2027-04-15 from the agreement and also shows that the rule's due point 56,000 km has passed by 400 km.
  - AC10.8 Given the agreement from AC10.1, made on 2027-02-01, when the rider records a visit on 2027-04-01 with "brake pads: replacement", then the agreement to check is closed and brake pads show no due point and show that the mechanic judges them.
  - AC10.9 Given the situation from AC10.4, when the rider records a visit on 2027-04-01 with only "brake fluid: check, still fine", then the agreement to replace stays open, and brake fluid still shows due date 2027-04-01 and that the rule's due date 2026-12-15 has passed.
  - AC10.10 Given brake pads are judged by the mechanic and the agreement "replace brake pads on 2027-04-01" was made on 2027-02-01, when the rider adds and confirms an invoice dated 2022-05-10 with "brake pads: replacement", then the agreement stays open and brake pads show due date 2027-04-01.
  - AC10.11 Given brake pads are judged by the mechanic and the agreement "check brake pads on 2026-12-15" was made on 2026-10-15, when the rider adds and confirms the invoice dated 2026-10-15 with "brake pads: check, still fine", then the agreement stays open and brake pads show due date 2026-12-15.
  - AC10.12 Given the agreement from AC10.11, made on 2026-10-15, when the rider records a visit on 2026-10-16 with "brake pads: check, still fine", then the agreement is closed and brake pads show no due point.
  - AC10.13 Given coolant has the rules "check annually" and "replacement every 3 years", was last replaced on 2024-04-01 and last checked on 2026-10-15, and the agreement "check coolant on 2027-06-01" was made on 2027-02-01, when the rider opens the current state on 2027-03-20, then coolant shows the next check on 2027-06-01 and the next replacement still on 2027-04-01.
  - AC10.14 Given coolant has the rules from AC10.13, was last replaced on 2024-04-01 and last checked on 2026-05-10, and the agreement "replace coolant on 2027-10-15" was made on 2027-02-01, when the rider opens the current state on 2027-03-20, then coolant shows the next replacement on 2027-10-15 and the next check still on 2027-05-10.

### R11. Note the odometer reading quickly
- Priority: Must (changed from Could; expert, 2026-12-22: without a current reading R9 shows a wrong "km left")
- Source: N9, N11; S10; C148, C150; expert, 2026-12-22
- Description: The rider can note the current odometer reading in one fixed place, also during a short loss of mobile coverage. She expects to do this about once a week. After noting it she sees which items are now overdue. Without coverage the current state (R9) is recalculated immediately after noting (C150).
- Acceptance criteria:
  - AC11.1 Given the latest odometer reading is 54,000 km, when the rider notes 54,500 km on 2027-03-20, then the current state (R9) uses 54,500 km.
  - AC11.2 Given the phone has no mobile coverage, when the rider notes 54,500 km, then the reading is not lost and is still the latest reading after coverage returns.
  - AC11.3 Given engine oil is due at 56,000 km and brake fluid is not overdue, when the rider notes 56,400 km, then she is shown that engine oil is overdue, and brake fluid is not in that list.
  - AC11.4 Given the phone has no mobile coverage, engine oil is due at 56,000 km and the latest reading is 54,000 km, when the rider notes 55,200 km, then the current state immediately shows engine oil with 800 km left, without coverage.

### R12. "Book a visit" reminder
- Priority: Could
- Source: N5; S2, S5
- Description: Before an item's due point the rider is reminded to book a workshop visit, with reminders growing more frequent as the due point approaches, until she marks the visit as booked and enters its date. Reminders must never be annoying. The concrete days in AC12.1 and AC12.2 are the expert's illustration, not a fixed rule; the rhythm and the behaviour for distance-based due points are open (see Q1, Q2).
- Acceptance criteria:
  - AC12.1 (illustration) Given brake fluid is due on 2028-10-15 and no visit is booked, when the date is 2028-09-24 (3 weeks before), then the rider receives a reminder to book a visit for brake fluid.
  - AC12.2 (illustration) Given no visit is booked, when the due point comes closer, then the interval between reminders gets shorter (e.g. every 3 days, then every 2 days, then daily in the last week).
  - AC12.3 Given the rider marks the visit as booked for 2028-10-10, when the next reminder day comes, then no further "book a visit" reminder is sent for brake fluid.
  - AC12.4 Given any reminder rhythm, when a day passes, then the rider never receives the same reminder more than once that day (expert: hourly reminders would be annoying).

### R13. Reminders before a booked visit
- Priority: Could
- Source: N5
- Description: For a booked visit the rider is reminded before it and can stop further reminders. The times below are the expert's example.
- Acceptance criteria:
  - AC13.1 Given a visit is booked for 2028-10-10 at 09:00, when the time is 2028-10-08 09:00, 2028-10-09 09:00 and 2028-10-10 07:00, then the rider receives a visit reminder at each of these times.
  - AC13.2 Given the rider chose to stop reminders for that visit after the first one, when 2028-10-09 09:00 comes, then no further reminder for that visit is sent.

### R14. Record costs outside the workshop
- Priority: Could
- Source: N7
- Description: The rider can record a cost that is not part of a workshop visit, with a date, amount and cost category (fuel, insurance, accessories, riding gear and clothing, cleaning and care, garage and parking, road tolls). Fuel is recorded as a monthly total from the card statement.
- Acceptance criteria:
  - AC14.1 Given no costs are recorded for 2027, when the rider records insurance on 2027-03-01 for 800 PLN, then the cost appears in 2027 under the category insurance.
  - AC14.2 Given no fuel costs are recorded for May 2027, when the rider records fuel for May 2027 as 420 PLN, then May 2027 shows fuel 420 PLN.

### R15. Yearly cost overview
- Priority: Should
- Source: N7; C143
- Description: The rider can see how much she spent on the motorcycle in a year, in total and per category, to plan a budget. The cost of every visit counts as workshop service, including accessory installation at ASO and the roadworthiness test at a testing station (C143).
- Acceptance criteria:
  - AC15.1 Given in 2027 workshop service costs of 350 PLN and 850 PLN and insurance of 800 PLN, when the rider opens the cost overview for 2027, then it shows a total of 2,000 PLN, workshop service 1,200 PLN and insurance 800 PLN.
  - AC15.2 Given in 2027 a visit at the independent workshop costing 350 PLN, a visit at ASO "heated grips installed" costing 600 PLN and a roadworthiness test at a testing station costing 100 PLN, and no other costs, when the rider opens the cost overview for 2027, then it shows workshop service 1,050 PLN and a total of 1,050 PLN.

### R16. Printable history
- Priority: Should
- Source: N10
- Description: The rider can get a printable version of the history to give to the mechanic or review herself. It lists date, odometer reading, jobs, amounts and workshop, without invoice photos.
- Acceptance criteria:
  - AC16.1 Given 3 recorded visits, each with an invoice photo, when the rider asks for a printable history, then she gets a document listing all 3 visits with date, odometer reading, jobs, amounts and workshop.
  - AC16.2 Given the document from AC16.1, when the rider looks at it, then it contains no invoice photos.

### R17. Start and end of the season
- Priority: Could
- Source: N12
- Description: The rider can mark the start and the end of the season, each with the date and odometer reading. She can then see how many km she rode in that season. Agreements "at the start of the season" have no date in advance; they become active when she marks the start of the season and are due about 2 weeks later, the time in which she books the visit once the weather allows riding (expert's approximate value).
- Acceptance criteria:
  - AC17.1 Given the rider marked the start of the season on 2027-03-28 at 54,000 km and the end on 2027-11-05 at 63,200 km, when she looks at the 2027 season, then it shows 9,200 km ridden.
  - AC17.2 Given the agreement "check brake pads at the start of the season" and the season has not started, when the rider opens the current state on 2027-03-20, then brake pads show the agreement as waiting for the start of the season, with no due date.
  - AC17.3 Given the agreement from AC17.2, when the rider marks the start of the season on 2027-03-28, then brake pads show a due point for a check on 2027-04-11 (2 weeks later).

### R18. Note on a visit
- Priority: Could
- Source: N13
- Description: The rider can add a short typed note to a visit, e.g. "pads OK, remember to check".
- Acceptance criteria:
  - AC18.1 Given a visit on 2026-10-15, when the rider adds the note "pads OK, remember to check", then the visit shows that note when she opens it later.

### R19. Item list from the owner's manual
- Priority: Must (expert, 2026-12-22)
- Source: C133, C134, C160, C162; decision 4 (expert, 2026-12-22, `accepted`)
- Description: The rider uploads the owner's manual with its periodic maintenance schedule table. The app creates from it a list of items with their rules, without her typing them. The list stays under review until she confirms it once; until then its rules count for no due point. While it is under review she can correct a row, for example a misread rule, and remove a row (decision 4). When she confirms it, all its items and the manual's rules count at once (R7); an item without a known last time done then shows "no data" (R9). She can extend the list, before and after confirming it.
- Acceptance criteria:
  - AC19.1 Given a manual whose schedule table lists engine oil, brake fluid "replacement every 2 years" and coolant "check annually, replacement every 3 years", when the rider uploads it, then she is shown a list under review with these three items and these rules, without having typed them.
  - AC19.2 Given the list from AC19.1 is not confirmed and the item list has no brake fluid yet, when the rider opens the current state, then it shows neither a due point nor "no data" for brake fluid from the rule "replacement every 2 years".
  - AC19.3 Given the list from AC19.1 is under review and no jobs are recorded, when the rider adds the item "chain" to the list and confirms it, then the item list contains engine oil, brake fluid, coolant and chain, and brake fluid immediately shows "no data".
  - AC19.4 Given the item list is confirmed, when the rider adds the item "heated grips", then the item list contains heated grips.
  - AC19.5 Given the list under review shows brake fluid with the misread rule "replacement every 20 years", when the rider corrects it to "replacement every 2 years", confirms the list and records a brake fluid replacement on 2026-10-15, then brake fluid's next due point is 2028-10-15.
  - AC19.6 Given the list from AC19.1 is under review, when the rider removes the row coolant and confirms the list, then the item list contains engine oil and brake fluid and does not contain coolant, and the current state shows nothing for coolant.
  - AC19.7 Given the list was confirmed as in AC19.3 and brake fluid shows "no data", when the rider records a visit on 2026-10-15 with "brake fluid: replacement", then brake fluid shows the next due point 2028-10-15.

### R20. Correct a recorded visit
- Priority: Must (expert, 2026-12-22)
- Source: C163, C170, C180, C181; decisions 5 and 6 (expert, 2026-12-22, `accepted`); decision 7 (expert, 2026-12-24 and 2026-12-25, `stated`); decisions 9 and 10 (expert, 2026-12-27, `accepted`)
- Description: The rider can correct a visit after it has been recorded, e.g. a job matched to the wrong item, a wrong odometer reading or a wrong date (decision 5). For every item the correction touches, including an item reset by mistake, the due points are computed again from the last remaining replacement and the last remaining check, as in R7; a rule left with nothing to be counted from shows "no data" (R9). After every correction each agreement for the items it touches is checked anew: it is closed only while a job exists that fulfils it, by item, kind and date (R10). Any such job keeps it closed, not only one in the visit that closed it; when none is left, the agreement is open again; when the correction creates one, the agreement is closed (C180; decisions 6 and 9). A corrected odometer reading replaces the visit's old reading, which stops counting (C181); a corrected date replaces the old date, also for the visit's odometer reading (decision 5). A correction that would leave the visit without any job is refused and the app says why (from decision 7; see Q18). A correction must never be lost silently (C170).
- Acceptance criteria:
  - AC20.1 Given brake fluid was last replaced on 2024-10-10 and coolant on 2025-10-10, and a visit on 2026-10-15 holds a replacement wrongly matched to coolant instead of brake fluid, when the rider corrects the job to brake fluid, then brake fluid shows last replaced on 2026-10-15 with next due point 2028-10-15, and coolant shows last replaced on 2025-10-10 with next replacement on 2028-10-10.
  - AC20.2 Given the only recorded replacement or check of brake fluid is a job in a visit on 2026-10-15, and brake fluid has the rule "replacement every 2 years", when the rider corrects that job to another item, then brake fluid shows "no data".
  - AC20.3 Given the agreement "replace brake pads on 2027-04-01", made on 2027-02-01, was closed by a visit on 2027-04-01 with a job wrongly matched to "brake pads: replacement", and no other brake pads replacement dated later than 2027-02-01 exists, when the rider corrects that job to "chain: replacement", then the agreement is open again and brake pads show due date 2027-04-01.
  - AC20.4 Given the agreement "replace brake fluid on 2027-04-01", made on 2026-10-15, was closed by a visit on 2027-04-01 holding "brake fluid: replacement" and "brake fluid: check, still fine", and no other brake fluid replacement dated later than 2026-10-15 exists, when the rider removes the replacement from the visit and keeps the check, then the agreement is open again.
  - AC20.5 Given a visit on 2027-05-10 recorded at 58,000 km is the latest known reading and engine oil is due at 56,000 km, when the rider corrects the visit's reading to 55,800 km, then the current state uses 55,800 km, no longer uses 58,000 km, and engine oil shows 200 km left.
  - AC20.6 Given a visit of 2024-05-10 at 41,000 km with only "chain: check, still fine" was recorded with the misread date 2027-05-10, the reading 54,500 km was noted on 2027-03-20, and engine oil is due at 56,000 km and shows 15,000 km left, when the rider corrects the visit's date to 2024-05-10, then the current state uses 54,500 km and engine oil shows 1,500 km left.
  - AC20.7 Given brake pads are judged by the mechanic, the agreement "check brake pads on 2026-12-15", made on 2026-10-15, was closed by a visit recorded with the date 2026-10-16 and "brake pads: check, still fine", and no other brake pads check or replacement dated later than 2026-10-15 exists, when the rider corrects the visit's date to 2026-10-15, then the agreement is open again and brake pads show due date 2026-12-15.
  - AC20.8 Given the agreement "replace brake pads on 2027-04-01", made on 2027-02-01, is closed and "brake pads: replacement" is recorded in a visit on 2027-04-01 and in another visit on 2027-06-10, when the rider corrects the job in the visit of 2027-04-01 to "chain: replacement", then the agreement stays closed.
  - AC20.9 Given the agreement "replace brake pads on 2027-04-01", made on 2027-02-01, is open and a visit on 2027-04-01 holds a job wrongly matched to "chain: replacement", when the rider corrects that job to "brake pads: replacement", then the agreement is closed and brake pads no longer show due date 2027-04-01.
  - AC20.10 Given coolant has the rules "check annually" and "replacement every 3 years", and its only recorded jobs are "coolant: replacement" and "coolant: check, still fine" in a visit on 2026-10-15, when the rider removes the replacement from the visit and keeps the check, then coolant shows the next check on 2027-10-15 and "no data" for the replacement.
  - AC20.11 Given a visit on 2026-07-10 holds only the job "chain tension: check, still fine", when the rider tries to remove that job without adding another, then the correction is refused, she is told that a visit needs at least one job, and the visit still shows "chain tension: check, still fine".

### R21. Reminder to note the odometer reading
- Priority: Could (expert, 2026-12-22)
- Source: C132, C136
- Description: In the season, when the latest noted odometer reading is older than a set number of days, the rider is reminded to note it. There is no such reminder outside the season (winter). The number of days is open (Q9); 7 days below is an illustration. The same reminder is sent at most once a day (R12, AC12.4). Depends on R17 for the season.
- Acceptance criteria:
  - AC21.1 (illustration: 7 days) Given the season started on 2027-03-28 and the latest reading was noted on 2027-04-01, when it is 2027-04-09 and no newer reading exists, then the rider receives a reminder to note the odometer reading.
  - AC21.2 Given the season ended on 2027-11-05 and has not started again, when it is 2028-01-15 and the latest reading is from 2027-11-05, then the rider receives no reminder to note the odometer reading.
  - AC21.3 Given the reminder from AC21.1 was sent on 2027-04-09, when the rest of 2027-04-09 passes without a new reading, then no second reminder to note the odometer reading is sent that day.

### R22. Correct or delete a noted odometer reading
- Priority: Should (expert, 2026-12-22)
- Source: C150, C168
- Description: The rider can correct or delete a noted odometer reading, also without mobile coverage; the current state is recalculated at once. When a reading is lower than a reading with an earlier date, the app asks her to confirm it but does not block it. The comparison goes by the date of the reading, not by the order of entry, so old invoices raise no question.
- Acceptance criteria:
  - AC22.1 Given the rider noted 65,400 km on 2027-04-10 instead of 56,400 km and engine oil due at 56,000 km shows overdue by 9,400 km, when she corrects the reading to 56,400 km, then engine oil immediately shows overdue by 400 km.
  - AC22.2 Given the phone has no mobile coverage, the reading 55,800 km was noted on 2027-04-03 and 56,400 km on 2027-04-10, and engine oil is due at 56,000 km, when the rider deletes the reading of 2027-04-10, then the current state immediately uses 55,800 km and shows engine oil with 200 km left.
  - AC22.3 Given the reading 56,000 km dated 2027-04-03, when the rider notes 55,000 km dated 2027-04-10, then she is asked to confirm the reading, and after confirming it the reading is recorded.
  - AC22.4 Given the reading 56,000 km dated 2027-04-03, when the rider adds and confirms an invoice dated 2024-05-10 at 41,000 km, then she is not asked to confirm its reading.

### R23. Trip plan
- Priority: Could (expert, 2026-12-22)
- Source: C24, C39, C147
- Description: The rider can enter a trip plan with dates and planned km and see which due points fall during the trip and which after the return. How long after the return counts is open (Q16).
- Acceptance criteria:
  - AC23.1 Given engine oil is due at 56,000 km and the latest odometer reading is 54,000 km, when the rider enters a trip from 2027-07-10 to 2027-07-17 with 3,000 km planned, then engine oil is shown as falling due during the trip.
  - AC23.2 Given brake fluid is due on 2027-07-20, when the rider enters the trip from AC23.1, then brake fluid is shown as falling due after the return, not during the trip.

## 5. Quality expectations

- Used from the phone, which she always carries. (Context of use in the interview notes)
- Without mobile coverage she can note, correct and delete the odometer reading and view the current state of the motorcycle; the current state is recalculated immediately, also without coverage. (S10, N9; C148, C150, C168; expert, 2026-12-22)
- The history of visits may need a connection, for now; she is never without internet for long. (C149; expert, 2026-12-22)
- An invoice can be added and confirmed only with coverage; without it the app says why and the invoice waits for the network (R6). After confirming, a delay of a few minutes before the current state is updated is acceptable. (C152, C153, C191)
- Invoice data is private and must never be made public. Only she uses the app. (Privacy in the interview notes)
- As little tapping and typing as possible; invoices are never retyped by hand. (N8, N11)
- Due points are safety-relevant: a missed deadline can seize the engine or cause loss of braking. Data taken from invoices and the item list from the manual must be confirmed by her for the same reason. An item without a known last time done never looks current. (Exceptions and risks in the interview notes; C160, C179)
- A visit correction must never be lost silently, because an item reset by mistake would look current. (C170)
- Reminders must never be annoying (e.g. not hourly). (N5)

## 6. Out of scope

- The current 17-year-old car and the old motorcycle she no longer rides.
- More than one vehicle in the first version; only the motorcycle she currently rides. Future vehicles may come later.
- Other users (mechanic or anyone else using the app).
- Publishing invoice data anywhere public.
- Her own pre-ride checks before every ride (fuel level, lights, horn and similar). The mechanic's pre-trip inspection is in scope as a visit.
- Voice input, for now.
- An age-based deadline for tyres.
- Recording the mechanic's recommendations (C127).

(From the interview notes, Out of scope, and C127.)

## 7. Open questions and assumptions

Questions marked "parked" were put aside by the expert and are not to be pursued now. The others are for the team (Architect, design) unless marked otherwise.

| ID | Question or assumption | Affects | Asked to |
| --- | --- | --- | --- |
| Q1 | Which reminder rhythm works best and annoys least? The expert's example is an illustration; she suggested researching it. Should the rhythm differ per item? (Not important to her for the start.) | R12, R13 | team |
| Q2 | How should a "book a visit" reminder work for a distance-based due point? Today she estimates from her trip plan (S13); she does not know how the app should do it. The trip plan (R23) is a possible input; not decided. | R12, R23 | team |
| Q3 | The odometer reading is entered about once a week, but she can ride 3,000 km in a week. How should possibly out-of-date "km left" be handled? Safety-relevant. The reminder to note the reading (R21) helps but does not settle it. | R9, R11, R21 | team |
| Q4 | She mentioned that reminders could also arrive in her Google Calendar, which she already uses. Hint, not a requirement. | R12, R13 | team |
| Q6 | Are the manufacturer's km columns (1–48) useful for reference, to see which items were serviced more often? She is unsure. | R7, R19 | expert |
| Q7 | Does any footnote in the manual say "whichever comes first"? The expert decided that an item with both intervals is due at whichever comes first (C128), but did not name the item; the manual's wording is not checked. | R7, R9 | expert (check the manual) |
| Q9 | After how many days without a new reading, in the season, is the rider reminded to note the odometer reading? The team may try values out. (C136) | R21 | team |
| Q10 | Parked. What does the rider enter for an item with "no data" when she does not know the exact date or odometer reading of the last time it was done? (C186) | R4, R9 | expert |
| Q11 | Parked. Topping up a fluid as a kind of job: she has not met it; there is just a replacement; to be revisited if the case appears. (C131) | R4, R6 | expert |
| Q12 | Parked. An invoice that lists no jobs, only "motorcycle service": she would enter the jobs and costs by hand from the mechanic's dictation; an edge case. (C141, C142) Settled since: without any job such an invoice is refused (AC6.12). | R4, R6 | expert |
| Q13 | Parked. What happens to the due point when a rule changes between two jobs, and whether rules switch to "annually" after 48,000 km by themselves. The ordinary case is clear (C135). | R7 | expert |
| Q14 | Parked. How an agreement "at the big inspection" gets its date; she found the question too detailed (C145). Meanwhile entered as an approximate date. | R10 | expert |
| Q15 | Is the date part of what makes two invoices "the same", besides invoice number and workshop? ("possibly also the date", C139) | R6 | expert |
| Q16 | Which due points count as "after the return" of a trip (how long after)? The exact data of a trip plan were not discussed beyond dates and planned km. | R23 | expert |
| Q17 | How does the rider close or withdraw an agreement when no job is done? (raised by the expert, 2026-12-27) This includes a job done on the very day the agreement was made, which does not close it (decision 9). | R10 | expert |
| Q18 | How does the rider remove a whole visit recorded by mistake? No requirement covers it. That removing the only job of a visit is refused (AC20.11) follows from decision 7, but she was not asked about it separately. | R20 | expert |
| Q19 | An item was first added from an invoice (e.g. brake fluid) and the manual's list, confirmed later, has it too: is it recognised as one item, and do the jobs already recorded count for the manual's rule? | R6, R19 | expert |
| Q20 | Is the day an agreement was made always the day she records it, or can she give an earlier day when she records it later? | R10 | expert |
| A1 | Assumption: she sets and changes the roadworthiness test rule herself like any other rule; she did not ask for the app to know the law. | R7 | expert |
| A2 | Note: fuel as a monthly total from the card statement was offered by the analyst as an example and accepted by the expert. | R14 | expert |

Resolved in the review session: Q5 (invoice without an odometer reading: she fills it in while reviewing, see AC6.5) and Q8 (agreement "at the start of the season": active from the marked start, due about 2 weeks later, see R17). AC10.3 (an agreement is closed once the agreed job is done) was confirmed by the expert.

Resolved in the update of 2026-12-22: "newest date wins" applies to all odometer readings, not only to invoices (R9); priorities of R19 to R23; R11 raised to Must; viewing the current state and recalculating it without coverage (R9, R11, quality expectations).

Changed in the update of 2026-12-27 (numbers of existing requirements and criteria are unchanged):

| Where | What it said before | Replaced or added by |
| --- | --- | --- |
| R2, R4, R6; new AC2.4, AC4.6, AC6.12 | Nothing about the order of jobs; "one or more jobs" without saying what happens to a visit without a job. | decisions 7 and 8 |
| R6, section 5; new AC6.10, AC6.11 | "An invoice confirmed without coverage updates the current state once coverage returns." | C191 (review D9) |
| R7; new AC7.11 to AC7.13 | Nothing about a replacement counting as a check. | decision 10 |
| R9; new AC9.10 to AC9.12 | Only items with a rule or an agreement were shown; "no data" only when neither a replacement nor a check was known. | decisions 1 and 10; review D7 |
| R10, AC10.1, AC10.3, AC10.4, AC10.5; new AC10.8 to AC10.12 | "Once the agreed job is done, the agreement is closed", whatever the date of the job; the criteria did not give the day the agreement was made. | decisions 2, 3, 6 and 9 |
| R9, R10, glossary (Agreement with the mechanic); new AC10.13, AC10.14 | "The agreed date then appears as the item's next due point", without saying for which kind of job; R9 spoke of one next due point per item. Read literally, a later agreed check could hide an earlier replacement. | decision 11 (review, round 2, DF1) |
| R19, AC19.2, AC19.3; new AC19.5 to AC19.7 | Rows could not be corrected or removed before confirmation. Both criteria had a brake fluid replacement recorded before brake fluid was on the item list; AC19.3 then showed the due point 2028-10-15, now in AC19.7. | decision 4 (review D5) |
| R20, AC20.3, AC20.4; new AC20.6 to AC20.11 | The date could not be corrected. An agreement opened again when the visit that had closed it no longer held the agreed job (C185); with none left the whole item showed "no data". | decisions 1, 5, 6, 7, 9 and 10 |
