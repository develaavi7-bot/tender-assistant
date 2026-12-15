using System.Text.RegularExpressions;
using TenderAssistant.Core.Models;
using TenderAssistant.Core.Rules;

namespace TenderAssistant.Core.Checks;

/// <summary>One proposed principal item for "Work Done as a Prime Contractor" (G.O.94).</summary>
public sealed class ProposedItem
{
    public string Name { get; set; } = "";
    public string PortalItemName { get; set; } = "";
    public string Unit { get; set; } = "";
    public List<BoqItem> Rows { get; } = new();
    public decimal Amount => Rows.Sum(r => r.Amount);
    public decimal PercentOfEcv { get; set; }
    public bool AboveThreshold { get; set; }
    /// <summary>Estimate quantity for the portal (same unit rows only).</summary>
    public decimal EstimateQty => Rows.Sum(r => r.Quantity);
    /// <summary>Quantity for the tender document: Sqm slabs converted to Cum with the BOQ thickness.</summary>
    public decimal DocumentQty { get; set; }
    public string DocumentUnit { get; set; } = "";
    public List<string> Notes { get; } = new();
    public bool Selected { get; set; }
}

/// <summary>
/// Proposes the minimum-quantity items from the BOQ (runbook section 5). The user reviews and can
/// change the selection on screen – this is a proposal, never applied without review.
/// </summary>
public static class MinQuantityProposer
{
    public sealed class Result
    {
        public decimal Ecv { get; init; }
        public decimal Threshold { get; init; }
        /// <summary>Items for the tender document (concrete Cum + slab Sqm combined).</summary>
        public List<ProposedItem> DocumentItems { get; } = new();
        /// <summary>Items for the portal (same unit only: concrete Cum and slab Sqm separate).</summary>
        public List<ProposedItem> PortalItems { get; } = new();
        public List<string> Flags { get; } = new();
    }

    public static Result Propose(BoqData boq, TenderRules rules, int? concreteMinGrade = null)
    {
        var r = rules.Rules;
        var ecv = boq.Ecv;
        var res = new Result { Ecv = ecv, Threshold = rules.MinQuantityThreshold(ecv) };
        var used = new HashSet<int>();

        foreach (var g in r.MinQuantityGroups)
        {
            var minGrade = concreteMinGrade ?? g.DefaultMinGrade;
            var members = boq.Items.Where(i => !used.Contains(i.ExcelRow) && Belongs(i, g, rules, minGrade)).ToList();
            if (members.Count == 0) continue;
            foreach (var m in members) used.Add(m.ExcelRow);

            var docItem = new ProposedItem
            {
                Name = g.Name,
                PortalItemName = g.UsesGrade ? g.PortalItemName.Replace("{grade}", minGrade.ToString()) : g.PortalItemName,
            };
            docItem.Rows.AddRange(members);
            docItem.PercentOfEcv = ecv == 0 ? 0 : docItem.Amount / ecv * 100m;
            docItem.AboveThreshold = docItem.Amount > res.Threshold;
            docItem.Selected = docItem.AboveThreshold;

            // Document quantity: Cum + (Sqm slab × thickness)
            var mainUnit = members.GroupBy(m => rules.Rules.NormaliseUnit(m.Unit)).OrderByDescending(x => x.Sum(y => y.Amount)).First().Key;
            if (g.SqmToCumByThickness)
            {
                mainUnit = "cum";
                decimal qty = 0;
                foreach (var m in members)
                {
                    var u = rules.Rules.NormaliseUnit(m.Unit);
                    if (u == "cum") qty += m.Quantity;
                    else if (u == "sqm")
                    {
                        var t = ThicknessMetres(m.Description);
                        if (t is null) docItem.Notes.Add($"Row {m.ExcelRow}: slab in Sqm but no thickness found in the description – convert by hand.");
                        else { qty += m.Quantity * t.Value; docItem.Notes.Add($"Row {m.ExcelRow}: {m.Quantity} Sqm × {t.Value} m = {m.Quantity * t.Value:0.##} Cum"); }
                    }
                }
                docItem.DocumentQty = qty;
            }
            else docItem.DocumentQty = members.Where(m => rules.Rules.NormaliseUnit(m.Unit) == mainUnit).Sum(m => m.Quantity);
            docItem.DocumentUnit = mainUnit;
            docItem.Unit = mainUnit;
            res.DocumentItems.Add(docItem);

            if (!docItem.AboveThreshold)
                res.Flags.Add($"{g.Name}: {docItem.Amount:N0} = {docItem.PercentOfEcv:0.0}% of ECV – below 10%, left out (for your information).");

            // Portal: one principal item per unit
            foreach (var byUnit in members.GroupBy(m => rules.Rules.NormaliseUnit(m.Unit)))
            {
                var p = new ProposedItem
                {
                    Name = byUnit.Count() == members.Count ? g.Name : $"{g.Name} ({byUnit.Key})",
                    PortalItemName = docItem.PortalItemName,
                    Unit = byUnit.Key,
                    PercentOfEcv = docItem.PercentOfEcv,
                    AboveThreshold = docItem.AboveThreshold,
                    Selected = docItem.Selected,
                };
                p.Rows.AddRange(byUnit);
                p.DocumentQty = p.EstimateQty; p.DocumentUnit = byUnit.Key;
                res.PortalItems.Add(p);
            }
        }

        // Any other single BOQ row above 10% of ECV
        foreach (var i in boq.Items.Where(i => !used.Contains(i.ExcelRow) && i.Amount > res.Threshold))
        {
            var p = new ProposedItem
            {
                Name = Short(i.Description),
                PortalItemName = Short(i.Description),
                Unit = rules.Rules.NormaliseUnit(i.Unit),
                PercentOfEcv = ecv == 0 ? 0 : i.Amount / ecv * 100m,
                AboveThreshold = true,
                Selected = true,
            };
            p.Rows.Add(i);
            p.DocumentQty = i.Quantity; p.DocumentUnit = p.Unit;
            res.DocumentItems.Add(p);
            res.PortalItems.Add(p);
        }
        return res;
    }

    private static bool Belongs(BoqItem i, MinQtyGroupRule g, TenderRules rules, int minGrade)
    {
        var d = i.Description.ToLowerInvariant();
        if (!g.AnyWords.Any(w => d.Contains(w))) return false;
        if (g.ExcludeWords.Any(w => d.Contains(w))) return false;
        var unit = rules.Rules.NormaliseUnit(i.Unit);
        if (g.Units.Count > 0 && !g.Units.Contains(unit)) return false;
        if (g.UsesGrade)
        {
            var grade = Grade(d);
            if (grade is null || grade < minGrade) return false;
        }
        return true;
    }

    /// <summary>Concrete grade from text: "M- 20", "M25", "M 30" → 20/25/30.</summary>
    public static int? Grade(string text)
    {
        var m = Regex.Match(text, @"\bm\s*-?\s*(\d{2})\b", RegexOptions.IgnoreCase);
        return m.Success ? int.Parse(m.Groups[1].Value) : null;
    }

    /// <summary>"(Slab (150MM THICK))" → 0.15 ; "Roof slab 125mm thick" → 0.125.</summary>
    public static decimal? ThicknessMetres(string text)
    {
        var m = Regex.Match(text, @"(\d{2,3})\s*mm\s*thick", RegexOptions.IgnoreCase);
        return m.Success ? int.Parse(m.Groups[1].Value) / 1000m : null;
    }

    private static string Short(string s)
    {
        s = Regex.Replace(s, @"\s+", " ").Trim();
        return s.Length <= 80 ? s : s[..80] + "…";
    }
}
