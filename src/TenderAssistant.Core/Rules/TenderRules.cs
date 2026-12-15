using System.Text.RegularExpressions;
using TenderAssistant.Core.Models;

namespace TenderAssistant.Core.Rules;

/// <summary>The office's tender rules and formulas (runbook sections 4 and 5).</summary>
public sealed class TenderRules
{
    private readonly RuleSet _r;
    public TenderRules(RuleSet rules) => _r = rules;
    public RuleSet Rules => _r;

    /// <summary>Class of contractor from the sanction amount. An amount exactly on a limit falls in the lower band.</summary>
    public string ClassFor(GoType table, decimal sanctionAmount)
    {
        var t = _r.ClassTables[table.ToString()];
        foreach (var b in t.Bands)
            if (b.UpToRupees is null || sanctionAmount <= b.UpToRupees.Value) return b.Class;
        return t.Bands[^1].Class;
    }

    public string GoPortalText(GoType table) => _r.ClassTables[table.ToString()].PortalText;

    /// <summary>Sanction amount = the higher of the TS and AS amounts (data sheet v6).</summary>
    public static decimal? SanctionAmount(params decimal?[] amounts)
    {
        var known = amounts.Where(a => a is > 0).Select(a => a!.Value).ToList();
        return known.Count == 0 ? null : known.Max();
    }

    public decimal Emd(decimal ecv) => Math.Round(ecv * _r.Emd.Percent / 100m, 0, MidpointRounding.AwayFromZero);

    public bool EmdExempted(string nameOfWork, decimal ecv) =>
        nameOfWork.Contains(_r.Emd.ExemptionKeyword, StringComparison.OrdinalIgnoreCase) && ecv <= _r.Emd.ExemptionMaxEcvRupees;

    public decimal Solvency(decimal ecv, int periodMonths) => ecv * _r.Formulas.SolvencyMonths / periodMonths;

    public static decimal BidCapacity(decimal ecv) => ecv;

    public decimal SimilarWorks(decimal ecv, int periodMonths) => ecv * _r.Formulas.SimilarWorksFactor * 12m / periodMonths;

    public decimal MinQuantityRequired(decimal estimateQty, int periodMonths) =>
        estimateQty * _r.Formulas.MinQuantityFactor * 12m / periodMonths;

    public decimal MinQuantityThreshold(decimal ecv) => ecv * _r.Formulas.MinQuantityThresholdPercentOfEcv / 100m;

    public string SubWork(string nameOfWork) => FirstMatch(_r.SubWorkRules, nameOfWork) ?? _r.SubWorkDefault;

    public string NameOfProject(GoType go, string nameOfWork) =>
        go == GoType.GO66 ? _r.NameOfProjectGO66 : FirstMatch(_r.NameOfProjectGO94Rules, nameOfWork) ?? _r.NameOfProjectDefault;

    /// <summary>Mandal: Kapra circle → Kapra, Uppal → Uppal, others → the circle's mandal if it is in the portal dropdown, else Uppal.</summary>
    public string Mandal(string? circle)
    {
        if (!string.IsNullOrWhiteSpace(circle))
        {
            var m = _r.Geography.MandalDropdown.FirstOrDefault(x => x.Equals(circle.Trim(), StringComparison.OrdinalIgnoreCase));
            if (m != null) return m;
        }
        return _r.Geography.DefaultMandal;
    }

    /// <summary>Assembly is Uppal for the listed circles; otherwise null (user must choose).</summary>
    public string? Assembly(string? circle) =>
        circle != null && _r.Geography.AssemblyUppalCircles.Any(c => c.Equals(circle.Trim(), StringComparison.OrdinalIgnoreCase))
            ? _r.Geography.Assembly : null;

    /// <summary>Stage times: PQ = closing + 2 min, Commercial = closing + 4 min.</summary>
    public static (DateTime pq, DateTime commercial) StageTimes(DateTime closing) => (closing.AddMinutes(2), closing.AddMinutes(4));

    /// <summary>Makes text safe for the portal (no &lt; &gt; quotes or long dashes, which end the session or save as "?").</summary>
    public string PortalSafe(string text)
    {
        var s = text;
        // Measurements: 7'1'' -> 7 ft 1 inch ; 4" x 4" -> 4 inch x 4 inch
        s = Regex.Replace(s, @"(\d)\s*(?:''|""|“|”|″)", "$1 inch");
        s = Regex.Replace(s, @"(\d)\s*(?:'|‘|’|′)", "$1 ft ");
        // Any other quote mark is removed (e.g. ‘D’ quality -> D quality)
        s = Regex.Replace(s, @"['""‘’“”′″]", "");
        foreach (var rep in _r.PortalTextReplacements) s = s.Replace(rep.Find, rep.Replace);
        s = Regex.Replace(s, @"[ \t]{2,}", " ");
        return s.Trim();
    }

    private static readonly Regex QuoteChars = new(@"['""‘’“”′″]");

    public bool NeedsPortalCleaning(string text) =>
        QuoteChars.IsMatch(text) || _r.PortalTextReplacements.Any(rep => text.Contains(rep.Find));

    private static string? FirstMatch(IEnumerable<KeywordRule> rules, string text)
    {
        foreach (var rule in rules)
            if (rule.Any.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase))) return rule.Value;
        return null;
    }
}
