# Office rules and decisions – user's own statements (Nov–Dec 2026)

Every line below was stated or confirmed by the user (SE, Uppal Zone, MMC) while tenders were uploaded with Claude. They are the source of the rules in `Tender_Upload_Runbook.md` and `src/TenderAssistant.Core/Rules/rules.json`. Where two lines disagree, the later date wins.

## Users, scope and decisions about the app
- Goal (15 Dec 2026): convert the Claude-based tender workflow into a standalone Windows desktop app (C#/.NET, local browser automation, SQLite, installer) that runs with no Claude, AI API, cloud service or subscription. No Python.
- The app must work like the Claude workflow: the user gives only the tender document (.docx or .doc only – no PDF) and the BOQ (.xlsx/.xls). Joint Venture stays fixed "Not Applicable". ASD dropped (never part of the workflow).
- The user gives the bid start/closing times, G.O.66 or G.O.94, the AS reference number and any missing sanction details together with the two files at the start, so the app asks nothing mid-run.
- Microsoft Word is installed on the office PC where the app will run (used to convert .doc to .docx).
- No reference/previous tender: never use the portal's "Copy Tender"; always create each tender fresh with "Skip Copy" (15 Dec 2026).
- Decrypters: tick the two users the portal lists (DYEE and Superintending Engineer), whatever their names; no separate "Section Head".
- Optional portal modules Process Fee Details, Map the Milestones, Define Longitude Latitude and Fill Budget Particulars are out of scope – not touched.
- The app keeps a folder per tender; the tender document and BOQ are copied into it and portal uploads are made from those copies.
- Until the app works, tenders are uploaded through the Claude Project; each approved tender's final files are added to `samples/` so the sample set grows (16 Dec 2026).
- The user has no coding knowledge: every screen and message must be plain language.

## Publishing and alerts
- After the Approve Tender page, do not wait there: click the footer Dashboard so the tender stays in "Tenders Under Creation" on the SE's ID. Publishing is only by the user or his senior officers.
- The user may give a whole notice (e.g. 10 works) and leave the room while all are created and left unpublished; he wants an alert whenever the document-upload box needs him.
- Batch of tenders (16 Dec 2026): fill every module of every tender EXCEPT the tender-document upload and the approval, leaving all of them in Tenders Under Creation; the user then opens each tender himself, uploads its document and approves it. Only for batches – a single tender is done in full up to (not including) approval.
- Single tender (16 Dec 2026): beep at the tender-document upload stage, which is the last stage before approval; the user uploads the document and then approves the tender himself.
- Beeps (16 Dec 2026): single tender at the document-upload stage = 3 beeps; portal logout in any mode (single or batch) = 6 beeps.
- Agreed alert: 3 beeps on the PC just before clicking Attach Documents. (In the Chrome-based workflow the beeps play in the portal tab and are heard only when that tab is in front.)
- Building Materials certification: the assistant may tick the certification checkbox and continue without stopping.
- The portal logs out after about 10 minutes idle: the user logs in only when everything is checked and ready.
- Tender 23-170 (Tender ID 752418) was a trial run only; it will not be published.

## Class of contractor
- Decided by SANCTION AMOUNT, not ECV (3 Dec 2026; earlier notes of 30 Nov said ECV – superseded):
  - G.O.Ms.No.66 I&CAD (Reforms) dt 20.4.2015 – V and above ≤ 50 L; IV ≤ 1 Cr; III ≤ 4 Cr; II ≤ 10 Cr; I ≤ 30 Cr; Special unlimited.
  - G.O.Ms.No.94 I&CAD (PW-COD) dt 01.07.2003 – V and above ≤ 10 L; IV 10–50 L; III 50 L–1 Cr; II 1–2 Cr; I 2–10 Cr; Special > 10 Cr.
- An amount exactly on a limit falls in the lower ("up to") band.
- Eligibility Criteria always lists both G.O.s (66 and 94), whatever "G.O 66 Applicable" says.
- Class wording goes only on the portal eligibility form; never add or change class wording in the tender document (from tender after 23-170 onward).

## EMD
- EMD is exempted only for works under reservation (e.g. "Reserved for SC community") and up to Rs.1 crore; unreserved works are not exempted even if ECV is below Rs.1 crore.

## G.O.66 vs G.O.94
- Always ask, with the bid times, whether a tender goes under G.O.66 or G.O.94.
- G.O.66 tenders: contractor is NOT asked for similar nature of works or minimum physical quantities; only the financial turnover statement in civil works for the last 10 years.
- G.O.94 tenders: both conditions are mandatory in the tender document.
- BT road works mostly do not fall under G.O.66 (advisory).
- G.O.94 portal (from the user's recording of tender 752815, NIT 26/SE(M)/UZ/MMC/187/2026-27, confirmed 5 Dec 2026): G.O 66 Applicable = No; schema "Double Packet - Percentage"; PQ forms Key Critical Equipment, Previously Executed works, Work Done as a Prime Contractor, Key Personnel, Works On Hand/Tendered Details, Similar Work Details, Eligibility Criteria; Commercial: Percentage Wise Rate.
- G.O.94 Work Done as a Prime Contractor: type the item name, tick its BOQ rows (same unit), Save; rows of the same material are grouped as one item, even when single rows are below 10% of ECV if the group crosses 10%. Then tick "Select Prime" of the principal items and Continue.
- G.O.94 Eligibility Criteria: the G.O.94 row comes pre-filled ("III Class") – change to the class by sanction amount; add the G.O.66 row with the + icon and its class; similar works, minimum quantities, liquid assets and bid capacity fill automatically – check, then Save.
- G.O.94: Supporting Document Required = Yes for all six PQ forms, description "as per tender doc".
- G.O.94 Name of Project = type of work from the name of work (Box Drain, Community Halls/Buildings/Graveyards/Civil works, Compound wall/civil works, BT roads; sports works: "Sports infrastructure/Civil works").
- Both G.O.s: stage times closing +2 and +4 min; Sub Work T&C "As per tender doc/conditions"; Previously Executed Works 10 / 0.1 / 3.0 (portal default 2.0 must be changed to 3.0 for G.O.94).

## Minimum physical quantities (G.O.94)
- Every BOQ item (or same-material group) whose amount crosses 10% of ECV is taken; the tender document gives its quantity adjusted to the number of years; on the portal only the estimate (BOQ) rows are ticked – the portal works out the required quantity itself.
- Decided by the 10% rule only; if a usual item for that type of work is below 10%, leave it out but flag it to the user.
- Uppal zone G.O.94 works are mostly community halls, parks, sports infrastructure and box drains. Usual items: box drain – concrete (grade) and reinforcement steel; community hall – brickwork, plastering, mild steel; parks – kerb stones, pavement/footpath flooring area.
- Reinforcement steel and mild steel are separate items: reinforcement = "HYSD steel (Fe 415 / Fe 500 / TMT)"; mild steel = "supply, delivery and erection of mild steel / structural steel" (often about 10% of ECV in community halls).
- Concrete: RCC slabs of the same grade measured in Sqm are converted to Cum with the slab thickness in the BOQ description and added to the concrete quantity in the tender document; on the portal the Cum rows form one item and the Sqm slab rows another (BOQ unit not changed).
- The concrete grade asked is set by the concerned engineer and may be lower than the BOQ grade (e.g. "M20 grade & above" when the BOQ has M25/M30) – not a mismatch.
- PCC M10 / lean concrete is never included in the concrete group.

## Portal values
- Tender Inviting Authority email is final: seuppalzone.ghmc@gmail.com (replaces se-uppal-mmc@telangana.gov.in). Address "Superintending Engineer, Uppal Zone, MMC"; contact 8790374055.
- Key personnel designation: "Diploma Engineer" (not "Diploma Holder").
- Assembly constituency is Uppal for works in Kapra, Nacharam, Boduppal, Ghatkesar and Uppal circles.
- Mandal for circles other than Kapra/Uppal: the circle's mandal if it is in the portal dropdown, otherwise Uppal.
- Year of SSR 2026-27.
- Technical Sanction showing "Not Applicable" with authority/date/amount filled and number blank is known portal behaviour, not a data conflict. Sanctioned amount includes taxes and is rounded up, so it is not expected to equal ECV.
- Estimate of Building Materials: all seven "Not Required" (known portal behaviour).
- Sub Work description classified from the Name of Work: CC road / box drain / UGD / SWD line as named; bitumen, recarpeting, BT roads → "BT road"; community hall or building → "Building works"; graveyards and similar → "Civil works"; parks → "Civil works/ Parks"; children play equipment or gym (with parks) → "Civil works/ Parks/ Gym equipments".
- Portal order: fill Sanction Particulars before Sub Work/BOQ (saving Sanction wipes Sub Work and BOQ); if they are still wiped, re-create Sub Work and re-upload the BOQ.
- Never skip the Commercial Stage form: G.O.Ms.No.680 Applicable = "No", Maximum allowed Tender Percentage = "Equal To ECV", Save.
- Terms & Conditions: three sections reading "As per tender doc/conditions"; the Eligibility one adds "and GO No 94".
- Tender documents are uploaded only after every value in the document matches the calculated values; otherwise the document is corrected first.
