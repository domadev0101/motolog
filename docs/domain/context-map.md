# Context map: motolog

Decision record: [0001. Boundaries between domain models](../adr/0001-model-boundaries.md) (Accepted, option V2 with item matching at invoice review, S2).

Main questions Q1 to Q11 are defined in the decision record. Event, policy and hot spot numbers refer to docs/domain/motolog.es.md.

## 1. Map

Arrows point from downstream to upstream.

```mermaid
flowchart LR
    DI["Document intake"]
    H["History"]
    MS["Motorcycle state"]
    R["Reminders"]

    DI -->|"Open-Host Service"| H
    DI -->|"Conformist"| MS
    H -->|"Conformist"| MS
    R -->|"Anti-Corruption Layer"| MS
    R -->|"Anti-Corruption Layer"| H
```

Motorcycle state depends on no other model.

External, outside the models: the document reader (HY1), used by Document intake; the notification channel, used by Reminders.

## 2. Models

### Motorcycle state

- Purpose: tell the rider at any moment, also offline, what is due, what is overdue and how much is left [C1, C148, C150].
- Type: core; capability (used by the current state view, Document intake, History, Reminders and the trip view).
- Main questions:
  - Q2 What is due, overdue, how much is left: single model (rules that change; jobs done arrive as commands from History). An item with a rule but without a known last replacement or check shows "no data", separately from the current items, and never looks current [C179]; without an invoice, the rider gives the last time done by a visit entered by hand in History, which arrives as "Record jobs done" [C186].
  - Q3 Latest known odometer reading: single model (newest date wins [C144]; with the same date, the higher reading wins [C171]; a noted reading can be corrected or deleted, also offline [C168]; a visit correction replaces the visit's reading [C181]).
  - Q11 Items and rules: source of truth; the item list is the language History and Document intake conform to.
  - Q6 Due points during a trip and after the return: composition of Q2 and the trip plan.
  - Q10 Km per season: composition of season marks and readings.
- Commands, events, read models:
  - Commands: Take over the confirmed item list and its rules from the manual (from Document intake, P23; due points count at once [C162]), Add item (34; by the rider, also during invoice review), Record jobs done (from History: visit identifier, item identifier, kind, date, odometer reading; also for visits entered by hand), visit correction (from History, P24: visit identifier; per affected item the last remaining replacement and the last remaining check, each or "none"; corrected odometer reading [C184]), Choose rule (14; only for a rule other than the manual's [C162]), Change rule (15), Mark item as judged (16), Record agreement (17), Note odometer reading (21), Correct odometer reading (39), Delete odometer reading (40), Plan trip (22), Mark start of season (28), Mark end of season (29). There is no separate command for giving the last time done of an item with "no data" [C186].
  - Events: Item added to the list (34), Rule chosen for item (14), Rule changed (15), Item marked as judged by the mechanic or by wear (16), Agreement with the mechanic made (17), Agreement activated (18), Agreement closed (19), Agreement reopened (41), Item became overdue (20), Odometer reading noted (21), Odometer reading corrected (39), Odometer reading deleted (40), Trip planned (22), Season started (28), Season ended (29).
  - Policies: P4, P5, P6, P7, P8, P9, P13, P17, P21, P22, P23, P24, P25, P26 (P4, P6, P13, P17 and P21 run on "Record jobs done"; P24 runs on the visit correction and reopens an agreement only when its closing visit no longer holds the agreed job, the same item and the same kind [C185]; P25 asks the rider to confirm a reading lower than one with an earlier date and does not block; P26 recalculates the state at once after a reading is corrected or deleted, also offline); P14 is a hypothesis (HY3).
  - Read models: Current state of the motorcycle, Periodic maintenance schedule, Open agreements, Km ridden per season, trip view, item list. A copy of the last time each item was done, kept separately for the last replacement and the last check (date, odometer reading, visit identifier, or "none"), fed by "Record jobs done" and the visit correction and used only for calculation; it does not answer Q1.
  - Visit identifiers: a closed agreement remembers the visit whose job closed it, and a reading from a visit remembers its visit [C184]. The identifier is only a value given by History in its commands; Motorcycle state never asks History about it, so it still depends on no other model (AR2 in docs/domain/model-rules.md).
- Key words: item (a part, fluid or task with rules [C84]); rule (distance and/or time interval from the last time done, whichever comes first [C85, C128]); agreement with the mechanic [C21]; judged by the mechanic or by wear [C92]; due point; overdue; no data [C179]; rule date passed [C113, C129]; latest known odometer reading [C144]; season [C13]; trip [C147]. Every kind of inspection is generalized to "job done" (replacement or check).
- Words that must not enter: invoice line, text as written on the invoice, price, total, workshop or place (it does not matter where a job was done [C48]), invoice photo, note, cost category, booked visit, list under review.
- Archetype: rules, worth a closer look (rules are data the rider changes [C45, C135]; she does not need the source of each due point shown [C154]); quantity, worth a closer look (km and time intervals in one rule). The catalog has no entry for maintenance schedules and due dates.

### Document intake

- Purpose: turn invoice photos and the owner's manual into data the rider has confirmed, including which item each job belongs to and which items the manual brings, without retyping [C110, C133, C67, C158, C160].
- Type: supporting; product (a process with the state "under review"), using the generic document reader (HY1).
- Main questions:
  - Q8 Is the data read from an invoice correct, and which item does each line belong to: source of truth (nothing counts before confirmation [C90]; the same invoice does not create a second visit [C91, C139], checked at upload and again at confirmation [C182]). The same holds for the item list read from the manual: it counts only after the rider confirms it [C160].
- Commands, events, read models:
  - Commands: Upload owner's manual (32), Create item list from the manual (P18, as a list under review), Confirm item list (37), Add invoice photo (1), Read invoice data (P1), Correct invoice data (3), Match invoice line to item (36), Confirm invoice data (4).
  - Events: Owner's manual uploaded (32), Item list created (33, under review), Item list confirmed (37), Invoice photo added (1), Invoice data read (2), Invoice data corrected (3), Invoice line matched to item (36), Invoice data confirmed (4), Duplicate invoice detected (5; at upload or at confirmation).
  - Policies: P1, P2 (sends "Record service visit" to History), P3 (at upload and again at confirmation, because two copies can wait for review and the number may have been misread [C182]), P18, P19 (a line that matches no item: the rider adds a new item through Motorcycle state (34) or matches the line to an existing item, before confirming), P23 (sends the confirmed item list to Motorcycle state).
  - Read models: Item list under review (from the manual), Invoice data under review with a suggested item per line, item list (from Motorcycle state), Invoices already recorded (invoice number and workshop, possibly date).
- Key words: invoice; invoice photo; invoice line with price; total; correction; suggested item; match; confirmation; invoice number and workshop as the identity of an invoice [C139]; owner's manual and its schedule table; item list under review; item (as the identifier from the item list of Motorcycle state).
- Words that must not enter: due point, rule in force, agreement, overdue, booked visit.
- Archetype: none (pricing is a false friend: a paid price is recorded, there are no price rules).

### History

- Purpose: keep what was actually done on the motorcycle, with jobs, costs, invoice photos and notes [C64, C69, C75].
- Type: supporting; capability (visits come from invoices and by hand [C121, C122]).
- Main questions:
  - Q1 When was an item last replaced or checked: source of truth, by item identifier (latest date, not the order of adding [C86]).
  - Q7 What was done at a visit, what it cost, where the invoice is: source of truth.
  - Q9 Yearly cost overview: composition inside History (every visit counts as workshop service [C143]; costs outside the workshop are recorded here [R14]).
- Commands, events, read models:
  - Commands: Record service visit (6; from Document intake with matched items, or by hand with items picked from the item list of Motorcycle state; by hand also to give the last replacement or check of an item that shows "no data" when there is no invoice [C186]), Attach invoice photo (12), Add note (13), Correct service visit (38; after the visit was recorded, e.g. a job matched to the wrong item [C163] or a wrong odometer reading [C181]), Record cost (30). After a visit is recorded, History sends "Record jobs done" with the visit identifier to Motorcycle state. After a visit is corrected, History works out for every affected item the last remaining replacement and the last remaining check from all its visits and sends them, with the visit identifier and the corrected odometer reading, to Motorcycle state (P24) [C184]; how it is passed on is open (HS20), and it must not be lost silently [C170].
  - Events: Service visit recorded (6), Item replaced (7), Item checked (8), Accessory installed (9), Item repaired (10), Roadworthiness test done (11), Invoice photo attached to visit (12), Note added to visit (13), Service visit corrected (38), Cost recorded (30). Fluid topped up (31) is parked (HS16).
  - Read models: Service history, Overview of the last time each item was done (item names from the item list of Motorcycle state), search, printable history [R16], Yearly cost overview.
- Key words: visit (an occasion that took place [C122]); job and its kind (replacement, check with result, installation, repair, upgrade [C88]); item (identifier from the item list of Motorcycle state) and the text as written on the invoice; place; cost; note; invoice photo; cost category. The big inspection and pre-trip and post-trip inspections are generalized to "visit" [C145].
- Words that must not enter: rule, due point, agreement, overdue, booked visit, reminder.
- Archetype: accounting is a false friend (a list of costs with a sum); quantity, worth a closer look (a currency other than PLN is not ruled out [C155]).

### Reminders

- Purpose: remind the rider to book a visit and before a booked visit, never annoyingly [C111, C112, C62].
- Type: supporting; product (rhythm with its own state per item and per booking).
- Main questions:
  - Q4 Do I need to book a visit now: source of truth for the "book a visit" rhythm (due points come from Motorcycle state).
  - Q5 When is my booked visit, should I be reminded: source of truth for booked visits and their reminders.
- Commands, events, read models:
  - Commands: Send reminder (P10), Mark visit as booked (25), Send visit reminder (P11), Stop visit reminders (27), Send odometer reminder (P20).
  - Events: "Book a visit" reminder sent (24), Visit booked (25), Visit reminder sent (26), Visit reminders stopped (27), Odometer reminder sent (35).
  - Policies: P10, P11, P20; P16 is a hypothesis (HY5).
  - Read models: Booked visits; a copy of due points, season state and the date of the latest odometer reading, fed by Motorcycle state.
- Key words: reminder; rhythm (illustration only, not a rule [C63]); booked visit; stop reminders; at most once a day [AC12.4].
- Words that must not enter: clearing an item (a booking clears no item [C137, C138]), job, invoice, rule.
- Archetype: availability is a false friend (the booking is made by phone with the mechanic [C39]; nobody competes for a slot).

## 3. Relations

| Downstream | Upstream | Pattern | Intent | What crosses the boundary | Why |
| --- | --- | --- | --- | --- | --- |
| Document intake | History | Open-Host Service | command | "Record service visit": date, odometer reading, place, jobs (item identifier confirmed by the rider, text as written, kind, result, cost), invoice number, invoice photo (P2) | Visits also come by hand [C121, C122]; History offers one entry that does not know the steps before it. |
| Document intake | Motorcycle state | Conformist | query and command | the item list for matching (36); "Add item" during review (34, P19); the item list and its rules from the manual once the rider has confirmed it (37, P23) | The item list is the core's language; the rider confirms matches while she reviews the invoice [C158] and the manual's list once [C160], so only confirmed data reaches the core (D1, D2). |
| History | Motorcycle state | Conformist | command and query | "Record jobs done": visit identifier, item identifier, kind (replacement or check), date, odometer reading (P4, P6, P13, P17, P21), also for visits entered by hand [C186]; the correction of a recorded visit (38): visit identifier, for every affected item the last remaining replacement and the last remaining check (each or "none"), and the corrected odometer reading, after which every affected item is recalculated, an agreement whose closing visit no longer holds the agreed job (same item, same kind) opens again, and the visit's reading is replaced (P24; how it is passed on is open, HS20); the item list for visits entered by hand | History knows what must happen next, so it is a command; the core depends on no other model. The visit identifier is only a value given by History; Motorcycle state never asks History about it, so AR2 stays in force [C184]. A delay of a few minutes is accepted [C153]; a lost "Record jobs done" is open (HS19) and on the safe side; a lost correction is dangerous, because an item reset by mistake looks current, and it must not be lost silently [C163, C170]. |
| Reminders | Motorcycle state | Anti-Corruption Layer | event | due point changed, season started or ended, date of the latest reading (P10, P20) | Reminders follow the due points without copying the due point rules. |
| Reminders | History | Anti-Corruption Layer | event | "Service visit recorded" (P16, HY5) | A recorded visit may fulfil a booking and stop its reminders. |

## 4. Words with more than one meaning

| Word | Meaning per model |
| --- | --- |
| Item | Motorcycle state: a part, fluid or task with rules [C84]; owner of the item list. Document intake: an invoice line with a price [AC6.1] and a row of the manual's schedule table [C133], both inside one model (accepted); a line is matched to an item of Motorcycle state. History: the item identifier from Motorcycle state, kept with the text as written on the invoice. |
| Visit | History: an occasion that took place, with jobs [C122]. Reminders: a booked visit that may not take place or may not include the planned job [C138]. Motorcycle state: only a visit identifier given by History, kept with a closed agreement and with a reading from a visit [C184]. |
| Check | History: a kind of job with a result such as "still fine" [C61]. Motorcycle state: what restarts an inspection rule; a replacement also counts [C117, P17]. The rider's pre-ride check is out of scope [C80]. |
| Cost | History: the cost of a job or a visit, and an amount in a cost category; every visit counts as workshop service in the yearly overview [C143]. Both inside one model (accepted). |
| Inspection | History: a visit (big inspection, pre-trip, post-trip [C145]). Motorcycle state: the roadworthiness test is an item with its own rule [AC7.4]. |
| Season | Motorcycle state: owns start and end; activates agreements (P8). Reminders: reads the season state to switch the odometer reminder [C136]. |

## 5. Flow check

| Flow (motolog.es.md) | Models it passes through |
| --- | --- |
| 2.1 Bringing in the manual and the history | Document intake (32, 33, 37) → Motorcycle state (P23). Document intake (1 to 3, 36, 4, 5; if needed Add item 34 in Motorcycle state) → History (6 by P2) → Motorcycle state ("Record jobs done") |
| 2.2 Service visit | History (6 to 13; by hand with items picked from the item list, also to give the last time done of an item with "no data") → Motorcycle state ("Record jobs done": P4, P6, P13, P17, P21) and Reminders (P16, hypothesis). History (38) → Motorcycle state (P24: recalculation, 41 if the closing visit no longer holds the agreed job, the visit's reading replaced; how the correction is passed on is open, HS20). Event 31 parked (HS16). |
| 2.3 Deadlines and agreements | Motorcycle state (34, 14 to 20, 41) → Reminders (P10 by a due point change) |
| 2.4 Between visits | Motorcycle state (21, 39, 40, 22; P25, P26) → Reminders (35 by P20; 24 by P10); Reminders (25, 26, 27). Event 23 "Symptom noticed" has no model (HS10). |
| 2.5 Season and costs | Motorcycle state (28, 29; P8) → Reminders (P20); History (30) |

## 6. Open points

- HS19: the command "Record jobs done" from History may be lost; History then shows the job while Motorcycle state still shows the item as due. Technical, to be settled during the build [C161].
- The rider may confirm a wrong suggestion out of habit (accepted risk in the decision record). She can correct the recorded visit in History (38); the due points of every item the correction touches, including an item reset by mistake, are then recalculated in Motorcycle state, an agreement whose closing visit no longer holds the agreed job opens again and the visit's reading is replaced (P24) [C163, C180, C181, C185]. What the correction carries is fixed [C184]; only how History passes it to Motorcycle state is open (HS20, technical), including that an older "Record jobs done" of the same visit arriving later must not undo the correction.
- With the fixed content of the correction, Motorcycle state sees that the closing visit still holds the agreed job only while that visit's job is the last remaining one of its kind; when a later job of the same item and kind exists, the content does not say it (HS20; C184, C185).
- What the rider enters when she does not know the exact date or odometer reading of the last time done of an item with "no data" [C186].
- Whether Document intake remembers earlier matches so that a known invoice name is suggested again: `hypothesis`; it decides how much tapping the import of past invoices takes (D5).
- HS8: a failed roadworthiness test has no step yet; it would touch History and Motorcycle state (CH4).
- HS9: a cancelled or moved booking is open; it stays in Reminders (CH8).
- HS10: a symptom noticed while riding has no model; where it lands is a hypothesis (CH5).
- HS13 and HY3: a rule changed between two jobs, and the automatic switch after 48,000 km; both inside Motorcycle state (CH3).
- HS16 and HS18: topping up as a job kind, an invoice without a list of jobs; they would touch Document intake, History and Motorcycle state (CH6).
- HY1: the document reader is external and its choice is a team decision.
- HY5: whether a recorded visit fulfils a booking (P16).
- PRD Q2 and Q3: "book a visit" for distance-based due points and an out-of-date "km left"; they cross the boundary between Motorcycle state and Reminders (CH2).
- If Motorcycle state ever needs data from History or Document intake, a two-way dependency appears and the boundary must be reconsidered.
