# 0002. Work without mobile coverage and where the data lives

## 1. Status

Accepted, 2026-12-22. Decided by: the domain expert.

## 2. Context

The rider uses MotoLog on her phone, also in a garage or on a trip without coverage [C36, C148]. Without coverage she must be able to view the current state and to note, correct and delete an odometer reading, with the state recalculated at once [PRD R9, R11, R22, section 5]. The app is now a Blazor Web App in Interactive Server mode: every screen needs a live connection to the server. Question: how does the app work without coverage, and where is the data?

## 3. Drivers

- D3 (from [ADR 0001](0001-model-boundaries.md)) Short loss of coverage: a noted reading is not lost; the current state is visible and recalculated offline; the history and invoices may wait. [AC9.9, AC11.2, AC11.4, AC22.2, C149, C150, C168, C188, C189]
- D1 (from ADR 0001) An overdue item must never look current. [C108, C170]
- One calculation: the due point belongs only to MotorcycleState (AR1), and Web holds no domain rules (AR8). [model-rules.md section 3]
- One user, who does not enter data offline and online at the same time. [C172, C190]

## 4. Future changes used in the comparison

- The visit history is needed offline [C149].
- A gap in coverage longer than one day [C189].

## 5. Options

The trade-offs are the design assessment, not statements of the expert.

1. **Server holds all data, the phone holds a copy of the current state - chosen.** The phone calculates on the copy without coverage and sends odometer changes when the network returns. Easy: little data on the phone; history, invoices and reminders stay on the server. Hard: sending changes safely and keeping the copy fresh.
2. **Whole app and data in the phone's browser, server only for backups and reading documents - rejected.** Easy: everything works offline. Hard: the only current data sits in browser storage, which can be cleared; all modules must run in the browser.
3. **Separate app installed on the phone - rejected.** Easy: full control of storage on the phone. Hard: a second application to build, install and update, for one user.

## 6. Comparison

| Criterion | 1. Server and copy | 2. All in the browser | 3. Installed app |
| --- | --- | --- | --- |
| D3 | kept, if sending is safe | kept | kept, if sending is safe |
| D1 | at risk with an outdated copy (section 8) | kept while the data exists | at risk with an outdated copy |
| AR1, AR8 | kept, if the phone runs MotorcycleState itself | kept, under the same condition | kept, under the same condition |
| History needed offline | larger copy | no change | larger copy |
| Longer gap in coverage | copy gets older | no change | copy gets older |

## 7. Decision

The expert chose option 1. Her reasons:

- "there is no point in keeping everything on the phone" [C187];
- "the history and invoices can wait for the network" [C188];
- "a loss of coverage lasts about an hour, at most one day" [C189];
- "only I use the app" [C190].

## 8. Consequences

- Part of the app must run in the phone's browser; Interactive Server alone is not enough.
- The calculation is written once, in MotorcycleState; the phone and the server run the same code through its public contract (AR1, AR4, AR8).
- The copy holds what the calculation needs, not only results: items, rules, last replacements and checks, agreements and odometer readings with their dates. Deleting a reading offline needs the earlier ones (AC22.2).
- Noting, correcting and deleting a reading without coverage must neither be lost nor counted twice, also when the network drops during sending. A reading keeps the date she gave it, not the date of sending (INV3).
- Without coverage, adding and confirming invoices is unavailable and the app says why; the invoice waits for the network [C191].
- Accepted limitation: the first opening of the app needs the network, also on a new phone or after the browser data is cleared.

Open, to be settled by the plan and a trial:

- The technical way: what runs in the browser, where the copy is stored, how changes are sent and recognised as already received.
- Risk: clearing the browser data can lose changes that were not sent yet (AC11.2).
- Risk: if a visit correction has not reached the phone before coverage is lost, an overdue item can look current on the outdated copy (D1, C170).
- If a separate browser project appears, AR7, AR8 and their tests must cover it; the expert decides on the change to model-rules.md.
- To correct later in the PRD, section 5: "An invoice confirmed without coverage updates the current state once coverage returns" does not match [C191]; an invoice can be confirmed only with coverage.

## 9. Reconsider when

- the visit history or invoices must be available offline [C149, C188];
- gaps in coverage turn out longer than one day [C189];
- someone else starts to use the app, or data is entered on two devices at the same time [C172, C190];
- the trial shows that the phone's browser does not keep the copy or unsent changes reliably.
