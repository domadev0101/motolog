# Event Storming: MotoLog

Status: draft. HS1, HS2, HS3, HS4, HS5, HS6, HS7, HS11, HS12, HS14 and HS15 answered; HS13, HS16 and HS18 parked by the expert; HS9 and HS17 narrowed; HS8, HS10, HS19 and HS20 open. Sources: context/interview.md, context/prd.md, expert answers. Evidence: docs/domain/corpus.md.

## 1. Legend

- **Event**: something that happened in the domain and matters to the rider. Past tense, her language.
- **Command**: the intention that causes an event.
- **Actor**: who or what issues the command: a person (Rider), time, or an external system.
- **Policy** (P1, P2, ...): "whenever <event>, then <command>".
- **Read model**: the information the actor needs to decide.
- **External system**: something outside the rider's control that takes part in the flow.
- **Hot spot** (HS1, HS2, ...): a contradiction, gap or vague word, with a question to the expert.
- **Hypothesis** (HY1, HY2, ...): an element without evidence yet.
- Evidence is given as corpus IDs in brackets, e.g. [C3, C7]. `hypothesis` means no evidence yet; see section 6.

## 2. Flows

### 2.1 Bringing in the manual and the history

| # | Event | Command | Actor | Read model | Evidence |
| --- | --- | --- | --- | --- | --- |
| 32 | Owner's manual uploaded | Upload owner's manual | Rider | Periodic maintenance schedule | [C133] |
| 33 | Item list created (from the manual, as a list under review) | Create item list from the manual (P18); items from invoices are added by the rider during invoice review (34, P19) | Document reader, external system (`hypothesis`, HY1) | Periodic maintenance schedule | [C133, C134, C159] |
| 37 | Item list confirmed | Confirm item list (she reviews the list generated from the manual once and confirms it; confirming also adopts the manual's rules, and due points count at once; until then its rules count for no due point) | Rider | Item list under review, Periodic maintenance schedule | [C160, C162] |
| 1 | Invoice photo added | Add invoice photo | Rider | Folder of invoices | [C110, C70, C133] |
| 2 | Invoice data read | Read invoice data (P1) | Invoice reader, external system (`hypothesis`, HY1) | Invoice photo | [C110] |
| 3 | Invoice data corrected | Correct invoice data | Rider | Invoice data under review | [C67, C76] |
| 36 | Invoice line matched to item | Match invoice line to item (the app suggests, the rider confirms or changes) | Rider | Invoice data under review, item list | [C158] |
| 4 | Invoice data confirmed | Confirm invoice data | Rider | Invoice data under review | [C67, C90] |
| 5 | Duplicate invoice detected (at upload and again at confirmation) | (P3) | Policy | Invoices already recorded | [C68, C91, C139, C140, C175, C182] |

### 2.2 Service visit

| # | Event | Command | Actor | Read model | Evidence |
| --- | --- | --- | --- | --- | --- |
| 6 | Service visit recorded | Record service visit: normally from a confirmed invoice (P2); by hand only for a visit without an invoice, also to give the last replacement or check of an item that shows "no data" when there is no invoice, or (parked, HS18) when the invoice lists no jobs and the jobs are entered by hand from the mechanic's dictation; by hand, jobs are picked from the item list | Rider | Service history | [C64, C87, C120, C121, C122, C141, C142, C186] |
| 7 | Item replaced | Record service visit | Rider | Overview of the last time each item was done | [C10, C61, C88, C117] |
| 8 | Item checked | Record service visit | Rider | Overview of the last time each item was done | [C31, C61, C88, C118] |
| 9 | Accessory installed | Record service visit | Rider | Service history | [C20, C65, C88] |
| 10 | Item repaired | Record service visit | Rider | Service history | [C64, C88] |
| 11 | Roadworthiness test done | Record service visit | Rider | Current state of the motorcycle | [C18, C19, C65] |
| 12 | Invoice photo attached to visit | Attach invoice photo | Rider | Service history | [C69, C89] |
| 13 | Note added to visit | Add note | Rider | Service history | [C75, C103] |
| 38 | Service visit corrected | Correct service visit (after it was recorded, e.g. a job matched to the wrong item or a wrong odometer reading) (P24) | Rider | Service history, item list | [C163, C181] |
| 31 | Fluid topped up (parked: the expert has not met topping up of coolant, in practice there is a replacement; revisit if the case appears) | Record service visit | Rider | Service history | [C124, C131] (see HS16) |

### 2.3 Deadlines and agreements

| # | Event | Command | Actor | Read model | Evidence |
| --- | --- | --- | --- | --- | --- |
| 34 | Item added to the list | Add item (she can extend the generated list) | Rider | Item list | [C134] |
| 14 | Rule chosen for item | Choose rule (only when she wants a rule other than the manual's; the mechanic's recommendations are not recorded) | Rider | Periodic maintenance schedule, own rules | [C44, C45, C85, C127, C162] |
| 15 | Rule changed | Change rule | Rider | Periodic maintenance schedule | [C19, C79, C82, C135] |
| 16 | Item marked as judged by the mechanic or by wear | Mark item as judged | Rider | Overview of the last time each item was done | [C30, C47, C92, C104] |
| 17 | Agreement with the mechanic made | Record agreement (any item may be deferred; the app does not block) | Rider (with the mechanic) | Current state of the motorcycle | [C21, C27, C28, C41, C113, C114, C115, C126] |
| 18 | Agreement activated | (P8) | Policy | Open agreements | [C74] |
| 19 | Agreement closed (it remembers the visit whose job closed it) | (P6) | Policy | Open agreements | [C22, C60, C95, C184] |
| 41 | Agreement reopened (after a correction, the visit that closed it no longer holds the agreed job: the same item and the same kind, replacement or check; that the visit still exists or holds another job for this item is not enough to keep it closed) | (P24) | Policy | Open agreements | [C180, C184, C185] |
| 20 | Item became overdue | none | Time / latest odometer reading | Current state of the motorcycle | [C59, C72, C93, C128]. The rule's deadline stays shown as passed, until the job is done, even when an agreement sets a later date and also through winter storage [C113, C129]. An item with both a distance and a time interval is overdue when the first of them passes [C128]. An item with a rule but without a known last replacement or check shows "no data", separately from the current items, and never looks current, until the rider gives when it was last done by recording a visit by hand (6) [C179, C186]. What happens when she does not know the exact date or odometer reading is open [C186]. |

### 2.4 Between visits

| # | Event | Command | Actor | Read model | Evidence |
| --- | --- | --- | --- | --- | --- |
| 21 | Odometer reading noted | Note odometer reading | Rider | Current state of the motorcycle | [C35, C36, C71] |
| 39 | Odometer reading corrected | Correct odometer reading (also without coverage; the current state is recalculated at once, P26) | Rider | Current state of the motorcycle | [C168] |
| 40 | Odometer reading deleted | Delete odometer reading (also without coverage; the current state is recalculated at once, P26) | Rider | Current state of the motorcycle | [C168] |
| 35 | Odometer reminder sent | Send odometer reminder (P20); only in the season, shorter in the season, none in winter | Time | Date of the latest odometer reading, season state | [C132, C136] |
| 22 | Trip planned | Plan trip (she enters the dates and the planned km) | Rider | Current state, target odometer reading, due points | [C24, C39, C57, C147] |
| 23 | Symptom noticed | none in the sources (HS10) | Rider | Overview of the last time each item was done | [C32, C43] |
| 24 | "Book a visit" reminder sent | Send reminder (P10) | Time | Current state of the motorcycle | [C111, C112] |
| 25 | Visit booked (does not clear any item: items stay due until the invoice of the visit arrives; the visit before winter is booked after the season) | Mark visit as booked | Rider | Current state of the motorcycle | [C39, C52, C62, C137, C138, C146] |
| 26 | Visit reminder sent | Send visit reminder (P11) | Time | Booked visits | [C62, C98] |
| 27 | Visit reminders stopped | Stop visit reminders | Rider | Booked visits | [C62, C98] |

### 2.5 Season and costs

| # | Event | Command | Actor | Read model | Evidence |
| --- | --- | --- | --- | --- | --- |
| 28 | Season started | Mark start of season | Rider | Open agreements, current state | [C13, C73] |
| 29 | Season ended | Mark end of season | Rider | Km ridden per season | [C73, C102] |
| 30 | Cost recorded | Record cost | Rider | Yearly cost overview | [C23, C66, C99] |

## 3. Policies

| Policy | Trigger event | Resulting command | Evidence |
| --- | --- | --- | --- |
| P1 | Invoice photo added | Read invoice data | [C110] |
| P2 | Invoice data confirmed | Record service visit | [C67, C90, C120] |
| P3 | Invoice photo added / Invoice data confirmed, for an invoice already recorded (same invoice number and workshop, possibly also the same date) | Recognise the same invoice and do not create a second visit. Checked at upload and a second time at confirmation, because two copies can wait for review and the number may have been misread | [C68, C91, C139, C140, C175, C182] |
| P4 | Item replaced / Item checked | Set the item's next due point from the most recent job, wherever it was done | [C7, C48, C77, C86, C107] |
| P5 | Agreement with the mechanic made | Show the agreed date as the item's next due point and keep showing that the rule's date has passed until the job is done | [C94, C113, C129] |
| P6 | Item replaced / Item checked (the agreed job) | Close the agreement and remember the visit whose job closed it | [C22, C60, C95, C184] |
| P7 | Agreement closed | Return the item to its rule, or to "judged by the mechanic" if it has none | [C95] |
| P8 | Season started | Activate "start of the season" agreements, due about 2 weeks later | [C42, C74] |
| P9 | Odometer reading noted | Show the items that are now overdue | [C72] |
| P10 | Due point about 3 weeks away and no visit booked (time) | Send "book a visit" reminder, more often as the due point approaches | [C63, C111, C112] |
| P11 | Visit booked | Stop "book a visit" reminders; remind 2 days, 1 day and 2 hours before the visit | [C62] |
| P12 | Trip planned | The rider calculates the target odometer reading and books a visit for after the return (done in her head today; P22 is what she wants from the app) | [C24, C39, C53] |
| P13 | Service visit recorded / Odometer reading noted / Season started or ended, with an odometer reading dated later than the latest known one | The newest-dated reading becomes the latest known odometer reading, whatever the order in which the documents were added; with the same date, the higher reading wins. A reading from a visit remembers which visit it came from | [C144, C171, C184]. Reading of the expert's answer: she spoke of invoices; extending it to the other sources of a reading is ours. |
| P14 | Odometer reading passed 48,000 km | Switch the item's rules from km columns to "annually" | `hypothesis` (HY3) |
| P15 | Season ended | The rider books a workshop visit to prepare the motorcycle for winter (done by the rider today; whether the app should remind her is not stated) | [C15, C146] |
| P16 | Service visit recorded for a booked visit | Mark the booking fulfilled and stop its visit reminders | `hypothesis` (HY5) |
| P17 | Item replaced | The item also counts as checked on that date | [C117]. Reading of the expert's answer: C117 says a check comes before a replacement; that it restarts the check deadline is our reading, to be confirmed. |
| P18 | Owner's manual uploaded | Create the item list from the maintenance schedule table, as a list under review | [C133, C134, C160] |
| P19 | Invoice line matched to no item, during review | Suggest a new item; the rider adds it (34) or matches the line to an existing item | [C133, C134, C158, C159] |
| P20 | Latest odometer reading older than a set number of days, only in the season (time; the number of days is open, HS17) | Send a reminder to note the odometer reading | [C132, C136] |
| P21 | Invoice data confirmed | Clear from "due" only the items that appear on the invoice; a booking does not clear any item | [C137, C138] |
| P22 | Trip planned | Show which due points fall during the trip and after the return, using the planned km | [C147, C53, C39]. The way the answer was given: option (a) as worded by the Architect. |
| P23 | Item list confirmed | The confirmed items and the manual's rules count for due points at once | [C160, C162] |
| P24 | Service visit corrected | For every item the correction touches, including an item reset by mistake, recalculate the due points from the last remaining replacement and the last remaining check carried by the correction (each or "none"; with none, the item shows "no data"); reopen an agreement closed by this visit when the visit no longer holds the agreed job, that is a job for the same item of the same kind (replacement or check); that the visit still exists or holds another job for this item is not enough to keep it closed (41); replace the odometer reading of this visit with the corrected one, so the old value stops counting, and recalculate the latest known reading and the current state | [C163, C179, C180, C181, C183, C184, C185]. How the correction is passed on is open (HS20); what it carries is fixed (see HS20); it must not be lost silently [C170]. |
| P25 | Odometer reading noted / Odometer reading corrected, with a reading lower than a reading with an earlier date | Ask the rider to confirm the reading; do not block. The comparison goes by the date of the reading, not by the order of entry, so old invoices raise no question | [C168] |
| P26 | Odometer reading corrected / Odometer reading deleted | Recalculate the latest known odometer reading and the current state at once, also without coverage | [C168, C150] |

## 4. Glossary check

| Term | Meaning in the expert's words | Evidence | Conflict |
| --- | --- | --- | --- |
| Item | A part, fluid or task the history and deadlines refer to | [C84, C133, C134, C158, C159, C160] | HS12 resolved: the list is generated from the manual's schedule table and she reviews and confirms it once before its rules count; items from invoices are added when the rider reviews an invoice, as suggestions she confirms; she can extend the list. |
| Rule | Distance and/or time interval counted from the last time done, with a source | [C44, C45, C85, C127, C162] | HS2 resolved: the mechanic's recommendations are not recorded; only the rule she chooses and the agreements count [C127]. Confirming the item list from the manual adopts its rules; she chooses a rule only when she wants a different one [C162]. The PRD glossary still lists "mechanic" as a rule source (see section 7). |
| Agreement with the mechanic | A decision to do or check a job on a different date than its rule says; closed once the agreed job is done; opens again if, after a correction, the visit whose job closed it no longer holds the agreed job (same item, same kind) | [C21, C22, C60, C113, C126, C129, C180, C185] | HS1 and HS15 resolved: the agreed date is the due point, any item may be deferred, and the rule's passed date stays visible until the job is done. How an agreement "at the big inspection" gets its date was not decided (HS6 note). |
| Check | (a) pre-ride check by her, (b) pre-trip check by the mechanic, (c) check job with a result such as "still fine", (d) "check, clean, adjust, lubricate or replace if necessary", (e) checking of many things during a comprehensive inspection | [C8, C9, C61, C80, C118] | Yes: five meanings. A replacement includes a check [C117] (HS3 answered). |
| Inspection (przegląd) | Big inspection: a normal workshop visit after the season with more jobs than usual, to prepare the motorcycle for winter; pre-trip and post-trip inspection at the mechanic; roadworthiness test at a testing station | [C15, C16, C17, C18, C123, C125, C145, C146] | HS6 resolved for the big inspection (not a concept of its own). The Polish word still covers both a mechanic's visit and the legal test (HS8). |
| Annually | One year after the item was last actually done | [C7, C38] | No |
| Season | Not fixed; starts when she decides to ride out | [C13, C14] | Partly: the end of the season and winter storage are not the same date. The odometer reminder depends on the season state [C136]. |
| Target odometer reading | The reading at which she must be back for a replacement | [C12, C24] | Partly: defined only for replacements, while due points also exist for checks (HS3). |
| Due point | The next odometer reading and/or date at which an item is next due, counted from the last time done with the rule in force; with both a distance and a time interval, whichever comes first; without a known last time done there is no due point and the item shows "no data", never current | [C58, C128, C135, C179, C186] | HS5 resolved by the expert's choice of "whichever comes first"; the item it applies to was not named, and the manual's wording was not checked (C81). A rule changed between two jobs is parked (HS13). For an item with "no data" she gives the last time done by a visit entered by hand (C186); an unknown exact date or reading is open. |
| Latest known odometer reading | The reading with the newest date, whatever the order in which invoices were added; an invoice from three years ago cannot be the latest; with the same date, the higher reading wins; a noted reading can be corrected or deleted; the reading of a visit is replaced when the visit is corrected | [C93, C144, C168, C171, C181] | HS4 resolved for invoices; its extension to quick notes and season marks is our reading. |
| Trip | A trip she plans with dates and planned km, entered into the app; the app shows which deadlines fall during it and after the return | [C24, C39, C147] | HS11 resolved. Only option (a) as worded by the Architect; the exact data of a trip were not discussed. |
| Visit | Workshop, ASO, testing station or any other mechanic, with jobs; may have no invoice and no cost; can be corrected after it was recorded, including its odometer reading; entered by hand also to give the last time done of an item without an invoice | [C48, C64, C65, C122, C163, C181, C186] | No |
| Invoice | The document of a visit; carries the odometer reading; identified by invoice number and workshop, possibly also the date | [C49, C139, C140] | HS7 resolved. An invoice without a list of jobs is parked (HS18). |
| Cost of the motorcycle | Workshop service, fuel, insurance, roadworthiness test, accessories, riding gear, cleaning, garage, tolls | [C23, C143] | HS14 resolved: in the yearly overview everything that is a visit counts as workshop service, including ASO installation and the roadworthiness test [C143]; this differs from the separate categories listed in C23. |

## 5. Hot spots and questions

| ID | Hot spot | Evidence | Question to the expert | Why it matters |
| --- | --- | --- | --- | --- |
| HS1 | **Answered** (see section 8). An agreement may postpone a job past the date its rule gives, while a missed deadline is the worst mistake. | [C21, C28, C50, C94, C108, C109, C113, C114, C115, C116] | Asked: what should MotoLog show if an agreement moves a job past its rule date? Answer: the agreed date is the due point, and the app clearly shows that the rule's deadline has passed. | Decides how "overdue" is computed. |
| HS2 | **Answered** (see section 8). The mechanic appeared in three roles: a rule source, a recommendation she may override, and an agreement. | [C46, C85, C105, C106, C21, C127] | Asked: what should MotoLog do with a mechanic's recommendation? Answer: nothing, it is not recorded; only her chosen rule and the agreements count. | Decides how many mechanic-related concepts the model must distinguish. |
| HS3 | **Answered** (see section 8). Items with an inspection rule and a replacement rule: it was unclear whether a replacement also counts as an inspection. | [C8, C40, C44, C61, C117, C118] | Asked: when coolant is replaced, does that also count as a check? Answer: to replace a fluid you first check its condition; checks also happen on their own, e.g. during inspections. | Changes how "last time done" and every due point are computed. |
| HS4 | **Answered** (see section 8). The latest known odometer reading comes from several places (invoices, quick notes, season start and end), invoices arrive in any order, and readings may be out of date. Out-of-date readings: a reminder to note the odometer reading [C132]. Which reading counts: the one with the newest date, not the one added last [C144]; with the same date, the higher one [C171]. | [C49, C71, C73, C78, C86, C93, C53, C97, C132, C144, C171] | Asked: which reading counts as the latest known one if an old invoice is added today? Answer: the one with the newest date. | Safety-relevant: "km left" and "overdue" depend on it. |
| HS5 | **Answered** (see section 8). A rule may have a distance and a time interval; it was not known whether the earlier one wins. | [C58, C81, C85, C128] | Asked: when an item has both km and time, which counts? Answer: whichever comes first. The item was not named; the manual's wording is not checked. | Changes the due point calculation. |
| HS6 | **Answered** (see section 8). The big inspection is a normal workshop visit after the season, with more jobs than usual, to prepare the motorcycle for winter [C123, C125, C145, C146]. Not decided: how an agreement "at the big inspection" gets its date (she found the question too detailed); PRD R10 meanwhile has an approximate date. | [C14, C15, C43, C73, C123, C124, C125, C145, C146] | Asked: is the big inspection its own kind of visit and how should an agreement "at the big inspection" work? Answer: it is a normal visit; the agreement question was not answered. | Decides whether the big inspection is a concept of its own. |
| HS7 | **Answered** (see section 8). A hand-entered visit plus a later invoice is not a case; what makes two photos "the same invoice" was open. | [C33, C68, C91, C120, C121, C139, C140, C175, C182] | Asked: how do you recognise the same invoice? Answer: by the invoice number and the workshop, possibly also the date; she cannot imagine uploading one invoice twice; if it happens, the app recognises it and does not record the visit [C175], checking at upload and again at confirmation [C182]. | Decides the duplicate rule. |
| HS8 | Only "test done" exists; a failed roadworthiness test is not mentioned. | [C18, C19, C65] | Can the test fail, and if so, what follows (repair, re-test, new date)? | May add events and change the test's due point. |
| HS9 | Narrowed. A booking does not clear any item; items are cleared only by the invoice of the visit, because the planned job may not happen (e.g. the mechanic lacks the part) [C137, C138]. Still open (not asked): what happens to a booking that is cancelled or moved. | [C39, C62, C137, C138] | No question for now. | Decides when "book a visit" reminders restart. |
| HS10 | Symptom noticed while riding is a deadline trigger, but no command or follow-up exists. | [C32, C43] | When you notice a symptom, do you want to record it, and should it lead to anything (a check, an agreement)? | May add an event and a policy, or stay outside the model. |
| HS11 | **Answered** (see section 8). Trip plans drove her planning, but no requirement covered them. Answer: she wants to enter the plan (dates, planned km) and see which deadlines fall during the trip and after the return [C147]. | [C24, C39, C53, C57, C147] | Asked: should a planned trip be something you record? Answer: yes (option (a) as worded by the Architect). | Adds a concept (trip) and a flow; also an input for km-based reminders (PRD Q2). |
| HS12 | **Answered** (see section 8). The list of items and who defines it were not stated. | [C4, C83, C84, C80, C133, C134, C159, C160, C162] | Asked: where does the item list come from? Answer: she uploads the manual and the invoices since 2022, the tool generates the list, and she can extend it. Refined later: she confirms the list from the manual once, which also adopts its rules, and items from invoices are suggestions she confirms. | Decides where items and rules come from. |
| HS13 | **Parked** (narrowed). Rules change over time (48,000 km switch, test interval 2 years to 1 year). The ordinary case is clear: the next due point is the last time done plus the interval of the rule in force [C135]. Parked: what happens to the due point when a rule changes between two jobs. | [C19, C79, C82, C135] | No question for now. | Would decide whether rules have a history. |
| HS14 | **Answered** (see section 8). Cost categories overlapped: ASO accessory installation and the roadworthiness test are visits with a cost, but also separate cost categories. Answer: everything that is a visit counts as workshop service in the yearly overview [C143]. | [C20, C23, C65, C99, C143] | Asked: how should an ASO installation and the roadworthiness test be counted in the yearly overview? Answer: as workshop service, like any visit. | Avoids counting costs twice in the yearly overview. |
| HS15 | **Answered** (see section 8). Deferral was described as one case, "not with everything" [C116]. Answer: any item may be deferred and the app must not block her [C126]; the "rule date passed" mark stays until the job is done, also through winter storage [C129]. | [C113, C114, C116, C126, C129, C108, C109] | Asked: which items may be deferred, and how long does the mark stay? Answered as above. | The app does not need to know that the motorcycle is stored for this mark. |
| HS16 | **Parked by the expert.** She comes to the workshop for "topping up fluids" [C124], but invoices usually say "replacement", not "topping up" [C119]; she has not met topping up of coolant and wants the case handled if it appears [C131]. The PRD job kinds have no topping up. | [C119, C124, C88, C130, C131] | No question for now. Revisit if the case appears. | Would decide whether a new kind of job exists and which "last done" it changes. |
| HS17 | Narrowed. The odometer reminder (P20) depends on the season: shorter in the season, none in winter [C136]. Still open: the number of days in the season. | [C71, C132, C136] | No question for now; the number can be tried out by the team. | Decides when "km left" stops being reliable and when the reminder fires. |
| HS18 | **Parked by the expert.** An invoice may list no jobs, only "motorcycle service"; then she would ask the mechanic to dictate the jobs and costs and enter them by hand. She calls it an edge case: her mechanic itemises everything. | [C141, C142] | No question for now. | Would decide how jobs and costs are entered for a visit that has an invoice without a list of jobs. |
| HS19 | Open. The jobs of a recorded visit may fail to reach the deadline calculation (the command "Record jobs done" from History to Motorcycle state, see docs/domain/context-map.md, is lost). The history then shows the job while the current state still shows the item as due: the safe side, but the two disagree. The expert confirmed that a lost record of a job is safe, because the item stays overdue [C170]. The accepted delay of a few minutes [C153] does not cover a lost command. The command carries the visit identifier [C184]. | [C153, C161, C170, C184] | No question to the expert: a technical matter, to be settled by the team during the build [C161]. | "When was it last done" and "what is due" could disagree. |
| HS20 | Open (technical way only). A corrected visit (38) must reach the deadline calculation so that every item it touches is recalculated, including the item reset by mistake (P24). Unlike HS19 this is dangerous: a lost correction leaves an item looking current. The correction must not be lost silently [C170]. Motorcycle state keeps only the last time done and never asks History (AR2), so the correction itself carries everything needed [C183, C184]: the visit identifier; for every affected item separately, the last remaining replacement and the last remaining check (each or "none"); the corrected odometer reading of the visit. Only how it is passed on is still open. Also open: whether this content always lets Motorcycle state tell that the corrected visit no longer holds the agreed job (same item, same kind; P24, C185), for example when a later job of the same item and kind exists, so the corrected visit's job is not the last remaining one. | [C163, C170, C183, C184, C185] | No question to the expert: a technical matter, to be settled by the team during the build (marked technical by the expert, like HS19). | Until the correction arrives, an item reset by mistake keeps looking current (D1). |

## 6. Hypotheses

| ID | Element | Why we think it exists | How to confirm |
| --- | --- | --- | --- |
| HY1 | Actor of "Invoice data read" and "Item list created": an external document reader (invoices and the owner's manual) | The data must arrive without retyping and the list must be generated by the tool [C110, C133, C134]; the sources do not say what reads the documents. | Team decision; the expert only cares that she reviews and confirms. |
| HY2 | P13: a visit's odometer reading updates the latest known reading | Invoices always carry the reading, so it would be odd to ignore them for "km left". | **Confirmed in a changed form** [C144]: the newest date decides, not the highest value. |
| HY3 | P14: rules switch to "annually" automatically after 48,000 km | The schedule changes at that reading. | Ask with HS13; she may prefer to change rules herself. |
| HY4 | P15: end of the season leads to booking the big inspection | The big inspection happens at the end of every season. | **Confirmed as the rider's own habit** [C15, C146]; whether the app should remind her is not stated. |
| HY5 | P16: recording a visit closes the matching booking and stops its reminders | Otherwise visit reminders would keep coming after the visit. | Ask with HS9. |

## 7. Observations for the next step

Observations only, no decisions.

- Pivotal events: "Invoice data confirmed" (data becomes history and clears the items on it), "Service visit recorded" (history changes the due points; it can be changed later only through "Service visit corrected"), "Season started" (agreements become active), "Owner's manual uploaded" (items and manufacturer rules appear as a list under review), "Item list confirmed" (the manual's items and rules start to count at once), "Trip planned" (due points are looked at against the plan).
- Change of language:
  - manual, invoices, prices, totals and photos (bringing in the documents);
  - items, rules, due points and agreements (deadlines);
  - reminders, bookings and trips (planning visits);
  - categories and yearly totals (costs).
- The overview of the last time done and the current state are read models fed by the same job events.
- PRD gaps to pass to the team (context/ files are not changed):
  - R10 and AC10.1 say the agreed date becomes the item's due point but do not say that the rule's passed deadline must stay visible until the job is done (C113, C129).
  - R4 (record a visit by hand) matches the expert's practice only for visits without an invoice (C120, C122); she also uses it to give the last replacement or check of an item that shows "no data" when there is no invoice (C186).
  - A visit may have no cost (C122), while R2 and R4 speak of "a cost".
  - The PRD glossary (Rule) lists "mechanic" as a rule source; according to the expert's answer the mechanic appears only as the author of an agreement (C127).
  - R7 says "distance, time, or both" but has no criterion for which wins; the expert chose "whichever comes first" (C128) without naming the item, and Q7 (the manual's footnote) is still open.
  - The PRD job kinds (R4) have no "topping up"; this matches the expert's current view that only replacement occurs (C131).
  - The PRD has no requirement to upload the owner's manual and to create the item list from it and from the invoices (C133, C134); R6 and R7 do not cover it.
  - The PRD has no requirement for reviewing and confirming the item list from the manual before its rules count (C160), and R6 does not cover matching invoice lines to items during review, with items from invoices only suggested (C158, C159).
  - R7 says the rider chooses for each item which rule applies; according to the expert, confirming the item list from the manual adopts its rules and due points count at once, and she chooses a rule only when she wants a different one (C162).
  - The PRD has no requirement for correcting a visit after it has been recorded: R6 allows corrections only before confirmation (AC6.3), and nothing says that due points are then recalculated, also for an item reset by mistake (C163), that an agreement closed by a mistaken job opens again when the visit no longer holds the agreed job (C180, C185), or that the visit's odometer reading is corrected and stops counting in its old value (C181).
  - R9 does not say what is shown for an item with a rule but without a known last replacement or check; according to the expert it shows "no data", separately from the current items, and never looks current (C179).
  - R6 says the same invoice added twice does not create a second visit; the expert adds that this is checked at upload and again at confirmation (C182).
  - The PRD has no reminder to note the odometer reading (C132); R11 only shows what is overdue after noting it, and R12 and R13 are about visits. The reminder depends on the season state (C136), which exists only in R17 (priority Could).
  - The PRD has no requirement for correcting or deleting a noted odometer reading, for confirming a reading lower than one with an earlier date (C168), or for which reading wins when two readings have the same date (C171).
  - R6 assumes that the invoice lists the jobs; an invoice without a list is not covered (C141, parked).
  - R12, AC12.3 (reminders stop when the visit is marked as booked) is consistent with the expert's answer, as it concerns reminders only; the items stay due until the invoice arrives (C137, C138).
  - AC7.4 (test every year, next one a year after the last) agrees with the expert's example (C135).
  - R9 says "latest known odometer reading" without saying which reading that is; the expert's answer is the one with the newest date (C144).
  - R14 and R15: according to the expert's answer a visit at ASO or at a testing station counts as workshop service in the yearly overview (C143); the cost categories in the interview list the roadworthiness test and accessories separately (C23).
  - The PRD has no requirement for a trip plan (dates and planned km) and does not list it among the out-of-scope items (C147). The plan is a possible input for the open question of "book a visit" reminders for distance-based due points (PRD Q2, C97); that is an observation for the team, not a decision on how the reminders work.

## 8. Answers log

| Hot spot | Short answer | New corpus ID | What changed in this file |
| --- | --- | --- | --- |
| HS1 | The agreed date becomes the due point, but the app must clearly show that the rule's deadline has passed. A deferral is one case, not a rule for everything. | C113, C114, C115, C116 | HS1 marked answered; P5 and flow 2.3 events 17 and 20 changed; glossary row for the agreement; new HS15; PRD gap noted in section 7. |
| HS3 | A replacement includes a check, since the condition must be checked first; checks also happen on their own, e.g. in inspections. Whether topping up or replacing happens when fluid is low: she does not know. | C117, C118, C119 | HS3 marked answered; new P17 (with the reading to confirm); glossary rows "Check" and "Target odometer reading"; event 8 evidence extended. |
| HS7 (first part) | She does not enter visits by hand; a visit comes from an invoice. A hand-entered visit would be one without an invoice (e.g. chain tension checked, no invoice, no payment). | C120, C121, C122 | HS7 narrowed to recognising the same invoice; event 6 and P2 changed; glossary row "Visit"; PRD gap noted in section 7. |
| HS6 (first part) | The big inspection is doing everything on the motorcycle at the end of the season; in the season she comes for single jobs. | C123, C124, C125 | HS6 narrowed; glossary row "Inspection"; HS16 raised (topping up fluids) and event 31 added. |
| HS15 (part 1) | Any item may be deferred past its rule date; the app must not block her. | C126 | Event 17 and glossary row "Agreement with the mechanic" extended. |
| HS2 | The app does not record the mechanic's recommendations; only the rule she chose and the agreements count. | C127 | HS2 marked answered; event 14 and glossary row "Rule" changed; PRD gap about "mechanic" as a rule source noted in section 7. |
| HS5 | An item with both a distance and a time interval is due at whichever comes first. The item was not named. | C128 | HS5 marked answered; event 20 and glossary row "Due point" extended; PRD gap about R7 noted in section 7. |
| HS15 (part 2) | The "rule date passed" mark stays until the job is done, also through winter storage. | C129 | HS15 marked answered; event 20, P5 and glossary row "Agreement with the mechanic" extended; PRD gap in section 7 extended. |
| HS16 | She first chose "topping up counts as a replacement" (as worded by the Architect), then explained that she has not met topping up of coolant; there is just a replacement, and the case can be handled when it appears. | C130, C131 | HS16 parked by the expert, no open question; event 31 marked parked; note on the PRD job kinds in section 7. |
| HS4 (out-of-date reading) | She wants a reminder to note the odometer reading, because she may forget; she changed this from "nothing extra". The threshold was not stated. | C132 | HS4 narrowed to which readings count; new event 35, new P20, new HS17; PRD gap in section 7. |
| HS12 | She will upload the manual's schedule table and the invoices since 2022; the tool generates the item list and she can extend it. | C133, C134 | HS12 marked answered; new events 32, 33, 34; new P18, P19; HY1 extended; glossary row "Item"; PRD gap in section 7. |
| HS13 | In the ordinary case the next due point is the last time done plus the interval of the rule in force (test June 2026, yearly, next June 2027). A rule changed between two jobs was not asked again. | C135 | HS13 narrowed and parked; glossary row "Due point"; event 15 evidence; PRD note on AC7.4 in section 7. |
| HS17 | The odometer reminder depends on the season: shorter in the season, none in winter. The number of days was not stated. | C136 | HS17 narrowed; event 35 and P20 changed; glossary row "Season"; PRD gap in section 7 extended. |
| HS9 | Booking a visit clears no item; items are cleared only when she uploads the invoice, because the planned job may not happen (e.g. the mechanic lacks the part). | C137, C138 | HS9 narrowed; event 25 note; new P21; PRD note on R12 in section 7. |
| HS7 (second part) | The same invoice is recognised by the invoice number and the workshop, possibly also the date; she cannot imagine uploading one invoice twice. | C139, C140 | HS7 marked answered; event 5, P3 and new glossary row "Invoice". |
| HS18 | Raised by the expert: an invoice may list no jobs, only "motorcycle service"; she would enter the jobs by hand from the mechanic's dictation. She calls it an edge case and does not want it settled now. | C141, C142 | New HS18, parked; event 6 note; PRD gap in section 7. |
| HS14 | In the yearly cost overview everything that is a visit counts as workshop service, including ASO installation and the roadworthiness test. | C143 | HS14 marked answered; glossary row "Cost of the motorcycle"; PRD note on R14 and R15 in section 7. |
| HS4 (which reading counts) | The reading with the newest date is the latest known one; an invoice from three years ago cannot be the latest. The extension to quick notes and season marks is our reading. | C144 | HS4 marked answered; P13 rewritten; HY2 confirmed in a changed form; new glossary row "Latest known odometer reading"; PRD note on R9 in section 7. |
| HS6 (second part) | The big inspection is a normal workshop visit after the season to prepare the motorcycle for winter; how an agreement "at the big inspection" gets its date: not answered, too detailed. | C145, C146 | HS6 marked answered; glossary rows "Inspection" and "Agreement with the mechanic"; P15 rewritten as the rider's habit; HY4 confirmed as her habit; event 25 evidence extended. |
| HS11 | She wants to enter a trip plan (dates and planned km) and see which deadlines fall during the trip and after the return. Option (a) as worded by the Architect. | C147 | HS11 marked answered; event 22 extended; P12 note and new P22; new glossary row "Trip"; PRD gap in section 7. |
| Item matching (model design, ADR 0001) | Each invoice line is matched to an item while she reviews the invoice; she fills everything in at once, not on the road (option S2 as worded by the Architect). | C158 | New event 36; P19 rewritten; events 6 and 33 changed; glossary row "Item"; PRD gap in section 7. |
| HS12 (follow-up, model design) | From invoices the tool only suggests items, which she confirms. | C159 | P19, event 33, HS12 and glossary row "Item". |
| HS12 (follow-up, model design) | She reviews and confirms the list generated from the manual once, before its rules start to count for due points. | C160 | Event 33 and P18 changed; new event 37 and P23; HS12, glossary row "Item"; pivotal events and PRD gap in section 7. |
| HS19 | Raised during model design: the command "Record jobs done" may be lost; a technical matter, to be settled during the build. | C161 | New HS19, open. |
| HS12 (follow-up, model design) | Confirming the item list from the manual also adopts its rules; due points count at once; choosing a rule (14) is only for a rule other than the manual's. | C162 | Event 37, P23 and event 14 changed; HS12 and glossary row "Rule"; PRD gap about R7 in section 7. |
| Visit correction (model design) | She wants to correct a confirmed visit, e.g. a wrongly matched item; the due point is then recalculated, also for the item reset by mistake. How History passes the correction on is a technical hot spot. | C163 | New event 38 and P24; new HS20, open; glossary row "Visit"; pivotal events and PRD gap in section 7. |
| Review of the manual's list (model design) | She confirms that the review of the item list from the manual belongs to Document intake. | C164 | No change in this file (a model boundary; see docs/domain/context-map.md). |
| Correcting an odometer reading (model rules) | She can correct or delete a noted reading, also without coverage, and the state is recalculated at once; a reading lower than one with an earlier date asks for confirmation but does not block; the comparison goes by the date of the reading (option (c) as worded by the Architect, stated in her own words). | C168 | New events 39 and 40; new P25 and P26; glossary row "Latest known odometer reading"; PRD gap in section 7. |
| HS19 and HS20 (model rules) | A lost record of a job is safe, because the item stays overdue; a lost correction is dangerous, because the item looks current; the correction must not be lost silently; the technical way stays open. | C170 | HS19 and HS20 extended; P24 note. |
| HS4 (same date, model rules) | With the same date, the higher reading wins (option (a) as worded by the Architect). | C171 | P13, HS4 and glossary row "Latest known odometer reading"; PRD gap in section 7. |
| HS7 (duplicate, model rules) | The app recognises the same invoice and does not record a second visit; her earlier choice of a warning only (C174) is replaced. | C174, C175 | P3, event 5 and HS7 evidence extended. |
| Item without a known last time done (model rules review) | An item with a rule but without a known last replacement or check shows "no data", separately from the current items, and never looks current, until she gives when it was last done. | C179 | Event 20 note; glossary row "Due point"; PRD gap in section 7. |
| Agreement after a visit correction (model rules review) | An agreement closed by a wrongly matched job opens again after the visit is corrected. | C180 | New event 41; P6 and P24 changed; event 19 note; glossary row "Agreement with the mechanic"; "not stated" removed from P24; PRD gap in section 7. |
| Odometer reading of a corrected visit (model rules review) | A visit correction also corrects the visit's odometer reading; the latest reading and the state are recalculated, and the old value stops counting. | C181 | Event 38 and P24 changed; P13 note; glossary rows "Latest known odometer reading" and "Visit"; PRD gap in section 7. |
| Duplicate check (model rules review) | The same invoice is checked at upload and again at confirmation, because two copies can wait for review and the number may have been misread. | C182 | P3, event 5 and HS7 changed; PRD note in section 7. |
| HS20 (model rules review) | Motorcycle state keeps only the last time done and never asks History; the correction carries, per affected item, the last remaining replacement and the last remaining check (each or "none"), the corrected odometer reading and the visit identifier; a closed agreement and a reading from a visit remember their visit; "Record jobs done" also carries the visit identifier (option (a) as worded by the Architect, stated in her own words). | C183, C184 | HS20 rewritten (only the technical way is open); HS19, P6, P13, P24 and event 19 changed. |
| Reopening an agreement (model rules review) | The agreement opens again when, after the correction, the visit that closed it no longer holds the agreed job (same item, same kind); that the visit still exists or holds another job for this item is not enough. | C185 | Event 41, P24, glossary row "Agreement with the mechanic", HS20 note and PRD gap in section 7. |
| Giving the last time done for "no data" (model rules review) | Without an invoice she records a visit by hand in History; no new command in Motorcycle state; an unknown exact date or reading stays open. | C186 | Events 6 and 20; glossary rows "Due point" and "Visit"; PRD gap about R4 in section 7. |
