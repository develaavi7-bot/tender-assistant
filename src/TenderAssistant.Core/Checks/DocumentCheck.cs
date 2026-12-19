using TenderAssistant.Core.Models;
using TenderAssistant.Core.Rules;

namespace TenderAssistant.Core.Checks;

/// <summary>
/// Document Check (runbook section 2 and 5): every value in the tender document must agree
/// with the values worked out from the BOQ and the rules. Upload only when nothing is Mismatch or Missing.
/// </summary>
public static class DocumentCheck
{
    public static List<CheckResult> Run(TenderDocData doc, BoqData boq, UserInputs input, TenderRules rules,
        MinQuantityProposer.Result? minQty = null)
    {
        var list = new List<CheckResult>();
        var ecv = boq.Ecv;

        // ECV: document vs BOQ total (Re.1 tolerance)
        list.Add(Money("ECV (BOQ total)", ecv, doc.Ecv, 1m));

        // EMD: 1% of ECV; the document may drop the paise, so Re.1 tolerance
        bool emdShouldBeExempt = doc.NameOfWork != null && rules.EmdExempted(doc.NameOfWork, ecv);
        if (doc.EmdExemptedInDocument || emdShouldBeExempt)
        {
            if (doc.EmdExemptedInDocument && emdShouldBeExempt)
                list.Add(new CheckResult("EMD", "exempted (reserved work)", "exempted", CheckStatus.Match));
            else if (doc.EmdExemptedInDocument)
                list.Add(new CheckResult("EMD", "1% of ECV (not a reserved work up to Rs.1 Crore)", "exempted", CheckStatus.Mismatch,
                    "The document exempts EMD but the name of work does not say Reserved, or ECV is above Rs.1 Crore."));
            else
                list.Add(new CheckResult("EMD", "exempted (reserved work)", doc.Emd is null ? "not found" : Rupees(doc.Emd.Value), CheckStatus.Mismatch,
                    "Reserved work up to Rs.1 Crore: EMD should be exempted in the document."));
        }
        else list.Add(Money("EMD (1% of ECV)", rules.Emd(ecv), doc.Emd, 1m));

        if (doc.PeriodMonths is int period && period > 0)
        {
            // Lakh figures in the document have 2 decimals → tolerance Rs.1,000 (0.01 lakh)
            list.Add(Money("Solvency (ECV × 3 ÷ period)", rules.Solvency(ecv, period), doc.SolvencyAmount, 1000m));
            list.Add(Money("Bid capacity (= ECV)", TenderRules.BidCapacity(ecv), doc.BidCapacityAmount, 1000m));

            if (input.Go == GoType.GO94)
            {
                if (!doc.HasSimilarWorksCondition || doc.SimilarWorksAmount is null)
                    list.Add(new CheckResult("Similar nature of works (G.O.94)", Lakhs(rules.SimilarWorks(ecv, period)), "not found", CheckStatus.Missing,
                        "Mandatory for G.O.94 – correct the tender document first."));
                else
                    list.Add(Money("Similar nature of works (ECV × 0.5 × 12 ÷ period)", rules.SimilarWorks(ecv, period), doc.SimilarWorksAmount, 1000m));

                if (!doc.HasMinQuantityCondition || doc.MinQuantities.Count == 0)
                    list.Add(new CheckResult("Minimum physical quantities (G.O.94)", "required", "not found", CheckStatus.Missing,
                        "Mandatory for G.O.94 – correct the tender document first."));
                else if (minQty != null)
                    list.AddRange(CheckMinQuantities(doc, minQty, rules, period));
            }
            else
            {
                if (doc.HasSimilarWorksCondition)
                    list.Add(new CheckResult("Similar nature of works", "not asked in G.O.66", "present", CheckStatus.Mismatch,
                        "G.O.66 tenders do not ask for similar works – report to the user (do not edit)."));
                if (doc.HasMinQuantityCondition)
                    list.Add(new CheckResult("Minimum physical quantities", "not asked in G.O.66", "present", CheckStatus.Mismatch,
                        "G.O.66 tenders do not ask for minimum quantities – report to the user (do not edit)."));
            }
        }
        else list.Add(new CheckResult("Period of completion", "number of months", "not found", CheckStatus.Missing));

        // Closing date must be after start date and after the sanction dates
        if (input.BidStart is null || input.BidClosing is null)
            list.Add(new CheckResult("Bid submission dates", "start and closing", "not entered", CheckStatus.Missing));
        else if (input.BidClosing <= input.BidStart)
            list.Add(new CheckResult("Bid submission dates", "closing after start", $"{input.BidStart:dd-MM-yyyy HH:mm} / {input.BidClosing:dd-MM-yyyy HH:mm}", CheckStatus.Mismatch));

        var tsDate = doc.TsDate ?? input.TsDate;
        if (tsDate != null && input.BidStart != null && tsDate.Value.Date > input.BidStart.Value.Date)
            list.Add(new CheckResult("TS date", "on or before bid start", $"{tsDate:dd-MM-yyyy}", CheckStatus.Mismatch, "Sanction must be dated before the tender opens."));

        var sanction = TenderRules.SanctionAmount(doc.EstimateAmount, doc.AsAmount, input.TsAmount, input.AsAmount);
        if (sanction is null)
            list.Add(new CheckResult("Sanction amount", "needed for class of contractor", "not found", CheckStatus.Missing));
        else if (sanction < ecv)
            list.Add(new CheckResult("Sanction amount ≥ ECV", Rupees(ecv), Rupees(sanction.Value), CheckStatus.Mismatch, "Sanctioned total (incl. taxes) should not be below ECV."));

        if (string.IsNullOrWhiteSpace(input.AsReferenceNumber))
            list.Add(new CheckResult("Administrative Sanction reference number", "entered by you", "not entered", CheckStatus.Missing));

        // Advisory: BT road with G.O.66
        if (doc.NameOfWork != null && rules.SubWork(doc.NameOfWork) == "BT road" && input.Go == GoType.GO66)
            list.Add(new CheckResult("BT road under G.O.66", "", "", CheckStatus.Info, "BT road works mostly do not fall under G.O.66 – please confirm."));

        foreach (var w in doc.Warnings) list.Add(new CheckResult("Tender document", "", w, CheckStatus.Missing));
        foreach (var w in boq.Warnings) list.Add(new CheckResult("BOQ", "", w, CheckStatus.Info));
        return list;
    }

    private static IEnumerable<CheckResult> CheckMinQuantities(TenderDocData doc, MinQuantityProposer.Result p, TenderRules rules, int period)
    {
        var selected = p.DocumentItems.Where(i => i.Selected).ToList();
        var matchedDoc = new HashSet<DocMinQtyItem>();
        foreach (var item in selected)
        {
            var expectedReq = rules.MinQuantityRequired(item.DocumentQty, period);
            // Find the document line with the same unit and the closest estimate quantity
            var candidates = doc.MinQuantities.Where(d => !matchedDoc.Contains(d) &&
                rules.Rules.NormaliseUnit(d.Unit) == rules.Rules.NormaliseUnit(item.DocumentUnit)).ToList();
            var best = candidates.OrderBy(d => Math.Abs((d.EstimateQty ?? 0) - item.DocumentQty)).FirstOrDefault();
            if (best is null)
            {
                yield return new CheckResult($"Minimum quantity: {item.Name}", $"{item.DocumentQty:0.##} {item.DocumentUnit} ({item.PercentOfEcv:0.0}% of ECV)",
                    "not in document", CheckStatus.Mismatch, "Item above 10% of ECV is missing from the tender document.");
                continue;
            }
            matchedDoc.Add(best);
            var ok = Near(best.EstimateQty, item.DocumentQty) && Near(best.RequiredQty, expectedReq);
            yield return new CheckResult($"Minimum quantity: {item.Name}",
                $"est {item.DocumentQty:0.##} / req {expectedReq:0.##} {item.DocumentUnit}",
                $"est {best.EstimateQty:0.##} / req {best.RequiredQty:0.##} {best.Unit}",
                ok ? CheckStatus.Match : CheckStatus.Mismatch, string.Join("; ", item.Notes));
        }
        foreach (var extra in doc.MinQuantities.Where(d => !matchedDoc.Contains(d)))
            yield return new CheckResult($"Minimum quantity: {extra.Description}", "not above 10% of ECV", $"{extra.EstimateQty:0.##} {extra.Unit}",
                CheckStatus.Mismatch, "Listed in the document but not found above 10% of ECV – check (or adjust the selection on the review screen).");
        foreach (var f in p.Flags) yield return new CheckResult("Minimum quantity (below 10%)", "", f, CheckStatus.Info);
    }

    /// <summary>Documents round quantities (e.g. 6657.12 kg → 6657): allow rounding to whole units or 0.5%.</summary>
    private static bool Near(decimal? doc, decimal calc) =>
        doc is not null && (Math.Abs(doc.Value - calc) <= 1m || Math.Abs(doc.Value - calc) <= Math.Abs(calc) * 0.005m);

    private static CheckResult Money(string item, decimal expected, decimal? inDoc, decimal tolerance) =>
        inDoc is null
            ? new CheckResult(item, Rupees(expected), "not found", CheckStatus.Missing)
            : new CheckResult(item, Rupees(expected), Rupees(inDoc.Value),
                Math.Abs(inDoc.Value - expected) <= tolerance ? CheckStatus.Match : CheckStatus.Mismatch);

    public static string Rupees(decimal v) => v >= 100000m ? $"Rs. {v:N0} ({v / 100000m:0.00} L)" : $"Rs. {v:N0}";
    private static string Lakhs(decimal v) => $"{v / 100000m:0.00} Lakhs";
}
