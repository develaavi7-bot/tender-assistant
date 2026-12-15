# Tender Assistant – Build Specification (hand-off for any developer or AI)

Last updated 16 Dec 2026. Read this first, then `Tender_Upload_Runbook.md` (the procedure the app automates) and `Office_Rules_Notes.md` (the user's own rules). Code status is in the repository `README.md`.

## 1. Purpose and user
- User: Superintending Engineer, Uppal Zone, Malkajgiri Municipal Corporation (MMC), Telangana. Civil engineer, no coding knowledge. Portal login `se-ghmc-uz-t`.
- Today he uploads tenders to the Telangana eProcurement portal (tender.telangana.gov.in) with Claude checking his files and driving Chrome. The app replaces that with a **standalone Windows desktop application**: no Claude, no AI API, no cloud service, no subscription, no Python.
- Everything runs on his office PC (Windows, Microsoft Word installed). Tender files, amounts and credentials never leave the PC.

## 2. What the user gives per tender (first screen, all at once)
1. Tender document – .docx or .doc (.doc converted to .docx through Microsoft Word, locally). No PDF.
2. BOQ – .xlsx or .xls in the portal's 8-column layout.
3. Bid submission start and closing date/time.
4. G.O.66 or G.O.94.
5. Administrative Sanction reference number.
6. Only if missing from the document: TS number/date/amount, AS authority/date/amount.
The app asks nothing else during the run.

## 3. Hard rules (never break)
1. Never type a password, DSC PIN, OTP or CAPTCHA. The user logs in himself.
2. Never answer a portal pop-up (alert/confirm/file box): pause, beep 3 times, wait for the user. Never upload the tender document: that is the user's step (single tender: after the 3 beeps; batch: later, tender by tender).
3. Never approve or publish. After Save and Continue opens Approve Tender, click the footer "Dashboard" and stop. The tender stays in "Tenders Under Creation".
4. Never use the portal's "Copy Tender" – always "Skip Copy".
5. Never upload unless the Document Check is all clear (no Mismatch, no Missing).
6. Never edit the user's tender document. Report problems; he corrects the document.
7. Never type into a field that cannot be identified with certainty. If a page or field is not where expected, stop and report (screenshot + page text into the log).
8. Distinguish "typed into the page" from "saved by the portal": a step counts as done only after the portal confirms it (message, status, or the dashboard icon turning green).
9. Portal text: plain hyphen only; no < > " ' ≥ (they end the session); vendor rows ≤ 400 characters; G.O. text ≤ 40 characters; class text letters only ("IV and above").
10. Behave like a careful person on the portal: one click at a time, wait for each page, pause ~5 s after page loads, no double clicks, never open portal pages by typed address (the portal logs out on direct navigation and rapid clicks).

## 4. Architecture

| Layer | Technology | Status |
|---|---|---|
| Core rules, readers, checks | .NET 8 class library `src/TenderAssistant.Core` | Done, tested |
| Office rules | `Rules/rules.json` (editable without rebuild) | Done |
| .docx reading | DocumentFormat.OpenXml | Done |
| .xlsx/.xls reading | ExcelDataReader | Done |
| .xls upload copy | NPOI (HSSF) | Done |
| .doc → .docx | Microsoft Word through COM (late-bound, `Word.Application`, SaveAs2 format 16), on the user's PC | To do |
| Desktop app | WPF (.NET 8, `net8.0-windows`), MVVM | To do |
| Browser automation | Microsoft.Playwright for .NET, driving the installed Microsoft Edge (`Channel = "msedge"`, headed, persistent profile) | To do |
| Local database | SQLite (Microsoft.Data.Sqlite) – tender history, runs, step log | To do |
| Secrets | None stored (user types the password). Settings in JSON; DPAPI if anything sensitive is ever stored | – |
| Installer | Inno Setup, self-contained publish (no .NET install needed), desktop shortcut | To do |
| Build/test | GitHub Actions `windows-latest`, every push | Running |

## 5. Screens (guided, step by step, plain language)

Left column: steps with status ticks – 1 Files, 2 Review, 3 Check, 4 Portal, 5 Done; below them History and Settings.

1. **Files** – Browse buttons for tender document and BOQ; date-time pickers for bid start and closing; G.O.66/G.O.94 choice; AS reference number; sanction fields appear only if the document lacks them (shown in red until filled). Button "Read and check".
2. **Review** – everything read, editable: NIT and date, name of work, circle, ward, ECV, EMD, period, TS/AS details, class (G.O.66 and G.O.94 rows), sub work, name of project, mandal, assembly, stage times; BOQ item count and total; vendor checklist rows (text + Mandatory tick, row length shown, > 400 in red); G.O.94: proposed minimum-quantity groups with their BOQ rows as tick boxes (user can tick/untick rows), % of ECV, document quantity and portal items (one per unit).
3. **Check** – Document Check list, green Match / red Mismatch / red Missing / grey Info, each with expected value, value in the document and a note. "Ready" only when nothing is red. Button to open the tender folder. Button "Save check report" (PDF or HTML).
4. **Portal** – "Open portal" starts Edge on tender.telangana.gov.in. Message: "Log in, then press Start upload." Live list of portal steps with status (waiting / typing / saved by portal / needs you / error). Big Pause and Stop buttons. 3 beeps and a flashing banner whenever the user is needed (document attach box, pop-up, logout).
5. **Done** – Tender ID, NIT, name of work, ECV; "left in Tenders Under Creation – not published". Saved to History.

Also: History (all tenders, status, open folder); Settings (office values from rules.json shown read-only with an "Edit rules file" button, tender folder location, backup/restore); Knowledge (opens this `knowledge` folder).

Beeps (user decisions 16 Dec 2026): (a) single tender – 3 beeps when the app reaches Upload Tender Documents, the last stage before approval; the user then uploads the document and approves himself; (b) any mode – 6 beeps whenever the portal logs out (different from the 3-beep document signal); (c) any pop-up only the user can answer.

Multi-work notices (BATCH MODE): the Files screen accepts several document+BOQ pairs; checks run for all first (one summary table); then the portal steps run one tender after another, filling every module EXCEPT Upload Tender Documents, with no Save and Continue / approval and no document-stage beep, returning to the footer Dashboard each time. Every tender is left in Tenders Under Creation; the Done screen lists Tender ID / NIT / name of work / ECV with "document upload and approval – by you". The user then uploads each document and approves each tender himself. Batch mode applies ONLY to a batch.

## 6. Portal automation – steps the app performs
Exact order and values: `Tender_Upload_Runbook.md` section 3 and 4. Summary:

0. Check Tenders Under Creation for a draft with the same NIT → ask the user to continue it or stop.
1. Footer "Enquiry Creation" → Tender Creation form (standard values; G.O 66 Applicable Yes/No; Name of Project; period; dates via calendar picker; EMD type TenderWise; Display Rank Lowest) → Save and Continue → Skip Copy.
2. Sanction Particulars (first!): Scheme Others; Funding Organization; TS "Not Applicable" with number; authority SE Office / Superinteding Engineer Uppal Zone; TS date and amount; SSR 2026-27; AS reference, authority, date, amount.
3. SOR: Create Sub Work (name, description, T&C) → Upload BOQ (.xls copy, number of rows) → confirm "N Out of N Records have been inserted" and ECV on the dashboard.
4. EMD (Applicable, Percentage 1, payable to Commissioner MMC; Exempted only for reserved works ≤ ₹1 Cr).
5. Decrypters: tick both listed users → Add Decrypter.
6. Supporting Documents from Vendor: one row per checklist item, text word for word (portal-safe), Mandatory tick row by row, verify before Save (rows cannot be edited after saving).
7. Terms & Conditions (three texts).
8. Geographical Particulars (state, district, mandal, assembly, parliament Others "Malkajgiri").
9. Configure Stages: schema by G.O.; stage times +2/+4 min; each PQ form saved on its own (G.O.66: 4 forms; G.O.94: 7 forms including Work Done as a Prime Contractor with Select Prime, Eligibility Criteria with both G.O. rows and classes); Commercial Stage form (G.O.680 = No, Equal To ECV). Then verify every PQ form shows "Yes".
10. Estimate of Building Materials: 7 × Not Required, NA, upload the BOQ .xls copy, tick certificate, Save.
11. Dashboard check: every module green except Upload Tender Documents, SOR green, ECV ≠ 0; Consolidation View if the portal allows it before the document.
12. Single tender: open Upload Tender Documents, beep 3 times and show "Your turn: upload the tender document, then approve". The app does NOT upload the document and never approves – the user does both. Batch: no beep; go to the footer Dashboard and start the next tender.
13. Report Tender ID (single) or the batch list with "document upload and approval – by you".

Logout (any mode, user decision 16 Dec 2026): beep 6 times at once, tell the user, wait for re-login, reopen the tender from Tenders Under Creation (edit icon → Skip Copy), re-check every module's status and continue from the first one not saved.

### Selectors – NOT YET KNOWN
No portal selectors exist. Before writing step code, add a **Portal Recorder** mode: the user logs in and clicks through one tender normally; for each page the app saves URL path, title, and the page's form structure (labels, input names/ids, select options, buttons) to `Recordings\<date>\page-NN.json` – **never** values typed into fields and never password fields. The developer builds a `portal-map.json` (page → field label → selector → expected label text) from these recordings. At run time every field is found by its label text and the selector must agree; if not, stop (rule 3.7). This also detects portal layout changes.

## 7. Local folders (on the user's PC)
`C:\TenderAssistant\` → `Rules\rules.json`, `Knowledge\` (copy of this folder), `Tenders\<NIT short>\` (original files, converted .docx, BOQ upload .xls, extraction JSON, check report, run log, screenshots), `Recordings\`, `Logs\`, `Backups\`, `tenders.db` (SQLite).
Backup = zip of Rules, Tenders and tenders.db; restore = unzip after confirmation.

## 8. Code map (existing)
- `Rules/rules.json`, `Rules/RuleSet.cs` – rule data and loader.
- `Rules/TenderRules.cs` – class tables, EMD, solvency, similar works, minimum quantity, sub work, name of project, mandal, assembly, stage times, portal-safe text.
- `Boq/BoqReader.cs` – BOQ reading and warnings (quantity × rate, total row mismatch, missing units).
- `Boq/BoqUploadCopyWriter.cs` – .xls upload copy with cleaned text; returns the changed rows.
- `Documents/TenderDocReader.cs` – reads all particulars, minimum quantities and checklist from the .docx template.
- `Checks/MinQuantityProposer.cs` – G.O.94 groups (document items and per-unit portal items), slab Sqm→Cum.
- `Checks/DocumentCheck.cs` – full Document Check (Match/Mismatch/Missing/Info).
- `tests/` – rule tests + every pair in `samples/` must pass the Document Check.

## 9. Testing rules
- Every approved real tender goes into `samples/` (`<NIT>.docx`, `<NIT>_BOQ.xlsx`) and must pass the Document Check in CI.
- Portal automation is "working" only after the user runs it on a real draft and it reaches Tenders Under Creation with every module green; record each such run in a test report (date, Tender ID, steps passed, problems).
- Test report columns: function / tested automatically / tested by the user on the portal / not yet tested.

## 10. Open items
1. G.O.66 samples (reading and checks for the G.O.66 template).
2. .doc → .docx conversion through Word.
3. WPF screens (section 5).
4. Portal Recorder, then portal map and step automation (section 6).
5. SQLite history, backup/restore.
6. Installer, user manual, troubleshooting guide, test report.
