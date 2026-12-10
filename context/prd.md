# PRD: MotoLog, a motorcycle service log

Status: reviewed by expert
Source: context/interview.md

All dates, odometer readings and amounts in the acceptance criteria are fake sample values chosen for illustration. Where a criterion uses a number from the interview (e.g. 6,000 km, 2 years, 3 weeks) the source is given in the requirement.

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
| Rule | How an item's next due point is found: a distance interval, a time interval, or both, counted from the last time the item was done, with a source (manufacturer, own rule, mechanic, law). One item can have an inspection rule and a separate replacement rule. |
| Due point | The target odometer reading and/or date at which an item is next due. |
| Visit | One occasion on which work was done on the motorcycle (her workshop, ASO, a testing station, any other mechanic), with a date, odometer reading and list of jobs. |
| Job | One piece of work in a visit: replacement, check, installation, repair or upgrade of an item. |
| Check (job) | The item was inspected; result may be "still fine". Not the same as a replacement. |
| Target odometer reading | The odometer reading at which she must be back for a replacement. |
| Season | The riding season. Not fixed; depends on the weather. Starts when she marks it. |
| Big inspection | End-of-season inspection before winter storage, so she can ride out in spring without booking the mechanic first. |
| Pre-trip / post-trip inspection | Mechanic's check before a long trip (pads, fluids, chain tension) and after it (bolts, wear). |
| Roadworthiness test | Legal test at a vehicle testing station, not at the mechanic. Now yearly, counted from the last test. |
| ASO | Authorised dealer service. After the warranty used only for accessory installation. |
| Agreement with the mechanic | A decision to do or check a job on a different date than its rule says (e.g. bundle with the big inspection, move to the start of the season to spread costs, "come back in two months and we'll check the pads"). Closed once the agreed job is done. |
| Cost of the motorcycle | Workshop service (labour and parts), fuel, insurance, roadworthiness test, accessories, riding gear and clothing, cleaning and care, garage and parking, road tolls. |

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
- Source: N1, N6, N7; S9
- Description: The rider can see every recorded visit with its date, odometer reading, place, jobs and cost.
- Acceptance criteria:
  - AC2.1 Given a visit on 2026-06-02 at 48,900 km at the independent workshop with the job "engine oil replaced" costing 350 PLN, when the rider opens the history, then that visit shows date 2026-06-02, 48,900 km, the independent workshop, "engine oil replaced" and 350 PLN.
  - AC2.2 Given the visit from AC2.1 is the last oil change, when the rider looks up engine oil, then she can see that the last oil change cost 350 PLN.

### R3. Search the history
- Priority: Must
- Source: N6
- Description: The rider can find visits and jobs by a word.
- Acceptance criteria:
  - AC3.1 Given a visit at ASO on 2025-05-20 with the job "quickshifter installed" and 9 other visits without that word, when the rider searches for "quickshifter", then exactly the ASO visit from 2025-05-20 is found.

### R4. Record a visit by hand
- Priority: Should
- Source: N6; S8
- Description: Besides visits created from invoices (R6), the rider can record a visit by hand with date, odometer reading, place and one or more jobs, each with an item, a kind (replacement, check, installation, repair, upgrade), an optional result for checks, and a cost.
- Acceptance criteria:
  - AC4.1 Given no visits are recorded, when the rider records a visit on 2026-10-15 at 52,300 km at the independent workshop with "brake fluid: replacement" and "brake pads: check, still fine", then the history shows one visit with these two jobs.
  - AC4.2 Given the visit from AC4.1 is recorded, when the rider opens the overview (R1), then brake fluid shows last replaced on 2026-10-15 and brake pads show last checked on 2026-10-15 while their last replacement is unchanged.
  - AC4.3 Given a roadworthiness test on 2026-09-01 at 51,700 km at a testing station costing 100 PLN, when the rider records it, then the history shows it as a visit at a testing station with a cost of 100 PLN.

### R5. Keep the invoice with the visit
- Priority: Must
- Source: N8; S8, S9
- Description: The rider can attach a photo of the invoice to a visit and view it later.
- Acceptance criteria:
  - AC5.1 Given the rider attached an invoice photo to the visit of 2026-06-02, when she opens that visit later, then she can view the invoice photo.

### R6. Invoice data without retyping
- Priority: Must
- Source: N8, N11; S8; migration of the whole past history
- Description: The rider adds a photo of an invoice and gets its date, odometer reading, list of jobs, prices of the individual items and total without typing them. She reviews the data and can correct or fill it in; nothing is saved until she confirms. The same invoice added twice does not create a second visit. The whole past history will be brought in this way, in any order. Invoices always carry an odometer reading (expert); if one is not read, she fills it in while reviewing.
- Acceptance criteria:
  - AC6.1 Given a photo of an invoice dated 2026-06-02 at 48,900 km listing "engine oil" 250 PLN and "oil filter" 100 PLN, total 350 PLN, when the rider adds the photo, then she is shown date 2026-06-02, 48,900 km, the two items with 250 PLN and 100 PLN, and total 350 PLN without having typed any of these values.
  - AC6.2 Given the data from AC6.1 is shown and not yet confirmed, when the rider opens the history, then no visit from 2026-06-02 is in it.
  - AC6.3 Given the data from AC6.1 is shown with the odometer reading 49,800 km, when the rider changes it to 48,900 km and confirms, then the history shows the visit with 48,900 km.
  - AC6.4 Given the invoice from AC6.1 was added and confirmed, when the rider adds a photo of the same invoice again, then the history still contains exactly one visit from that invoice.
  - AC6.5 Given an invoice photo from which no odometer reading was read, when the rider reviews the data, then the odometer reading is shown as empty and she can enter 48,900 km before confirming, after which the visit shows 48,900 km.

### R7. Deadline rules per item
- Priority: Must
- Source: N3; S4, S5, S12, S14, S15
- Description: For each item the rider chooses which rule applies. A rule has a distance interval, a time interval, or both, is counted from the last time the item was done (wherever it was done), and has a source. One item can have a separate inspection rule and replacement rule.
- Acceptance criteria:
  - AC7.1 Given the own rule "engine oil replacement every 6,000 km" and the last oil change at 50,000 km, when the rider looks at engine oil, then its next due point is 56,000 km.
  - AC7.2 Given the rule "fuel line check annually" (source: manufacturer) and the last check on 2026-10-15, when the rider looks at the fuel line, then its next due point is 2027-10-15.
  - AC7.3 Given the rule "brake fluid replacement every 2 years" (source: manufacturer) and the last replacement on 2026-10-15, when the rider looks at brake fluid, then its next due point is 2028-10-15.
  - AC7.4 Given the rule "roadworthiness test every year" and the last test on 2027-06-19, when the rider looks at the roadworthiness test, then its next due point is 2028-06-19.
  - AC7.5 Given the rule "fuel line check annually", a check on 2026-04-10 and another check on 2026-10-15, when the rider looks at the fuel line, then its next due point is 2027-10-15, not 2027-04-10.
  - AC7.6 Given coolant has the rules "check annually" and "replacement every 3 years", the last check on 2026-10-15 and the last replacement on 2025-10-10, when the rider looks at coolant, then it shows the next check on 2027-10-15 and the next replacement on 2028-10-10.
  - AC7.7 Given the own rule "engine oil every 6,000 km" and the last oil change at 50,000 km at her workshop, when the rider records an oil change at 54,000 km by another mechanic during a trip, then engine oil's next due point is 60,000 km.

### R8. Items judged by the mechanic or by wear, without a deadline
- Priority: Must
- Source: N4; S6; tyres and pads answers in the interview notes
- Description: An item (e.g. brake pads, tyres) can be marked as judged by the mechanic or by wear. It shows no due point unless an agreement (R10) gives it one.
- Acceptance criteria:
  - AC8.1 Given brake pads are marked as judged by the mechanic and were last checked "still fine" on 2026-10-15, when the rider opens the current state (R9), then brake pads show no due date and no target odometer reading, and show that the mechanic judges them.
  - AC8.2 Given tyres are marked as judged by wear and were last replaced on 2025-05-01, when the rider opens the current state on 2031-05-01, then tyres show no due point and are not shown as overdue.

### R9. Current state of the motorcycle
- Priority: Must
- Source: N2; S1, S11; success criterion
- Description: The rider can see, for each item with a rule or an agreement, its next due point and how much is left until then, based on the latest known odometer reading and today's date. Overdue items stand out from the others.
- Acceptance criteria:
  - AC9.1 Given engine oil is due at 56,000 km and the latest odometer reading is 54,500 km, when the rider opens the current state, then engine oil shows target odometer reading 56,000 km and 1,500 km left.
  - AC9.2 Given brake fluid is due on 2028-10-15 and today is 2028-10-01, when the rider opens the current state, then brake fluid shows due date 2028-10-15 and 14 days left.
  - AC9.3 Given engine oil is due at 56,000 km and the latest odometer reading is 56,400 km, when the rider opens the current state, then engine oil shows that it is overdue by 400 km.
  - AC9.4 Given engine oil is overdue and brake fluid is not, when the rider opens the current state, then engine oil is visibly distinguished from brake fluid.

### R10. Agreements with the mechanic set a due point
- Priority: Must
- Source: N3; S4, S5, S15
- Description: The rider can record an agreement that an item will be checked or replaced on a given date (e.g. "come back in two months and we'll check the pads", "pads at the start of the season"). The agreed date then appears as the item's next due point. Once the agreed job is done, the agreement is closed and the item goes back to its rule, or to "judged by the mechanic" if it has none (confirmed by the expert). Until R17 exists, "start of the season" is entered as an approximate date.
- Acceptance criteria:
  - AC10.1 Given brake pads are judged by the mechanic and the rider records the agreement "check brake pads on 2027-04-01", when she opens the current state, then brake pads show due date 2027-04-01 for a check.
  - AC10.2 Given brake fluid is due on 2026-12-15 by its rule and the replacement was done early during the big inspection on 2026-10-15, when the rider records that visit, then brake fluid's next due point is 2028-10-15.
  - AC10.3 Given the agreement from AC10.1, when the rider records a visit on 2027-04-01 with "brake pads: check, still fine", then the agreement is closed and brake pads show no due point and show that the mechanic judges them.

### R11. Note the odometer reading quickly
- Priority: Could
- Source: N9, N11; S10
- Description: The rider can note the current odometer reading in one fixed place, also during a short loss of mobile coverage. She expects to do this about once a week. After noting it she sees which items are now overdue.
- Acceptance criteria:
  - AC11.1 Given the latest odometer reading is 54,000 km, when the rider notes 54,500 km on 2027-03-20, then the current state (R9) uses 54,500 km.
  - AC11.2 Given the phone has no mobile coverage, when the rider notes 54,500 km, then the reading is not lost and appears as the latest reading once coverage returns.
  - AC11.3 Given engine oil is due at 56,000 km and brake fluid is not overdue, when the rider notes 56,400 km, then she is shown that engine oil is overdue, and brake fluid is not in that list.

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
- Source: N7
- Description: The rider can see how much she spent on the motorcycle in a year, in total and per category, to plan a budget.
- Acceptance criteria:
  - AC15.1 Given in 2027 workshop service costs of 350 PLN and 850 PLN and insurance of 800 PLN, when the rider opens the cost overview for 2027, then it shows a total of 2,000 PLN, workshop service 1,200 PLN and insurance 800 PLN.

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

## 5. Quality expectations

- Used from the phone, which she always carries. (Context of use in the interview notes)
- A short loss of mobile coverage in the garage or on a trip must not prevent noting the odometer reading. (S10, N9)
- Invoice data is private and must never be made public. Only she uses the app. (Privacy in the interview notes)
- As little tapping and typing as possible; invoices are never retyped by hand. (N8, N11)
- Due points are safety-relevant: a missed deadline can seize the engine or cause loss of braking. Data taken from invoices must be confirmed by her for the same reason. (Exceptions and risks in the interview notes)
- Reminders must never be annoying (e.g. not hourly). (N5)

## 6. Out of scope

- The current 17-year-old car and the old motorcycle she no longer rides.
- More than one vehicle in the first version; only the motorcycle she currently rides. Future vehicles may come later.
- Other users (mechanic or anyone else using the app).
- Publishing invoice data anywhere public.
- Her own pre-ride checks before every ride (fuel level, lights, horn and similar). The mechanic's pre-trip inspection is in scope as a visit.
- Voice input, for now.
- An age-based deadline for tyres.

(All from the interview notes, Out of scope.)

## 7. Open questions and assumptions

The expert has answered all questions put to her. The remaining ones are for the team (Architect, design) unless marked otherwise.

| ID | Question or assumption | Affects | Asked to |
| --- | --- | --- | --- |
| Q1 | Which reminder rhythm works best and annoys least? The expert's example is an illustration; she suggested researching it. Should the rhythm differ per item? (Not important to her for the start.) | R12, R13 | team |
| Q2 | How should a "book a visit" reminder work for a distance-based due point? Today she estimates from her trip plan (S13); she does not know how the app should do it. | R12 | team |
| Q3 | The odometer reading is entered about once a week, but she can ride 3,000 km in a week. How should possibly out-of-date "km left" be handled? She does not know; safety-relevant. | R9, R11 | team |
| Q4 | She mentioned that reminders could also arrive in her Google Calendar, which she already uses. Hint, not a requirement. | R12, R13 | team |
| Q6 | Are the manufacturer's km columns (1–48) useful for reference, to see which items were serviced more often? She is unsure. | R7 | expert |
| Q7 | Does any footnote in the manual say "whichever comes first"? The coolant example shows separate inspection and replacement rules but no such wording. | R7, R9 | expert (check the manual) |
| A1 | Assumption: she sets and changes the roadworthiness test rule herself like any other rule; she did not ask for the app to know the law. | R7 | expert |
| A2 | Note: fuel as a monthly total from the card statement was offered by the analyst as an example and accepted by the expert. | R14 | expert |

Resolved in the review session: Q5 (invoice without an odometer reading: she fills it in while reviewing, see AC6.5) and Q8 (agreement "at the start of the season": active from the marked start, due about 2 weeks later, see R17). AC10.3 (an agreement is closed once the agreed job is done) was confirmed by the expert.
