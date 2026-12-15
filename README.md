# Tender Assistant – Telangana eProcurement (Uppal Zone, MMC)

A Windows desktop application that prepares and uploads tenders to tender.telangana.gov.in
from two files – the tender document (.docx/.doc) and the BOQ (.xlsx/.xls) – plus a few details
typed on the first screen (bid dates, G.O.66 or G.O.94, AS reference number). It runs entirely
on the user's PC: no AI, no cloud service, no subscription.

## Status (15 Dec 2026)

| Part | State |
|---|---|
| Office rules (class tables, EMD, formulas, sub work, mandal, portal-safe text) – `Rules/rules.json` | Written, unit tests written |
| BOQ reader (.xlsx/.xls, portal 8-column layout) | Written |
| BOQ upload copy (.xls, values only, characters cleaned) | Written |
| Tender document reader (.docx, Uppal Zone template) | Written, checked by hand on NIT 27-189/190/191 |
| Minimum-quantity proposal (G.O.94) | Written |
| Document Check | Written |
| .doc → .docx through Microsoft Word | Not started |
| Desktop screens (WPF) | Not started |
| Portal automation (Playwright + Edge) | Not started – needs portal page structure from the user's PC |
| Installer | Not started |

Nothing has been compiled or run yet; the first build runs on GitHub's Windows machine.

## Layout

- `src/TenderAssistant.Core` – rules, readers, checks (no Windows-only code)
- `tests/TenderAssistant.Tests` – rule tests and tests on real tenders (`samples/` folder)
- `knowledge/` – runbook and knowledge-transfer documents carried over from the Claude Project
- `.github/workflows/build.yml` – builds and tests on Windows at every push

The rules in `rules.json` come from `knowledge/Tender_Upload_Runbook.md`. When a rule changes,
change it in both places.
