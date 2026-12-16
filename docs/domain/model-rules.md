# Model rules: motolog

Decision record: [0001. Boundaries between domain models](../adr/0001-model-boundaries.md) (Accepted, option V2 with item matching at invoice review, S2). Context map: [context-map.md](context-map.md). Event, policy and hot spot numbers refer to [motolog.es.md](motolog.es.md); C numbers refer to [corpus.md](corpus.md).

## 1. Summary

- Four domain modules: MotorcycleState (core), DocumentIntake, History, Reminders. Web uses only their public contracts, and no module depends on Web.
- Only the dependencies listed in section 4 are allowed; everything else is forbidden, also for a new module. MotorcycleState depends on no other module.
- Safety first: an item is overdue as soon as the first of its limits passes; an item without a known last time done shows "no data" until a visit gives it; neither ever looks current.
- The latest odometer reading is the one with the newest date (same date: the higher one); a reading can be corrected or deleted, also offline, and a visit correction replaces the visit's reading.
- Nothing from an invoice or from the manual counts before the rider confirms it. The same invoice is recognised at upload and again at confirmation.
- Aggregates: Motorcycle; InvoiceReview and ItemListReview; Visit and Cost; BookVisitReminders, OdometerReminder and Booking.
- A lost "Record jobs done" is on the safe side; a lost visit correction is dangerous and must not be lost silently. What the correction carries is fixed; only the technical way is open (HS20).

## 2. Modules

| Model | Module name | Purpose in one sentence |
| --- | --- | --- |
| Motorcycle state | MotorcycleState | Tells the rider at any moment, also offline, what is due, what is overdue and how much is left. |
| Document intake | DocumentIntake | Turns invoice photos and the owner's manual into data the rider has confirmed, including which item each job belongs to. |
| History | History | Keeps what was actually done on the motorcycle, with jobs, costs, invoice photos and notes. |
| Reminders | Reminders | Reminds the rider to book a visit, before a booked visit and to note the odometer reading, never annoyingly. |
| (interface) | Web | Shows the domain to the rider; holds no domain rules. |

## 3. Boundary rules

| ID | Rule | Why | Evidence | Guard |
| --- | --- | --- | --- | --- |
| AR1 | Every domain concept belongs to exactly one module (e.g. the due point only to MotorcycleState). | A due point computed in History would give a second answer to "what is due". | ADR 0001 §5 V2; context-map.md §2 (words that must not enter); C167 | architecture test now for the placement of types; the rest with the feature (behavior tests) |
| AR2 | MotorcycleState depends on no other module. A visit identifier it keeps is only a value given by the sender; it never asks History about it. | The core would start to need History or DocumentIntake, and a two-way dependency would appear. | ADR 0001 §8, §9; C167, C184 | architecture test, now |
| AR3 | The dependency graph between modules has no cycles. | A cycle ties two models together, so one cannot change without the other. | ADR 0001 §6 (two-way dependencies: 0); C167 | architecture test, now |
| AR4 | A module uses another module only through its public contract; everything else stays hidden. | DocumentIntake writing a visit straight into History's data would skip "Record service visit". | context-map.md §3; CLAUDE.md (architecture rules); C167 | architecture test, now |
| AR5 | Reminders only listens to events from MotorcycleState and History and sends them no command; a booking clears no item. | A booked visit that clears an item hides a job that may not happen (the mechanic lacks the part). | context-map.md §3; C137, C138, C169 | architecture test now for the direction; behavior test with the feature for "a booking clears no item" |
| AR6 | Only DocumentIntake uses the external document reader, and only Reminders uses the notification channel. | History reading an invoice photo itself would bypass the rider's review. | ADR 0001 §8; context-map.md §1; HY1 (`hypothesis`: the reader is external); C166 | architecture test, with the feature |
| AR7 | Only the dependencies in section 4 are allowed; every other dependency is forbidden, also for a new module, until the expert adds it to the table. | Reminders reading invoices under review in DocumentIntake would create a relation nobody decided. | ADR 0001 §5 V2 (relations); C166 | architecture test, now |
| AR8 | Web may depend only on the public contracts of the four modules, not on their internals, and contains no domain rules. | A page computing "overdue" itself would give a second, possibly different answer. | C165 | architecture test now for the dependencies; "no domain rules" only partly by an architecture test, the rest by behavior tests with the feature |
| AR9 | No module depends on Web. | MotorcycleState formatting a date with a Web component would tie the core to the screen. | C165 | architecture test, now |

"Now" means together with the first, still empty module skeletons: a rule must match real types, otherwise it passes without checking anything (CLAUDE.md).

## 4. Allowed dependencies

Rows depend on columns.

| Depends on → | MotorcycleState | DocumentIntake | History | Reminders | Web |
| --- | --- | --- | --- | --- | --- |
| MotorcycleState | – | no | no | no | no |
| DocumentIntake | yes (query, command) | – | yes (command) | no | no |
| History | yes (command, query) | no | – | no | no |
| Reminders | yes (events) | no | yes (events) | – | no |
| Web | yes (contract only) | yes (contract only) | yes (contract only) | yes (contract only) | – |

## 5. Invariants

| ID | Always true | Broken when (example) | Guarded by aggregate | Evidence | Guard |
| --- | --- | --- | --- | --- | --- |
| INV1 | An item is overdue as soon as the first of its limits (km or date) passes, counted from the latest known odometer reading and today; it never looks current then. | Oil has 6,000 km or one year; the year has passed but the km have not, and the app shows "800 km left". | none: computed every time the current state is shown, because time alone can make an item overdue | C59, C93, C108, C128, R9 | behavior test, with the feature |
| INV2 | When an agreement with the mechanic moves a due point, the rule's passed date stays visible until the job is done, also through winter. An agreement opens again when, after a correction, the visit that closed it no longer holds the agreed job (the same item and the same kind, replacement or check); that the visit still exists or holds another job for this item is not enough to keep it closed. | Pads moved to April; in December the list shows them as fine. Or: the agreement was about a brake fluid replacement, the correction removes that replacement from the visit but a brake fluid check stays, and the agreement stays closed. | Motorcycle | C113, C129, C180, C185, P5, P24 | behavior test, with the feature |
| INV3 | The latest known odometer reading is the one with the newest date, not the one added last; with the same date, the higher reading wins. A reading can be corrected or deleted, also offline, and the state is recalculated at once. A visit correction replaces the reading of that visit; the old value stops counting. | An invoice from 2022 uploaded today replaces yesterday's reading. Or: the visit's reading is corrected from 52,000 to 25,200 km, and 52,000 still counts as the latest. | Motorcycle | C144, C150, C168, C171, C181, P13, P24, P26 | behavior test, with the feature |
| INV4 | The next due point is counted from the most recent job, wherever it was done, with the rule in force. | An older invoice added later moves the oil due point back. | Motorcycle | C48, C86, C107, C135, P4 | behavior test, with the feature |
| INV5 | Unconfirmed data from an invoice or from the manual's item list changes neither the history nor the due points. | The reader misreads "płyn ham." and the brake fluid due point is reset before the rider reviews the invoice. | InvoiceReview, ItemListReview | C67, C90, C160, R6 | behavior test, with the feature |
| INV8 | The same reminder is sent at most once a day; all "book a visit" reminders go out as one combined reminder a day. | When coverage returns, three overdue "book a visit" reminders arrive at once. | BookVisitReminders, OdometerReminder | C112, C177, AC12.4 | behavior test, with the feature |
| INV9 | An item with a rule but without a known last replacement or check never looks current: it shows "no data", separately from the current items, until the rider gives when it was last done. Without an invoice she gives it by recording a visit by hand in History (6), which reaches MotorcycleState through "Record jobs done"; there is no separate command in MotorcycleState. | Brake fluid comes from the manual's list, no invoice has it, and the app shows "2 years left" counted from the day the list was confirmed. Or: a visit correction removes the only known brake fluid replacement, and the item looks current. | Motorcycle (holds "none" for the last replacement or check); the status is computed when shown, like INV1 | C121, C122, C179, C184, C186, P24 | behavior test, with the feature |

INV6 and INV7 were withdrawn; their numbers stay unused. INV6 ("a booking clears no item") is now part of AR5 (C169). INV7 ("one invoice gives one visit") is a check, not an invariant: a duplicate does not move any due point (same date, same jobs).

Checks that are not invariants (behavior tests, with the feature):

- The same invoice (invoice number and workshop, possibly also the date) is recognised and no second visit is recorded (P3; C68, C91, C139, C175). It is checked at upload and a second time at confirmation, because two copies can wait for review and the number may have been misread at upload (C182).
- An odometer reading lower than a reading with an earlier date asks for confirmation and does not block; the comparison goes by the date of the reading, not the order of entry (P25; C168).

## 6. Aggregates

### Motorcycle

- Model: MotorcycleState.
- Holds together:
  - the items with their rules; for each item, separately, the last replacement and the last check (date, odometer reading, visit identifier, or "none"), used only for calculation (INV4, INV9);
  - agreements and the "rule date passed" mark; a closed agreement remembers the visit identifier of the job that closed it, and opens again when, after a correction, that visit no longer holds the agreed job (same item, same kind) (INV2, C184, C185);
  - the odometer readings, including season marks; a reading from a visit remembers its visit identifier, so that a correction replaces it (INV3, C184).
  - Confirming the item list from the manual adds all its items in one step or none (C162, C173).
- Visit identifiers are values given by History in its commands; MotorcycleState never asks History about them (AR2, C184).
- Commands: Take over the confirmed item list (P23), Add item (34), Record jobs done (from History: visit identifier, item identifier, kind, date, odometer reading; also for a visit entered by hand to give the last time done of an item with "no data", C186), visit correction (from History, P24: the visit identifier; per affected item the last remaining replacement and the last remaining check, each or "none"; the corrected odometer reading; how it arrives is open, HS20), Choose rule (14), Change rule (15), Mark item as judged (16), Record agreement (17), Note odometer reading (21), Correct odometer reading (39), Delete odometer reading (40), Mark start of season (28), Mark end of season (29).
- Events: Item added to the list (34), Rule chosen for item (14), Rule changed (15), Item marked as judged by the mechanic or by wear (16), Agreement with the mechanic made (17), Agreement activated (18), Agreement closed (19), Agreement reopened (41), Odometer reading noted (21), Odometer reading corrected (39), Odometer reading deleted (40), Season started (28), Season ended (29).
- Refers to by identifier only: visits of History (identifier given by the sender, never looked up; AR2).
- Deliberately outside: "overdue", "km left" and "no data" (computed when shown, INV1, INV9; event 20 is a moment in time, not a recorded change); the trip plan (22; no invariant, aggregate not decided); the full job history, invoices, bookings and reminders.

### InvoiceReview

- Model: DocumentIntake.
- Holds together: one invoice under review: photo, data read, corrections, the item matched to each line, and the state "under review" or "confirmed" (INV5).
- Commands: Add invoice photo (1), Read invoice data (P1), Correct invoice data (3), Match invoice line to item (36), Confirm invoice data (4).
- Events: Invoice photo added (1), Invoice data read (2), Invoice data corrected (3), Invoice line matched to item (36), Invoice data confirmed (4), Duplicate invoice detected (5; at upload or at confirmation).
- Refers to by identifier only: items of MotorcycleState; a new item is added through MotorcycleState (34, P19).
- Deliberately outside: the list of invoices already recorded (a read model used for the check at upload and at confirmation, P3); the visit, which History records after confirmation (P2).

### ItemListReview

- Model: DocumentIntake.
- Holds together: the item list read from the owner's manual, under review until the rider confirms it once (INV5).
- Commands: Upload owner's manual (32), Create item list from the manual (P18), Confirm item list (37).
- Events: Owner's manual uploaded (32), Item list created (33), Item list confirmed (37).
- Refers to by identifier only: nothing; after confirmation the list is handed to MotorcycleState (P23).
- Deliberately outside: the item list in force (MotorcycleState).

### Visit

- Model: History.
- Holds together: one visit as a whole: date, odometer reading, place, jobs (item identifier, text as written, kind, result, cost), invoice number, invoice photo and notes. A correction changes the visit as a whole, including its odometer reading (C163, C176, C181). A visit entered by hand also gives the last time done of an item with "no data" when there is no invoice (C121, C122, C186).
- Commands: Record service visit (6), Attach invoice photo (12), Add note (13), Correct service visit (38).
- Events: Service visit recorded (6), Item replaced (7), Item checked (8), Accessory installed (9), Item repaired (10), Roadworthiness test done (11), Invoice photo attached to visit (12), Note added to visit (13), Service visit corrected (38).
- Refers to by identifier only: items of MotorcycleState.
- After a correction, History works out for every affected item the last remaining replacement and the last remaining check from all its visits and sends them with the visit identifier and the corrected odometer reading (P24, HS20).
- Deliberately outside: costs outside the workshop (Cost); "when was it last done" (Q1) and the yearly cost overview (Q9), which are read models.

### Cost

- Model: History.
- Holds together: one cost outside a workshop visit: date, amount, cost category (R14). No invariant ties it to visits.
- Commands: Record cost (30).
- Events: Cost recorded (30).
- Refers to by identifier only: nothing.
- Deliberately outside: visits; the yearly overview (read model).

### BookVisitReminders

- Model: Reminders.
- Holds together: the "book a visit" rhythm for all due points and the time of the last combined reminder, so that at most one goes out a day (INV8, C177).
- Commands: Send reminder (P10).
- Events: "Book a visit" reminder sent (24).
- Refers to by identifier only: items of MotorcycleState (from the event "due point changed").
- Deliberately outside: the due point rules (MotorcycleState); bookings (Booking).

### OdometerReminder

- Model: Reminders.
- Holds together: the date of the latest reading and the season state as received from MotorcycleState, and the time of the last reminder (INV8, P20).
- Commands: Send odometer reminder (P20).
- Events: Odometer reminder sent (35).
- Refers to by identifier only: nothing.
- Deliberately outside: the readings themselves (Motorcycle).

### Booking

- Model: Reminders.
- Holds together: one booked visit: its date, the reminders 2 days, 1 day and 2 hours before, and whether they were stopped (C62, C98, C178).
- Commands: Mark visit as booked (25), Send visit reminder (P11), Stop visit reminders (27).
- Events: Visit booked (25), Visit reminder sent (26), Visit reminders stopped (27).
- Refers to by identifier only: nothing; whether a recorded visit fulfils a booking is a hypothesis (P16, HY5).
- Deliberately outside: items and due points (a booking clears no item, AR5).

## 7. Rules that may wait

| Rule | Accepted delay | Evidence |
| --- | --- | --- |
| "Record jobs done" (with the visit identifier) from History updates the due points in MotorcycleState (P4, P6, P13, P17, P21), also for a visit entered by hand. | A few minutes. If the command is lost, the item stays due, overdue or "no data": the safe side (HS19). | C153, C161, C170, C184, C186 |
| A visit correction recalculates every item it touches, reopens an agreement whose closing visit no longer holds the agreed job (same item, same kind) and replaces the visit's odometer reading (P24). It carries the visit identifier, per affected item the last remaining replacement and the last remaining check (each or "none"), and the corrected odometer reading. | Not stated. A lost correction is dangerous, because an item reset by mistake looks current; it must not be lost silently. Only the technical way is open (HS20). | C163, C170, C180, C181, C183, C184, C185 |
| An agreement closes when the record of the agreed job arrives (P6). | As "Record jobs done". | C22, C60, C153 |
| "Book a visit", visit and odometer reminders (P10, P11, P20). | Driven by time. | C62, C111, C132, C136 |
| "Start of the season" agreements become active (P8). | After the start of the season is marked. | C74 |
| A recorded visit fulfils its booking (P16). | `hypothesis` (HY5). | none |

## 8. Decisions

| Decision | Evidence | Rejected option |
| --- | --- | --- |
| Module names MotorcycleState, DocumentIntake, History, Reminders; AR1 to AR9 accepted. | C167 | – |
| Web depends only on the public contracts of the four modules and holds no domain rules; no module depends on Web. | C165 | – |
| Only the listed dependencies are allowed, also for a new module (AR7); AR6 is checked only with the feature. | C166 | – |
| A noted odometer reading can be corrected or deleted, also offline; a lower reading than one with an earlier date asks for confirmation and does not block. | C168 | (a) correction without confirmation; (b) no correction, only a newer reading replaces it |
| "A booking clears no item" moved from INV6 to AR5 as a behavior test. | C169 | – |
| A lost "Record jobs done" is safe; a lost visit correction is dangerous and must not be lost silently. | C170 | – |
| With the same date, the higher odometer reading wins. | C171 | (b) the reading added later wins; (c) readings carry a time of day |
| MotorcycleState has one aggregate, Motorcycle. The Architect's hypothesis of concurrent offline and online changes was withdrawn: only the rider enters data. | C172, C173 | (B) one aggregate per item plus an odometer log |
| The same invoice is recognised and no second visit is recorded; INV7 is a check, not an invariant. | C174, C175 | (A) a register of all invoices as one aggregate; a warning only (C174, replaced) |
| History has the aggregate Visit; costs outside the workshop are a separate Cost. | C176 | – |
| One combined "book a visit" reminder a day. | C177 | (a) once a day per reminder; (c) at most one notification a day in total |
| Aggregates Booking, InvoiceReview and ItemListReview. | C178 | – |
| An item with a rule but without a known last replacement or check shows "no data" and never looks current (INV9). | C179 | – |
| An agreement closed by a wrongly matched job opens again after the visit is corrected. | C180 | – |
| A visit correction also corrects the visit's odometer reading; the old value stops counting. | C181 | – |
| The same invoice is checked at upload and again at confirmation. The earlier statement that a check at upload is enough was removed. | C182 | check at upload only |
| What a visit correction carries is fixed (visit identifier; per affected item the last remaining replacement and the last remaining check, each or "none"; corrected odometer reading); a closed agreement and a reading from a visit remember their visit; "Record jobs done" carries the visit identifier; MotorcycleState never asks History (AR2). | C183, C184 | (b) one last remaining job per item, which gives the replacement rule a wrong date when only a check remains |
| An agreement opens again only when its closing visit no longer holds the agreed job (same item, same kind); that the visit still exists or holds another job for this item is not enough to keep it closed. | C185 | – |
| Without an invoice, the rider gives the last time done of an item with "no data" by a visit entered by hand in History; no new command in MotorcycleState. | C186 | – |

## 9. Open points

| Point | Rule it could change |
| --- | --- |
| What the rider enters when she does not know the exact date or odometer reading of the last time done of an item with "no data" (C186). | INV9 |
| Whether the date is part of the identity of an invoice (C139). | the duplicate check (P3) |
| HS13: a rule changed between two jobs; HY3: automatic switch after 48,000 km. | INV4 |
| HS19: a lost "Record jobs done" (technical). | section 7 |
| HS20: how a visit correction reaches MotorcycleState without being lost silently (technical way only; the content is fixed). The order of arrival also belongs here: an older "Record jobs done" of the same visit arriving after its correction must not undo the correction. | INV1, INV2, INV3, INV9, section 7 |
| With the fixed content of the correction, MotorcycleState sees that the closing visit still holds the agreed job only while that visit's job is the last remaining one of its kind; when a later job of the same item and kind exists, the content does not say whether the closing visit still holds it (C184, C185). | INV2, HS20 |
| HY1: the external document reader. | AR6 |
| HY5 and HS9: a recorded visit fulfilling a booking; a cancelled or moved booking. | Booking |
| HS17: the number of days for the odometer reminder in the season. | OdometerReminder |
| Extending "newest date wins" from invoices to quick notes and season marks is our reading of C144 (P13). | INV3 |
| The trip plan has no invariant and no aggregate yet. | Motorcycle |
| HS8 (failed roadworthiness test), HS10 (symptom noticed), HS16 and HS18 (topping up, invoice without jobs). | Visit, Motorcycle, InvoiceReview |
| PRD Q2 and Q3: "book a visit" for distance-based due points and an out-of-date "km left" (CH2). | BookVisitReminders, AR7 if a new relation is needed |
