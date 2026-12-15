# Tender Upload Runbook – eGP Portal Telangana (tender.telangana.gov.in)

> Copy of the master runbook kept in the Claude Project "Automatic Tender upload" (version of 16 Dec 2026). It describes the manual-assisted workflow that the app must reproduce. If the two copies differ, the newer date wins; update both.

Owner: SE, Uppal Zone, MMC (login se-ghmc-uz-t). Assistant: Claude, using Claude in Chrome.
First live run: Tender ID 751708, NIT 25/SE(M)/UZ/MMC/185/2026-27, published 30-11-2026.
G.O.94 steps taken from the user's recording of Tender ID 752815, NIT 26/SE(M)/UZ/MMC/187/2026-27 (5 Dec 2026).

## 1. What the user gives (only this)
1. Tender document (.docx)
2. BOQ (.xlsx or .xls). The same file is also uploaded as the Building Materials estimate.
3. Bid submission start and closing date/time. PQ stage = closing + 2 min; Commercial stage = closing + 4 min, unless the user says otherwise (same for G.O.66 and G.O.94).
3a. **Administrative Sanction reference number** for each work (asked in Sanction Particulars; it is not in the tender document – e.g. 27-189: 404687). Ask for it if not given.
4. **G.O.66 or G.O.94?** ALWAYS ask this, together with the bid times and any other questions, every time the user gives a BOQ + tender document and says to go for tender. The answer decides the document check (section 5) and the portal steps (section 3).

Everything else comes from the two files and the standard values below. Ask only if something is missing or doubtful.

## 2. Before touching the portal (no login yet)
1. Read the tender document and the BOQ. ECV = BOQ total; number of BOQ rows.
2. Fill the Tender Data Sheet (latest version: v6 – class from sanction amount). If the Excel file is not at hand, rebuild it by running the project doc claude/build_tender_data_sheet_v6.py (Python + openpyxl), or work the same values out by hand from section 5. (Do not update the sheet until all rules are final; then make separate G.O.66 and G.O.94 versions.)
3. Run the Document Check. The tender document must agree with the sheet on: NIT, name of work, ECV, period, EMD, solvency, bid capacity, similar works and minimum physical quantities (G.O.94 tenders only – see section 5), closing date.
4. Common corrections so far: clause 11 leftover fragment "IRRIGATION AND CAD (PW –COD) DEPARTMENT.)" (delete it, and the full stop after "invited)"); EMD "in favour of Commissioner, GHMC" → MMC. Upload a clean copy (tracked changes accepted).
5. Any mismatch or blank (for example AS authority or date, a missing amount): STOP. Report it; the user corrects the tender document first. Upload only when everything matches.
6. Check the advisory: a BT road work with G.O.66 = Yes → confirm with the user (BT roads mostly not G.O.66).
7. When everything is READY, ask the user to log in. The portal logs out after about 10 minutes idle, so log in only when ready.
8. **Add the approved files to the app's sample set** (user decision, 16 Dec 2026): once the Document Check is all clear, copy the final tender document and BOQ into the `samples` folder of the private repository github.com/develaavi7-bot/tender-assistant as `<NIT short>.docx` and `<NIT short>_BOQ.xlsx` (e.g. `27-189.docx`, `27-189_BOQ.xlsx`), add a line to `samples/README.md`, push, and check that the build passes. A failing build means the app reads that tender differently from this check – report it to the user and fix the app. Until the app is finished, tenders continue to be uploaded this way, through the Claude Project.

## 3. Portal order (one click at a time, wait for each page; no fast or double clicks)
1. Footer link "Enquiry Creation" → Tender Creation form → Save and Continue → "Skip Copy". (Opening the tender again from Tenders Under Creation also shows the Copy Tender page: click "Skip Copy" again.) **Never use "Copy Tender"** – always create every module fresh (user decision, 15 Dec 2026).
   - G.O.66 Applicable: Yes for G.O.66 tenders, **No for G.O.94 tenders**.
   - Name of Project: G.O.66 "Civil works"; **G.O.94: the type of work from the name of work** (e.g. Box Drain, Community Halls/Buildings/Graveyards/Civil works, Compound wall/civil works, BT roads).
2. **Fill Sanction Particulars FIRST** (saving the Sanction wipes the Sub Work and BOQ – seen again in the G.O.94 recording: ECV went back to 0).
3. SOR: Create Sub Work → select the sub work → "Click here to Upload BOQ" → file + number of rows → Upload. Check that the dashboard ECV equals the BOQ total.
4. EMD.
5. Decrypters: tick both users (DYEE + SE UZ) → Add Decrypter.
6. Supporting Documents from Vendor: one row per checklist item in the tender document, with Mandatory ticks as in the document (G.O.94 documents also carry the similar works, quantities executed, solvency and bid capacity rows – copy them word for word).
7. Terms & Conditions.
8. Geographical Particulars.
9. Configure Stages → Select Schema → Save. Edit the PQ and Commercial times (closing +2 / +4 min).
   - **G.O.66:** schema "Double Packet - Percentage(GO 66)". PQ forms: Key Critical Equipment, Previously Executed works (10 / 0.1 / 3.0), Key Personnel, Eligibility Criteria. Supporting Document Required = Yes for the first three, with descriptions.
   - **G.O.94:** schema "Double Packet - Percentage". PQ forms: Key Critical Equipment, Previously Executed works, Work Done as a Prime Contractor, Key Personnel, Works On Hand/Tendered Details, Similar Work Details, Eligibility Criteria. Commercial: Percentage Wise Rate.
     - Previously Executed works: 10 / 0.1 / 3.0 (the portal shows 2.0 by default – change it to 3.0).
     - **Work Done as a Prime Contractor** (minimum quantities): for each item type the Principal Item Name (e.g. "RCC /VRCC/RMC M20 & above", "HYSD Steel bar reinforcement"), tick its BOQ rows (same unit only), Save. The portal adds up the ESTIMATE quantity and amount itself – never type the year-adjusted figure. Rows of the same material are grouped into one item, and grouped even when single rows are below 10% of ECV if the group together crosses 10%. Then tick the **"Select Prime"** box of every principal item and click Continue (user rule, 5 Dec 2026).
     - **Eligibility Criteria:** the G.O.94 row comes pre-filled ("III Class") – change it to the class from the sanction amount (G.O.94 table); add the G.O.66 row with the + icon and its class. Similar works value, minimum quantities, liquid assets and bid capacity fill themselves in – check them against the sheet, then Save.
     - Supporting Document Required = **Yes for all six forms**, description "as per tender doc".
   - **Commercial Stage Form – NEVER SKIP:** G.O.Ms.No.680 Applicable = No; Maximum allowed Tender Percentage = Equal To ECV → Save.
10. Estimate of Building Materials: all 7 "Not Required", remarks NA, upload the BOQ file, tick the certification (user has authorised this) and Save — do not stop here.
11. **Single tender – hand-over at the document stage (user decision, 16 Dec 2026):** when steps 1–10 are saved, check the Dashboard (every module green except Upload Tender Documents, SOR green, ECV not 0 – if the Sub Work or BOQ was wiped, re-create it and re-upload). Then open Upload Tender Documents and play 3 beeps in the portal tab (javascript: AudioContext, square wave 990 Hz, 3 x 0.4 s) and tell the user. This is the last stage before approval: the user uploads the tender document himself and then approves the tender himself. Claude does not upload the document and never approves.
12. Tender Consolidation View → check (before the hand-over, if the portal allows it before the document upload).
13. (Done by the user after his upload) Dashboard all green → Save and Continue → Approve Tender page.
14. **Claude never approves or publishes.** Approval and publishing are always done by the user (or as his senior officers decide). If Claude is ever on the Approve Tender page, it clicks the footer "Dashboard" so the tender stays in Tenders Under Creation on the SE's ID. If publishing happens after the bid start date, update the dates first.
15. Many works in one notice (BATCH MODE, user decision 16 Dec 2026): check all documents first and send one summary table; then create every tender in turn, leaving each one in Tenders Under Creation with all modules filled (no document upload, no approval). No beep at the document stage in batch mode. Finish with a list of Tender ID / NIT / name of work / ECV. Then the user uploads each tender's document and gives approval himself, one tender at a time from Tenders Under Creation. Batch mode is used ONLY when there is a batch of tenders; a single tender follows step 11.
16. **Logout beep – every mode (user decision, 16 Dec 2026):** whenever the portal logs out at any point (single tender or batch), play **6 beeps** at once in the portal tab (same tone, 6 x 0.4 s – so it sounds different from the 3-beep document signal) and tell the user to log in again. After he logs in, reopen the tender from Tenders Under Creation (edit icon → Skip Copy), check which modules are really saved, and continue from the first one that is not.

The user types every password or DSC PIN; Claude never does.

## 4. Standard values
| Field | Value |
|---|---|
| Name of Project | G.O.66: Civil works. G.O.94: type of work from the name of work (Box Drain, Community Halls/Buildings/Graveyards/Civil works, Compound wall/civil works, BT roads, Sports infrastructure/Civil works, ...) |
| Bidding / Competitive / Procurement | Open / NCB / Works |
| Package / Evaluation type / Criteria | N/A / Percentage / Based On Price |
| Type of Work | Civil Engineering Works |
| Bid Call / Form of Contract | Short Tender Notice / L.S |
| JV / Pre-bid | Not Applicable / Not Applicable |
| ECV option | Tender Cost Derived From BOQ Items |
| Bid validity | 90 days |
| Officer Inviting Bids / Bid Opening Authority | Superintending Engineer(UZ) |
| Address / Contact / Email | Superintending Engineer, Uppal Zone, MMC / 8790374055 / seuppalzone.ghmc@gmail.com (user: final, 5 Dec 2026) |
| Sub Work name and description | From the name of work: BT road (bitumen / recarpeting / BT), CC road, Box drain, UGD, SWD line, Building works (community hall / building), Civil works/ Parks, Civil works/ Parks/ Gym equipments, else Civil works |
| Sub Work T&C | As per tender doc/conditions (G.O.66 and G.O.94) |
| EMD | Applicable, Percentage 1, payable to Commissioner MMC. Exempted (+ BG) ONLY for works under reservation (e.g. "Reserved for SC community") and up to ₹1 Cr. Unreserved works: untick Exempted (Online + Challan + BG), whatever the ECV |
| Sanction | Scheme Others; Funding Organization; TS "Not Applicable" (known portal behaviour) with number filled; SE Office / Superinteding Engineer Uppal Zone; SSR 2026-27 |
| T&C | Eligibility: "as per tender doc/conditions and GO No 94"; Technical and Legal: "as per tender doc/conditions" |
| Geographical | Telangana / Medchal-Malkajgiri / Mandal as per location (Kapra circle: Kapra; Uppal circle: Uppal; other circles such as Ghatkesar or Boduppal: pick the circle's mandal if it is in the dropdown, otherwise Uppal – user, 15 Dec 2026); Assembly = Uppal for Kapra, Nacharam, Boduppal, Ghatkesar and Uppal circles / Parliament Others "Malkajgiri" |
| Eligibility G.O.s | Always both G.O.66 and G.O.94; class from SANCTION AMOUNT (table below). Class box accepts letters only: write "IV and above", not "&". G.O. box max 40 characters: "G.O.Ms.No.94 I&CAD(PW-COD) dt.01.07.2003" |
| Critical equipment (as in tender doc; usual for CC road / box drain) | Hydraulic Excavator/JCB, Tipper, Water tanker – capacity NA, quantity 1 each |
| Key personnel (usual) | Graduate Engineer 1 year 1; Diploma Engineer 1 year 1 |
| Previously executed works | 10 years / weightage 0.1 / bid capacity coefficient 3.0 |
| Vendor documents | Copy every checklist row from the tender document word for word (amounts as in the document); Mandatory/Optional as the document says (a blank remark = Mandatory) |
| PQ supporting doc descriptions | G.O.66: Proof of own/leased critical equipment; Certificates of works executed; Certificates of key personnel. G.O.94: "as per tender doc" for all six forms |

## 5. Rules and formulas
- Class by SANCTION AMOUNT (TS/AS amount, not ECV; an amount exactly on a limit falls in the lower "up to" band). Class goes ONLY on the portal eligibility form; never add or change class wording in the tender document (user rule from 3 Dec 2026):
  - G.O.66 dt. 20.4.15: V up to 50 L; IV up to 1 Cr; III up to 4 Cr; II up to 10 Cr; I up to 30 Cr; Special above that.
  - G.O.94 dt. 01.07.2003: V up to 10 L; IV 10–50 L; III 50 L–1 Cr; II 1–2 Cr; I 2–10 Cr; Special above 10 Cr.
- EMD = 1% of ECV (normal rounding).
- Solvency / liquid assets = ECV × 3 ÷ period (months).
- Bid capacity = ECV.
- **Similar works and minimum physical quantities – depends on the G.O. (user rule from 5 Dec 2026):**
  - G.O.66 tenders: the contractor is NOT asked for similar nature of works or for minimum physical quantities executed. Only the financial turnover statement for the last 10 years. If a G.O.66 document contains either condition, report it to the user (do not edit it yourself).
  - G.O.94 tenders: BOTH conditions are MANDATORY in the tender document. If either is missing or blank: STOP and report; the user corrects the document first.
  - Similar nature of works value (G.O.94) = ECV × 0.5 × 12 ÷ period.
  - Minimum physical quantities (G.O.94):
    - Which items: every BOQ item (or group of BOQ rows of the same material) whose AMOUNT crosses 10% of ECV. Rows of the same material are grouped, and the group counts even if single rows are below 10%.
    - Tender document: shows those items with the quantity adjusted to the number of years. Document check = every item above 10% of ECV is listed (none missing, none extra); report any gap.
    - Portal: tick the BOQ rows on the Work Done as a Prime Contractor form; the portal takes the ESTIMATE quantity and calculates the required quantity by its own formula – never type the year-adjusted figure from the document.
    - Usual items (table below): if a usual item for that type of work is BELOW 10% of ECV, leave it out but FLAG it to the user in the document-check report (item, amount, % of ECV). The user decides.
  - **Steel – two separate items, never combined:**
    - Reinforcement steel: specified as "HYSD steel (Fe 415 / Fe 500 / TMT)" – HYSD, with the grades in brackets.
    - Mild steel: "Supply, delivery and erection of mild steel / structural steel".
    - Each is tested against 10% of ECV on its own.
  - Typical G.O.94 works in Uppal zone and the items usually asked as minimum quantities:
    | Type of work | Usual minimum-quantity items |
    |---|---|
    | Box drain | Concrete (with grade; e.g. "RCC /VRCC/RMC M20 & above", all such rows grouped), HYSD steel (Fe 415 / Fe 500 / TMT) |
    | Community hall | Brickwork, plastering, mild steel / structural steel (supply, delivery and erection – usually about 10% of ECV) |
    | Parks | Kerb stones, pavement / footpath flooring area |
    | Sports infrastructure | From NIT 27-189/190/191 (Dec 2026): mild steel (supply and placing), ITF 8-layer acrylic flooring (Sft), artistic acrylic painting (Sft), concrete "PCC/RCC/VRCC/RMC M25 grade & above" (Cum), prefabricated container room (Nos) |
    | Any other work with mild steel | Mild steel / structural steel (supply, delivery and erection) |
- The concrete GRADE asked in the eligibility conditions is decided by the concerned engineer and may be lower than the BOQ grade (e.g. "M20 grade & above" when the BOQ has M25/M30), to widen competition since many contractors' past works are M20. This is NOT a mismatch – do not flag it. Group all BOQ concrete rows at or above the grade the document names (user rule, 15 Dec 2026).
- PCC / lean concrete (M10, 1:5:10 etc.) is NEVER included in the minimum-quantity (eligibility) concrete group – only RCC/VRCC/RMC of the grade named in the document (user rule, 15 Dec 2026).
- Slabs measured in Sqm (user rule, 15 Dec 2026): in the TENDER DOCUMENT the slab area is converted to Cum with the thickness given in the BOQ row (e.g. 72.86 Sqm × 0.15 = 10.93 Cum) and added to the Cum concrete quantity of that grade. The BOQ is NOT changed. On the PORTAL (Work Done as a Prime Contractor) the portal adds up only rows with the same unit, so make two principal items for that concrete: one with all the Cum rows, and a separate one with the slab row(s) in Sqm. The portal Cum total will therefore be lower than the document figure – this is expected.
- Check other unit errors in the BOQ (e.g. RMC in "Sqm", rooms in "Sqm") and report them to the user.
- Where the portal offers ready-made suggestions (for example equipment types), pick the matching one; otherwise type the text as written in the tender document.

## 6. Known portal behaviour
- Opening a page directly by its address, or clicking quickly / double-clicking, logs you out ("logged out due to a double-click action"). Use the footer links and single clicks. Seen twice in the G.O.94 recording.
- Date fields accept the calendar picker only (set hour and minute, then pick the day).
- Fields that will not save blank: Address, Contact, Email; Sub Work description and T&C; PQ supporting doc descriptions (when Required = Yes).
- Advisory on the vendor documents page: do not insist on proof of online EMD or transaction fee payment.
- Text typed into portal fields must use a plain hyphen "-", never the long dash "–": the portal saves the long dash as "?". Vendor-document rows cannot be edited after saving, only deleted (the delete icon may open a pop-up box only the user can answer).
- Any pop-up box (alert/confirm) freezes the page until the user answers it in Chrome; Claude cannot answer it.
- Stages: the schema gives default times (e.g. 03:01 / 03:06 or 03:08 PM); always edit them to closing + 2 min and + 4 min.
- BOQ upload: a message like "12th Excel row not inserted" for the total row is normal; check the inserted row count equals the BOQ items.
- Re-uploading a corrected tender document: give it a new file name (e.g. "... Rev1.docx"), attach it, then delete the old one.
- Beeps are only heard while the portal tab is the one on screen: the portal Chrome window must stay open and in front.
- (Tender 752826, 5 Dec 2026) Logged out twice mid-run: once after several quick clicks on a calendar minute arrow (type the minute instead), once on a form click a few minutes after login. Keep only the one portal tab open, pause about 5 s after each page load, avoid rapid repeated clicks.
- The "Tender DashBoard >>" breadcrumb is not a link on most pages; use each page's "Previous" button (or footer Tenders Under Creation → edit icon → Skip Copy) to return.
- Vendor-document page: the Mandatory tick boxes are offset from the text rows if set by index; set them row by row and check before Save (rows cannot be edited after saving).
- (15 Dec 2026, NIT 27-189) BOQ bulk upload: the user's .xlsx (extra % column with formulas, total-row formula) gave "Please Check Your Excel Sheet Format!". A plain copy with only the 8 BOQ columns, values only, no total row, saved as .xls (LibreOffice) worked: "76 out of 76 records inserted". Number of rows = item rows only.
- BOQ text with < > " ' ≥ (e.g. LED specs, 7'1'' poles, 4" x 4") made the portal END THE SESSION ("terminated due to the input of restricted or sensitive information"). In the upload copy write them out (< less than, > more than, ≥ not less than, " inch, ' ft); quantities, rates, units and amounts unchanged. Use the same cleaned .xls for the Building Materials upload.
- Vendor-document rows: max 400 characters each (row 5 of the 27-189 checklist was 428 because of a repeated phrase "with supporting certificates"; one repeat removed).
- Tender Creation form now also has EMD Type (TenderWise), Display Rank (Lowest) and a fixed, pre-ticked Corpus Fund box (G.O.Ms.No.6/8, 0.05%).
- Attach Documents for the tender document: for 27-189 it uploaded straight away with no box; for 27-190 a box DID open (only the user can answer it). Always beep and ask the user to stay at the PC. The box can take long enough for the portal to log out for inactivity - check the uploaded-documents list after re-login.
- (15 Dec 2026, 754822) After a session drop, a stage form can look filled but NOT be saved (Eligibility Criteria showed "Criteria Filled Status = No" and Configure Stages went red). Before the final Save and Continue, open Configure Stages > PQ Stage Forms and check every form shows "Yes"; re-open and Save any "No".
- Save and Continue on the PQ Stage Forms page logged the user out twice in a row on 754822 (same step where the Commercial form had earlier ended a session). Save each form individually first, so nothing is lost if this happens.
- BOQ upload page: after choosing the file the page can shift; clicking Upload by screen position once hit a footer link instead (no upload, ECV stayed 0). Click the Upload button by its element reference, then check "N Out of N Records have been inserted".
- Mandal dropdown (Medchal-Malkajgiri) has: Alwal, Bachupally, Balanagar, Dundigal Gandimaisamma, Ghatkesar, Kapra, Keesara, Kukatpally, Malkajgiri, Medchal, Medipally, Qutballapur, Shamirpet, Uppal (no Boduppal - use Uppal per user rule).
- G.O.66 eligibility row text (40 chars): "G.O.Ms.No.66 I&CAD(Reforms) dt.20.4.2015".
- Before Enquiry Creation, check Tenders Under Creation for a draft with the same NIT; if found, continue that draft (ask the user) instead of creating a duplicate.
