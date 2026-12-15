# 0001. Boundaries between domain models

## 1. Status

Accepted, 2026-12-15. Decided by: the domain expert.

## 2. Context

MotoLog must always tell the rider what is due and what is overdue on her motorcycle, at the workshop and on the road, because a missed deadline is a safety risk [C1, C2, C108]. The domain was explored in a written Event Storming (docs/domain/motolog.es.md) and five heuristics produced eight candidate models (deadlines and state, visit history, document intake, odometer readings, reminders and bookings, costs, trip, season). The heuristics disagree on a few cuts: whether odometer readings sit with the deadlines, where the owner's manual intake belongs, where the duplicate invoice rule lives, and whether costs, trip and season need models of their own. This record compares three ways of drawing the boundaries. The product is built by one team [C156], so team independence is not an argument for a boundary.

Main questions used below (not the PRD's Q1 to Q7):

- Q1 When was item X last replaced or checked? [R1, C26, C32, C56]
- Q2 What is due, what is overdue, how much is left? [R7, R8, R9, R10, C58, C59]
- Q3 What is the latest known odometer reading? [C93, C144]
- Q4 Do I need to book a visit now? [R12, C111]
- Q5 When is my booked visit, and should I be reminded? [R13, C62]
- Q6 Which due points fall during a trip and after the return? [C147]
- Q7 What was done at a visit, what did it cost, where is the invoice? [R2, R3, R5, R16]
- Q8 Is the data read from an invoice correct? [R6, C67, C90]
- Q9 How much did I spend in a year, in total and per category? [R14, R15, C143]
- Q10 How many km did I ride in a season? [R17]
- Q11 Which items and rules do I have? [C133, C134, C45]

Item matching. An invoice names a job in its own words (e.g. "wymiana DOT4" or "płyn ham." for brake fluid). Each job must be matched to an item of the item list; only then can Q1 be answered per item [R1, AC1.1, AC1.4] and a due point be reset (P4). V1 and V3 are described as first drawn: the history stores the item as written on the invoice, and the deadlines model matches it after the rider has confirmed the invoice. In that form the rider never confirms the match, a wrong match can reset the due point of the wrong item, and Q1 gets two answers (the history cannot group jobs by item; the copy in the deadlines model can). V2 was accepted with matching at invoice review (S2, section 5).

## 3. Drivers

- D1 Due points are safety-relevant: an overdue item must never look current; the rule's passed date stays visible until the job is done, also with an agreement and through winter; with both intervals the first one wins. [PRD section 5, R9, C2, C108, C109, C113, C128, C129]
- D2 Invoice data counts only after the rider confirms it: unconfirmed data must not change the history or the due points. [PRD section 5, R6, AC6.2, C67, C76, C90]
- D3 Short loss of mobile coverage: a noted odometer reading must not be lost; the current state must be visible offline and recalculated immediately after a reading is noted, also offline; the history and invoices may wait for the network; a delay of a few minutes between confirming an invoice and the current state is acceptable. [PRD section 5, AC11.2, AC11.3, C36, C71, C148, C149, C150, C152, C153]
- D4 Privacy: invoice data is never made public; one user. [PRD sections 5 and 6]
- D5 As little tapping and typing as possible; invoices are never retyped. [PRD section 5, R6, C70, C110]
- D6 Reminders are never annoying: the same reminder at most once a day. [PRD section 5, AC12.4, C112]
- D7 Used from the phone (a constraint, not a goal). [PRD section 5]

Not a driver: more vehicles; the expert decided to design for one motorcycle only [C151].

## 4. Future changes used in the comparison

- CH1 The rhythm of "book a visit" and visit reminders changes (e.g. per item, or reminders go to Google Calendar). [PRD Q1, Q4; R12, R13]
- CH2 "Book a visit" reminders for distance-based due points (from the trip plan or estimated km per week), and handling of an out-of-date "km left". [PRD Q2, Q3; C78, C97, C147]
- CH3 A rule changes between two jobs and the rule in force must be known. [HS13, HY3, C19, C79]
- CH4 A roadworthiness test can fail: repair, re-test, new due point. [HS8]
- CH5 A symptom noticed while riding is recorded and leads to something (a check, an agreement). [HS10, C32, C43]
- CH6 New ways to record jobs: an invoice without a list of jobs and jobs dictated by the mechanic, or a new job kind "topping up". [HS16, HS18, C131, C141]
- CH7 An invoice or a cost in a currency other than PLN. [C155]
- CH8 A booked visit is cancelled or moved, and a recorded visit fulfils its booking. [HS9, HY5]

## 5. Options

### V1. Two models (fewest models that keep the drivers) - rejected

Models:

| Model | Type | Main questions | Source of truth for |
| --- | --- | --- | --- |
| Motorcycle state | core | Q2, Q3, Q4, Q5, Q6, Q10, Q11 | items, rules, agreements, due points, odometer readings, season, booked visits, reminders, trips |
| History and documents | supporting | Q1, Q7, Q8, Q9 | invoice and manual intake, duplicates, visits, jobs (item as written on the invoice), photos, notes, costs and the yearly overview |

Relations (1):

| Downstream | Upstream | Pattern | Intent | What crosses |
| --- | --- | --- | --- | --- |
| Motorcycle state | History and documents | Anti-Corruption Layer | event | "Service visit recorded" (item as written; matched to an item in Motorcycle state), "Owner's manual read" |

The document reader (HY1) and the notification channel are external and outside the models.

Makes easy: one relation; odometer readings and due point calculation in one model, so D3 is simple; reminders have the due points at hand.

Makes hard: the core is large; the reminder rhythm (CH1) and distance-based reminders (CH2) change in the same model as the safety rules (D1). Invoice text is matched to items after confirmation, unseen by the rider (D1, D2), and Q1 has two answers. In History and documents two words have two meanings: "item" (invoice line and job item) and "cost" (job cost and category amount).

### V2. Four models, with item matching at invoice review (S2) - chosen

Models:

| Model | Type | Main questions | Source of truth for |
| --- | --- | --- | --- |
| Motorcycle state | core | Q2, Q3, Q10, Q11; Q6 as composition | items, rules, agreements, due points, odometer readings, season, trip; it keeps a copy of the last time each item was done, used only for calculation |
| Document intake | supporting, product | Q8 | data under review (invoices and the item list read from the manual), corrections, matching of invoice lines to items, confirmation, duplicates (P3) |
| History | supporting | Q1, Q7, Q9 | visits, jobs (item identifier from the item list and the text as written), photos (handed over at confirmation), notes, search, print, costs |
| Reminders | supporting, product | Q4, Q5 | "book a visit" rhythm, booked visits, visit and odometer reminders |

Relations (5):

| Downstream | Upstream | Pattern | Intent | What crosses |
| --- | --- | --- | --- | --- |
| Document intake | History | Open-Host Service (visits also come by hand) | command | "Record service visit": jobs with the item identifier confirmed by the rider and the text as written (P2) |
| Document intake | Motorcycle state | Conformist | query and command | the item list for matching; "Add item" during review (34, P19); the item list from the manual once the rider has confirmed it (37, P23) |
| History | Motorcycle state | Conformist | command and query | "Record jobs done": item identifier, kind, date, odometer reading (P4, P6, P13, P17, P21); the item list for visits entered by hand |
| Reminders | Motorcycle state | Anti-Corruption Layer | event | due point changed, season state, date of the latest reading (P10, P20) |
| Reminders | History | Anti-Corruption Layer | event | "Service visit recorded" (P16, HY5) |

Motorcycle state depends on no other model.

Item matching in V2, ways considered:

- S1. Matching at invoice review; History stores item identifiers; Motorcycle state still learns about jobs from an event of History. Not chosen. Weakness: a two-way dependency between Motorcycle state and History.
- S2. Matching at invoice review; History stores item identifiers and sends Motorcycle state the command "Record jobs done"; a visit entered by hand picks items from the same list. Chosen.
- S3. History keeps only the text; Motorcycle state applies no unknown text and asks the rider to assign it; Q1 moves to Motorcycle state. Not chosen. Weakness: a second confirmation after the invoice, and a delay that can exceed the few minutes accepted [C153].

Makes easy: the reminder rhythm (CH1) and cancelled bookings (CH8) change outside the core; the core depends on no other model; the rider confirms the match of every job together with the invoice, and the item list from the manual once, so only confirmed data reaches the core and one place guards D2 and the match; Q1 has one answer; the odometer stays with the due points (D3).

Makes hard: five relations; History and Document intake depend on the item list of Motorcycle state, so a change of the item concept in the core reaches both; distance-based reminders (CH2) touch two models; matching adds a look at every new invoice name, also during the import of past invoices [C70, C133], and the item list from the manual needs one review. "Item" has two meanings in Document intake (invoice line and a row of the manual's table) and "cost" has two meanings in History.

### V3. Six models - rejected

Models:

| Model | Type | Main questions | Source of truth for |
| --- | --- | --- | --- |
| Deadlines | core | Q2, Q11 | items, rules, agreements, due points |
| Odometer and season | supporting | Q3, Q10 | readings from all sources, latest known reading, start and end of season |
| Document intake | supporting, product | Q8 | data under review, corrections, confirmation, duplicates (P3) |
| History | supporting | Q1, Q7 | visits, jobs (item as written on the invoice), photos, notes, search, print |
| Reminders and trips | supporting, product | Q4, Q5, Q6 | rhythm, booked visits, reminders, trip |
| Costs | supporting | Q9 | costs outside the workshop, yearly overview |

Relations (9):

| Downstream | Upstream | Pattern | Intent | What crosses |
| --- | --- | --- | --- | --- |
| Document intake | History | Open-Host Service | command | "Record service visit" |
| Document intake | Deadlines | Conformist | command | "Create item list from the manual" |
| Deadlines | History | Anti-Corruption Layer | event | "Service visit recorded" (item as written; matched in Deadlines) |
| Deadlines | Odometer and season | Published Language (reading: km and date) | event | new latest reading, season started (P8, P9) |
| Odometer and season | History | Anti-Corruption Layer | event | "Service visit recorded" (km, date; P13) |
| Reminders and trips | Deadlines | Anti-Corruption Layer | event | due points (P10, P22) |
| Reminders and trips | Odometer and season | Anti-Corruption Layer | event | date of the latest reading, season (P20) |
| Reminders and trips | History | Anti-Corruption Layer | event | "Service visit recorded" (P16) |
| Costs | History | Anti-Corruption Layer | event | visit cost as workshop service (C143) |

Makes easy: each model has a small vocabulary with one meaning per word; currency (CH7) and costs do not touch the job history; the core holds only the deadline rules.

Makes hard: nine relations. Noting the odometer reading and recalculating the state are in two models, while the expert requires this to happen immediately and offline (D3); both models must run on the phone and hand over without delay, so the safety guarantee (D1) depends on this boundary. Invoice text is matched to items after confirmation, unseen by the rider (D1, D2), and Q1 has two answers. Distance-based reminders (CH2) touch three models.

## 6. Comparison

V1 and V3 are rated as drawn (matching after confirmation); V2 is rated with S2.

| Criterion | V1 | V2 | V3 |
| --- | --- | --- | --- |
| D1 | at risk: a job is matched to an item after confirmation, so a wrong match can reset the wrong due point unseen | kept: the rider confirms the match with the invoice; she can still confirm a wrong suggestion | at risk: the latest reading and "overdue" are in different models, and matching happens after confirmation as in V1 |
| D2 | at risk: the match is not part of what the rider confirms | kept: the match is part of the review; nothing reaches History before confirmation | at risk: as V1 |
| D3 | kept: readings and state in one model | kept: as V1 | at risk: two models must hand over immediately and offline |
| D4 | kept: boundaries do not change who sees the data; the external reader (HY1) is the same in all options | kept | kept |
| D5 | kept: no matching step | kept, with one more look at every new invoice name during review | kept: no matching step |
| D6 | kept, but the "once a day" rule lives in the core | kept: own reminders model | kept: as V2 |
| CH1 | 1 model (the core) | 1 model | 1 model |
| CH2 | 1 model | 2 models | 3 models |
| CH3 | 1 model | 1 model | 1 model |
| CH4 | 2 models | 2 models | 2 models |
| CH5 | 1 model (`hypothesis`: where a symptom lands) | 1 model | 1 model |
| CH6 | 2 models | 3 models | 3 models |
| CH7 | 1 model | 2 models | 3 models |
| CH8 | 1 model (the core) | 1 model | 1 model |
| Relations | 1 | 5 | 9 |
| Two-way dependencies | 0 | 0: History and Document intake depend on Motorcycle state, never the reverse | 0 |
| Questions with two sources of truth | 1: Q1 (the history cannot group jobs by item; the core's copy can) | 0: Q1 in History by item identifier; the core's copy is used only for calculation | 1: Q1, as V1 |
| Words with two meanings inside one model | 2 ("item", "cost") | 2 ("item" in Document intake, "cost" in History) | 1 ("item" in Document intake) |

Corrected before the first commit: the first draft rated D1 and D2 as kept in every option and counted no question with two sources of truth. That was wrong: the match of a job to an item happened after confirmation, so the rider never confirmed it and a wrong match could reset the wrong due point, and the history could not answer Q1 per item. The same fix as S2 (matching at review, the history commanding the core) could also be applied to V1 and V3.

## 7. Decision

The expert chose V2 (four models: Motorcycle state, Document intake, History, Reminders) with item matching at invoice review (S2).

Her reasons, in her words:

- for V2: "every model will have a clear responsibility" [C157];
- for S2: "when I upload an invoice to the app and work with it, I fill everything in right away; I do not do it on the run, on the road" [C158].

## 8. Consequences

Easier:

- Changes to the reminder rhythm and to bookings (CH1, CH8) stay in Reminders and do not touch the due point rules in the core.
- The core depends on no other model; History and Document intake adapt to its item list.
- The rider confirms the match of every job together with the invoice, and the item list from the manual once before its rules count [C160], so unconfirmed data and unconfirmed matches change nothing (D1, D2); only Document intake uses the external document reader (HY1).
- Q1 has one answer, in History, by item identifier.
- Noting the odometer reading and recalculating the current state happen in one model, also offline (D3).

Harder:

- Five relations to keep in order instead of one.
- History and Document intake depend on the item list of Motorcycle state; a change of the item concept in the core reaches both.
- Every new invoice name needs a look during review, also when past invoices since 2022 are imported [C70, C133] (D5); items from invoices are only suggestions she confirms [C159].
- The item list from the manual needs one review before its rules count for due points [C160].
- Distance-based reminders and an out-of-date "km left" (CH2) touch two models; a currency other than PLN (CH7) touches two; an invoice without a list of jobs or a new job kind (CH6) touches three.

Accepted:

- The rider may confirm a wrong suggestion out of habit; the due point of the wrong item is then reset and an overdue item can look current (D1). She can correct the recorded visit in History; the due points of every item the correction touches, including the item reset by mistake, are then recalculated in Motorcycle state [C163]. The correction travels along the existing relation from History to Motorcycle state; how it is passed is an open technical point, to be settled during the build (HS20).
- The command "Record jobs done" from History must not be lost; until it arrives, the core's copy of the last time done lags behind History, within the delay the expert accepted [C153]. A lost command is an open technical point, to be settled during the build (HS19, [C161]). Without network the invoice waits [C152].
- "Item" has two meanings inside Document intake (invoice line, row of the manual's table) and "cost" has two meanings inside History (job cost, category amount).

## 9. Reconsider when

- Motorcycle state starts to need data from History or Document intake (a two-way dependency would appear);
- wrong suggestions confirmed out of habit appear in practice;
- matching invoice names during the import of past invoices takes too much tapping (D5);
- the delay between confirming an invoice and the current state turns out to matter after all [C153];
- the visit history must be available offline [C149];
- a second vehicle is added [C151];
- distance-based reminders (CH2) need so much from Motorcycle state that Reminders starts to repeat its rules.
