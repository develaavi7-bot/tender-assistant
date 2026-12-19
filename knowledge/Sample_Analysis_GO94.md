# Sample analysis – G.O.94 tender documents and BOQs (NIT 27-189, 27-190, 27-191)

Analysed 15 Dec 2026. The files are in `samples/`.

## 1. BOQ layout (all three identical)
- One sheet named "BT"; row 1 = the portal's 8-column BOQ template headers (A Estimate Quantity, B Item Detailed Specification, C Work Type, D Item Short Description, E APSS/Morth Cl., F Rate, G UOM, H Amount).
- Item rows from row 2; extra columns after H differ (I "% of ECV" formulas; 27-190 has 10 columns).
- Last row differs: 27-189 and 27-190 `=SUM(H…)` in H; 27-191 has "ECV" in G and a typed value in H.
- Items: 27-189 = 76 (ECV 88,14,586), 27-190 = 63 (ECV 75,24,548), 27-191 = 56 (items total 58,05,003). Quantity × rate = amount on every row.
- Rows with < > " ' ≥ that must be written out in the upload copy: 27-189 rows 4, 30, 41, 44, 62, 70, 72, 76; 27-190 rows 39, 44, 45, 48, 49, 50, 52, 53, 62; 27-191 rows 29, 39, 40, 44, 47.
- Units are written inconsistently (Cum/cum, Sqm/sqm/SQM, kgs/Kg, Sqft/sft) – compare units case-insensitively; Sqft = sft, Kg = kgs.

Extraction rule: an item row = numeric quantity in A and numeric amount in H; stop at the first row without a quantity; ignore everything after column H.

## 2. Tender document layout (all three identical template)
| Value | Where found |
|---|---|
| NIT number and date | Paragraph "NIT. No.27/SE(M)/UZ/MMC/189/2026-27   Date.`10.12.2026" |
| Name of work | First table, row "NAME OF WORK" (full text incl. ward, circle, zone, year); same text in "Scope of work:" |
| Circle | Inside the name of work: "Ghatkesar Circle -06", "Boduppal Circle -10", "Uppal Circle -09" |
| Sanction amount, AS authority and date | "TECHNICAL SANCTION / APPROVAL" table: "Amount of Estimate Rs.108.00 Lakhs"; "Administrative Sanction accorded for Rs.108.00 Lakhs by the Commissioner, MMC. Dt.26.11.2026" |
| TS number and date | Same table: "142/SE(M)/UZ/MMC/2026-27, Date:10.12.2026" |
| ECV, EMD, period, solvency, bid capacity, similar works, minimum quantities | The 12-item particulars table – repeated in the NIT and qualification sections |
| Vendor-document checklist | Table after "CHECKLIST TO ACOMPANY THE TENDER" (Annexure-I): Sl. No / Description / Remarks (Mandatory or Optional) – 19 rows |
| Not in the document | AS reference number, bid dates ("As per NIT") |

A back-tick ` appears before many amounts and dates (Rupee-font remnant); the reader strips it.

## 3. Rule check against the documents (all MATCH)
| | 27-189 | 27-190 | 27-191 |
|---|---|---|---|
| ECV | 88,14,586 | 75,24,548 | doc 58,05,004 vs items 58,05,003 (Re.1, allowed) |
| EMD in document | 88,145 (1% = 88,145.86; within Re.1) | 75,245 | 58,050 |
| Solvency (ECV×3/6) | 44.07 L | 37.62 L | 29.03 L |
| Similar works / bid capacity | 88.14 L | 75.25 L | 58.05 L |
| Minimum quantities (6 months, so required = estimate) | MS 6657 kg (row 25); acrylic 6265 sft (row 71); artistic painting 15730 sft (row 73) | Concrete M20 & above 97.10 Cum (rows 5, 6, 11, 25–28; 86.17 Cum + 72.86 Sqm × 0.15); MS 9209 kg (row 17) | Concrete 113.84 Cum (rows 4–9, 24; 108.07 Cum + 57.67 Sqm × 0.10); acrylic 7166 sft (row 27); container room 2 Nos (row 30) |

## 4. Lessons for minimum-quantity grouping
- Pre-cast CC kerb blocks "of M30 grade" are NOT concrete-group items.
- WPC door frames, flush doors, galvanised-steel door frames, pickle-ball posts are NOT mild-steel items.
- The prefabricated container room (₹17 L, 29% of ECV) is a single item above 10%, not mild steel.
- The concrete group takes only Cum rows and Sqm slab rows of RCC/VRCC/RMC/design-mix/ready-mix concrete at or above the grade named, never PCC lean mixes.
- The app proposes; the user ticks/unticks on the review screen.

## G.O.66 samples added 19 Dec 2026 (22-161 and 23-171)

- Both are G.O.66 works (note "put to tender as per G.O.MS.No.66"). BOQ layout is the same 8 columns; 23-171 has a second sheet "SCHEDULE" (only the first sheet is read, shown as an Info line).
- G.O.66 documents have NO particulars table. EMD comes from the NIT row "EMD to be paid ..."; solvency and bid capacity come from the text/checklist ("Solvency certificate ... not less than Rs. X Lakhs", "Bid Capacity ... greater than Rs. X Lakhs"). No similar-works and no minimum-quantity condition.
- 22-161: link road, ECV 15,792,281, 3 months, EMD 157,923, solvency 157.92 L (= ECV x 3 / 3), bid capacity = ECV. 11 items.
- 23-171: underground drainage, reserved work, ECV 7,885,501, 4 months, EMD EXEMPTED, solvency 59.14 L, bid capacity 78.86 L. 15 items. Circle is written "Boduppal, Circle 10" (comma).
- The Document Check now passes for both (build green, 19 Dec 2026).
