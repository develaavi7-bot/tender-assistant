# Instructions for any AI or developer working on this repository

This is the Tender Assistant: a standalone Windows desktop app (C# / .NET 8) that checks tender documents and BOQs and creates draft tenders on the Telangana eProcurement portal for the Superintending Engineer, Uppal Zone, MMC. It must run with no AI, no cloud service and no subscription.

Before changing anything, read in this order:
1. `knowledge/APP_BUILD_SPEC.md` – what to build, architecture, screens, portal steps, hard rules, open items.
2. `knowledge/Tender_Upload_Runbook.md` – the exact procedure and portal values the app automates.
3. `knowledge/Office_Rules_Notes.md` – the user's own rules and decisions (later date wins).
4. `knowledge/Sample_Analysis_GO94.md` and `samples/README.md` – real tender layouts.
5. `README.md` – current status.

Working rules:
- Keep office rules in `src/TenderAssistant.Core/Rules/rules.json`, not in code. When a rule changes, update `rules.json`, the runbook and `Office_Rules_Notes.md` together.
- Never weaken the hard rules in APP_BUILD_SPEC section 3 (no passwords typed, no pop-ups answered, never approve or publish, never Copy Tender, stop instead of guessing a field).
- Every pair in `samples/` must pass the Document Check. Add each newly approved tender there.
- Build and tests run on GitHub Actions (Windows). Do not claim anything works on the portal until the user has run it on a real draft.
- The user has no coding knowledge: write all screen text and messages in plain language.
- No Python in the shipped app.
