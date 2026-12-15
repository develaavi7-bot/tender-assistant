# Knowledge-Transfer Inventory – Telangana eProcurement Tender Assistant (Windows app)

Stage 1 and 2 of the development brief. Prepared 15 Dec 2026 in the Claude Project "Automatic Tender upload"; copied here 16 Dec 2026.

## 1. What was examined

| # | Source the brief asks for | What existed in the Claude Project | Status |
|---|---|---|---|
| 1 | Project knowledge files | `Tender_Upload_Runbook.md`, `build_tender_data_sheet_v6.py` | Read in full |
| 2 | PDFs, books, reference documents | None uploaded | Not available |
| 3 | Markdown files | Runbook only | Read in full |
| 4 | Claude Skills | No tender skill existed | Nothing to transfer |
| 5 | Browser automation instructions | Runbook sections 3 and 6 | Read in full |
| 6 | Tender-upload procedures | Runbook + saved notes (live runs 751708, 752418, 752815, 752826, 754822, NIT 27-189/190/191) | Read in full – see `Office_Rules_Notes.md` |
| 7 | Field mappings and validation rules | Data-sheet script v6 + runbook sections 4 and 5 | Read in full |
| 8 | Previous conversations | Only what was saved into the runbook and notes | Partly available |
| 9 | Scripts, selectors, automation configs | Only the Python data-sheet script. **No browser selectors were ever saved** – earlier runs were done live by Claude reading each page | Selectors: not available |
| 10 | Portal screenshots / recordings | 37 screenshots and two screen recordings (751701, 752815) were shared in earlier chats but never stored; only the facts taken from them survive | Not available |

## 2. Consolidated specification of the existing workflow

### 2.1 Inputs per tender
1. Tender document – .docx or .doc.
2. BOQ – .xlsx or .xls (also used for the Building Materials upload).
3. Bid submission start and closing date/time.
4. G.O.66 or G.O.94.
5. Administrative Sanction reference number (not in the tender document).
6. TS number, date, amount and AS authority, date, amount – from the document if present, otherwise typed.

### 2.2 Values worked out by the app
| Value | Rule |
|---|---|
| ECV | BOQ total |
| EMD | 1% of ECV, normal rounding |
| EMD mode | Exempted + BG only if the name of work says "Reserved…" AND ECV ≤ ₹1 Cr; otherwise Online + Challan + BG |
| Solvency / liquid assets | ECV × 3 ÷ period (months) |
| Bid capacity | = ECV |
| Similar works (G.O.94 only) | ECV × 0.5 × 12 ÷ period |
| Minimum quantities (G.O.94 only) | BOQ items/groups whose amount > 10% of ECV; document shows quantity × 0.5 × 12 ÷ period; portal gets only estimate rows ticked |
| Class of contractor | From sanction amount (higher of TS and AS), both tables; amount exactly on a limit → lower band |
| Sub Work name/description | Keyword rules from the name of work |
| Name of Project | G.O.66: "Civil works"; G.O.94: type of work |
| Mandal | Kapra circle → Kapra; Uppal → Uppal; other circles → circle's mandal if in dropdown, else Uppal |
| Assembly | Uppal for Kapra, Nacharam, Boduppal, Ghatkesar, Uppal circles |
| Stage times | PQ = closing + 2 min; Commercial = closing + 4 min |

### 2.3 Document check (must pass before any upload)
NIT, name of work, ECV, period, EMD, solvency, bid capacity, closing date; for G.O.94 also similar works and every minimum-quantity item (none missing, none extra). G.O.66 document containing similar-works or minimum-quantity conditions → report. Usual items below 10% → flag, don't add. PCC/M10 never in the concrete group; concrete grade in the document may be lower than BOQ grade (not a mismatch); Sqm slabs converted to Cum in the document only; HYSD and mild steel always separate. Known fixes: stray "IRRIGATION AND CAD (PW –COD) DEPARTMENT.)" fragment; "Commissioner, GHMC" → MMC. Unit errors in the BOQ reported. Any mismatch → STOP; the user corrects the document.

### 2.4 Upload copies prepared locally
- BOQ upload copy: only the 8 BOQ columns, values only, no total row, saved as .xls; characters < > " ' ≥ written out in words. Row count = item rows only.
- Vendor-document rows ≤ 400 characters; plain hyphen only.
- Corrected tender document re-uploaded under a new name ("… Rev1.docx").

### 2.5 Portal sequence
See `Tender_Upload_Runbook.md` section 3 (steps 0–14) and `APP_BUILD_SPEC.md` section 6.

### 2.6 Known portal behaviour
See runbook section 6.

## 3. Inconsistencies found inside the old knowledge (resolved)

| Item | Older source | Current rule |
|---|---|---|
| Class basis | Notes of 30 Nov: by ECV | By sanction amount (3 Dec) |
| Email | Data sheet v6: se-uppal-mmc@telangana.gov.in | seuppalzone.ghmc@gmail.com (5 Dec) |
| Portal order | Data sheet: BOQ before Sanction | Sanction first |
| Non-G.O.66 schema | Data sheet: "CONFIRM" | "Double Packet - Percentage" |
| G.O.66 eligibility text | Data sheet: over 40 characters | "G.O.Ms.No.66 I&CAD(Reforms) dt.20.4.2015" |
| Key personnel | Data sheet: Graduate Engineer only | + Diploma Engineer 1 year 1 |
| Bug in data sheet v6 | "Checks" tab requires 11 MATCH lines but Document Check has 9 rows | Fixed in the app |
| Similar-works check | Always checked in the sheet | Only for G.O.94 |
| Vendor-document texts | Two rows cut off in the sheet | App copies the checklist from each tender document |
| BOQ upload format | Sheet: user's .xlsx needs no conversion | Plain .xls copy required (15 Dec) |

## 4. Brief vs established rules – all settled by the user (15 Dec 2026)
1. Reference tender: none – every tender created fresh with Skip Copy.
2. Section Head decryptor: not needed – tick the two users the portal lists.
3. "17 mandatory fields": no such list existed; not needed – the app asks only what the two files lack.
4. ASD: dropped – never part of the workflow.
5. PDF tender documents: not accepted – .docx or .doc only (.doc converted through Microsoft Word).
6. Joint Venture: fixed "Not Applicable".

## 5. Still to come from the user
| Needed | Why |
|---|---|
| G.O.66 tender documents and BOQs | Finish and test the G.O.66 reading and checks |
| Portal page structure (HTML) of every tender-creation page | Essential for automation – no selectors exist. Plan: a "Portal Recorder" mode in the app that saves each page's structure (never passwords or typed values) while the user clicks through one tender |
| Portal screenshots (optional) | Screen wording and field order |

## 6. Feasibility notes
- Builds run on GitHub Actions (windows-latest); the Claude workspace cannot reach NuGet or the portal.
- Portal automation can only be tested on the user's PC with his login; it is not "working" until a real draft reaches Tenders Under Creation correctly.
- The app never types passwords, DSC PINs, OTPs or CAPTCHA, never answers portal pop-ups, never approves or publishes.
- No AI at run time: extraction is rule-based; anything not found is shown in red for the user to type.
