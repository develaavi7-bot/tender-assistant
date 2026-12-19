using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using TenderAssistant.Core.Models;

namespace TenderAssistant.Core.Documents;

/// <summary>
/// Reads the particulars from a tender document (.docx) written in the Uppal Zone template
/// (checked on NIT 27-189, 27-190, 27-191). Every value that is not found stays null and is
/// reported, so the review screen shows it in red instead of guessing.
/// </summary>
public static partial class TenderDocReader
{
    public static TenderDocData Read(string docxPath)
    {
        if (!docxPath.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Only .docx can be read directly. Convert .doc to .docx first (the app does this through Microsoft Word).");

        using var doc = WordprocessingDocument.Open(docxPath, false);
        var body = doc.MainDocumentPart?.Document?.Body ?? throw new InvalidDataException("The document has no text.");

        var paragraphs = body.Descendants<Paragraph>()
            .Where(p => p.Ancestors<Table>().FirstOrDefault() is null)
            .Select(p => Clean(p.InnerText)).Where(t => t.Length > 0).ToList();
        var tables = body.Descendants<Table>().Where(t => t.Ancestors<Table>().FirstOrDefault() is null)
            .Select(TableRows).ToList();
        var rows = tables.SelectMany(t => t).ToList();

        var d = new TenderDocData { SourceFile = docxPath };

        // NIT number and date: "NIT. No.27/SE(M)/UZ/MMC/189/2026-27   Date.10.12.2026"
        foreach (var p in paragraphs)
        {
            var m = NitRegex().Match(p);
            if (!m.Success) continue;
            d.Nit = m.Groups["nit"].Value.Trim();
            d.NitDate = ParseDate(m.Groups["date"].Value);
            break;
        }

        // Name of work: first "NAME OF WORK" / "Name of work" row; fallback "Scope of work:"
        d.NameOfWork = Value(rows, @"^name of (the )?work$");
        if (d.NameOfWork is null)
        {
            var scope = paragraphs.FirstOrDefault(p => p.StartsWith("Scope of work", StringComparison.OrdinalIgnoreCase));
            if (scope != null) d.NameOfWork = Clean(scope[(scope.IndexOf(':') + 1)..]);
        }
        if (d.NameOfWork != null)
        {
            var c = CircleRegex().Match(d.NameOfWork);
            if (c.Success) d.Circle = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(c.Groups["circle"].Value.ToLowerInvariant());
            var w = WardRegex().Match(d.NameOfWork);
            if (w.Success) d.Ward = w.Groups["ward"].Value.Trim();
        }

        // Technical sanction / approval table
        d.EstimateAmount = Money(Value(rows, @"^amount of estimate"));
        var asText = Value(rows, @"^administrative sanction$");
        if (asText != null)
        {
            d.AsAmount = Money(asText);
            var by = Regex.Match(asText, @"\bby\s+(?:the\s+)?(?<auth>.+?)(?:\.\s*)?(?:Dt|Date)", RegexOptions.IgnoreCase);
            if (by.Success) d.AsAuthority = by.Groups["auth"].Value.Trim().TrimEnd('.', ',');
            d.AsDate = FirstDate(asText);
        }
        var tsText = Value(rows, @"^technical sanction$");
        if (tsText != null)
        {
            var n = Regex.Match(tsText, @"^\s*(?<no>[^,]+?)\s*,?\s*(?:Date|Dt)", RegexOptions.IgnoreCase);
            if (n.Success) d.TsNumber = n.Groups["no"].Value.Trim().TrimEnd(',');
            d.TsDate = FirstDate(tsText);
        }

        // Particulars table
        d.Ecv = Money(Value(rows, @"^estimate(d)? contract value"));
        // G.O.94 documents have a particulars table ("EMD"); G.O.66 documents only have the NIT row "EMD to be paid ..."
        var emdText = Value(rows, @"^emd$") ?? Value(rows, @"^emd to be paid");
        if (emdText != null && Regex.IsMatch(emdText, @"exempt", RegexOptions.IgnoreCase)) d.EmdExemptedInDocument = true;
        else d.Emd = Money(emdText);
        var period = Value(rows, @"^period of completion");
        if (period != null && Regex.Match(period, @"(\d+)\s*month", RegexOptions.IgnoreCase) is { Success: true } pm)
            d.PeriodMonths = int.Parse(pm.Groups[1].Value);
        d.SolvencyAmount = Money(Value(rows, @"^solvency"));
        d.BidCapacityAmount = Money(Value(rows, @"^bid capacity"));

        // G.O.66 documents have no particulars table: take the amounts from the text and the checklist
        var allText = paragraphs.Concat(rows.Select(r => string.Join(" ", r))).ToList();
        if (d.SolvencyAmount is null)
            d.SolvencyAmount = FirstAmount(allText, @"solvency certificates?[^.]{0,40}?not less than\s*Rs\.?\s*`?\s*(?<amt>[\d,\.]+\s*(?:lakhs?|crores?)?)");
        if (d.BidCapacityAmount is null)
            d.BidCapacityAmount = FirstAmount(allText, @"bid capacity[^.]{0,60}?(?:greater|more) than\s*Rs\.?\s*`?\s*(?<amt>[\d,\.]+\s*(?:lakhs?|crores?)?)");

        var similarLabel = rows.FirstOrDefault(r => Label(r) is { } l && Regex.IsMatch(l, @"^similar nature of work", RegexOptions.IgnoreCase));
        d.HasSimilarWorksCondition = similarLabel != null;
        // Value of similar works: "value not less than Rs.88.14 Lakhs" anywhere in the document text
        foreach (var t in paragraphs.Concat(rows.Select(r => string.Join(" ", r))))
        {
            var m = Regex.Match(t, @"similar nature of works?.{0,200}?value not less than\s*(?:Rs\.?)?\s*(?<amt>[\d,\.]+\s*(?:lakhs?|lakh|crores?|/-)?)", RegexOptions.IgnoreCase);
            if (m.Success) { d.SimilarWorksAmount = Money(m.Groups["amt"].Value); break; }
        }

        ReadMinQuantities(rows, d);
        ReadChecklist(tables, d);

        // Concrete grade asked, e.g. "PCC/RCC/VRCC/RMC M20 grade & above"
        var concrete = d.MinQuantities.FirstOrDefault(q => Regex.IsMatch(q.Description, @"\bM\s*-?\s*\d{2}\b", RegexOptions.IgnoreCase));
        if (concrete != null) d.ConcreteGradeAsked = Regex.Match(concrete.Description, @"\bM\s*-?\s*(\d{2})\b", RegexOptions.IgnoreCase).Groups[1].Value;

        // Report what is missing
        void Need(object? v, string what) { if (v is null) d.Warnings.Add($"{what} was not found in the tender document."); }
        Need(d.Nit, "NIT number"); Need(d.NitDate, "NIT date"); Need(d.NameOfWork, "Name of work");
        Need(d.Ecv, "Estimate Contract Value"); if (!d.EmdExemptedInDocument) Need(d.Emd, "EMD amount"); Need(d.PeriodMonths, "Period of completion");
        Need(d.SolvencyAmount, "Solvency amount"); Need(d.BidCapacityAmount, "Bid capacity amount");
        Need(d.TsNumber, "Technical Sanction number"); Need(d.TsDate, "Technical Sanction date");
        Need(d.AsAmount, "Administrative Sanction amount"); Need(d.AsDate, "Administrative Sanction date");
        Need(d.AsAuthority, "Administrative Sanction authority"); Need(d.Circle, "Circle (in the name of work)");
        if (d.Checklist.Count == 0) d.Warnings.Add("The checklist (Annexure-I, vendor documents) was not found.");
        return d;
    }

    private static decimal? FirstAmount(IEnumerable<string> texts, string pattern)
    {
        foreach (var t in texts)
        {
            var m = Regex.Match(t, pattern, RegexOptions.IgnoreCase);
            if (m.Success && Money("Rs." + m.Groups["amt"].Value.Trim().TrimEnd('.')) is { } v) return v;
        }
        return null;
    }

    private static void ReadMinQuantities(List<List<string>> rows, TenderDocData d)
    {
        // Header row: "Physical Quantities Desc. ... | : | Estimate Qty | Required quantity", then lettered rows a), b) ...
        var seen = new HashSet<string>();
        for (int i = 0; i < rows.Count; i++)
        {
            if (!rows[i].Any(c => c.Contains("Physical Quantities", StringComparison.OrdinalIgnoreCase))) continue;
            d.HasMinQuantityCondition = true;
            for (int j = i + 1; j < rows.Count; j++)
            {
                var r = rows[j];
                if (r.Count < 3 || !Regex.IsMatch(r[0], @"^[a-z]\)?\.?\)?\.?$", RegexOptions.IgnoreCase)) break;
                var cells = r.Where(c => c != ":").ToList();
                if (cells.Count < 4) break;
                var est = QtyUnit(cells[^2]); var req = QtyUnit(cells[^1]);
                var item = new DocMinQtyItem(cells[0], cells[1], est.qty, req.qty, est.unit ?? req.unit ?? "");
                if (seen.Add(item.Description + "|" + item.EstimateQty)) d.MinQuantities.Add(item);
            }
            if (d.MinQuantities.Count > 0) break; // the same table repeats later in the document
        }
    }

    private static void ReadChecklist(List<List<List<string>>> tables, TenderDocData d)
    {
        foreach (var t in tables)
        {
            if (t.Count < 3) continue;
            var h = t[0];
            if (!(h.Any(c => c.Equals("Description", StringComparison.OrdinalIgnoreCase)) &&
                  h.Any(c => c.StartsWith("Remark", StringComparison.OrdinalIgnoreCase)))) continue;
            foreach (var r in t.Skip(1))
            {
                if (r.Count < 3 || !int.TryParse(r[0].TrimEnd('.'), out var sl)) continue;
                if (r[1] == "2" && r[2] == "3") continue; // the "1 | 2 | 3" column-number row
                var remark = r[^1];
                // A blank remark counts as Mandatory (runbook section 4)
                var mandatory = string.IsNullOrWhiteSpace(remark) || remark.Contains("Mandatory", StringComparison.OrdinalIgnoreCase);
                d.Checklist.Add(new ChecklistRow(sl, r[1], mandatory));
            }
            if (d.Checklist.Count > 0) return;
        }
    }

    // ---------- helpers ----------

    private static List<List<string>> TableRows(Table t) =>
        t.Elements<TableRow>().Select(r => r.Elements<TableCell>()
            .Select(c => Clean(string.Join(" ", c.Elements<Paragraph>().Select(p => p.InnerText)))).ToList()).ToList();

    /// <summary>The label of a "No | Label | : | Value" or "Label | : | Value" row.</summary>
    private static string? Label(List<string> r)
    {
        int colon = r.FindIndex(c => c == ":");
        if (colon > 0) return r[colon - 1];
        if (r.Count >= 2 && Regex.IsMatch(r[0], @"^\d+[\.\)]?$|^[a-z]\)\.?$", RegexOptions.IgnoreCase)) return r[1];
        return r.Count > 0 ? r[0] : null;
    }

    private static string? Value(List<List<string>> rows, string labelPattern)
    {
        foreach (var r in rows)
        {
            var label = Label(r);
            if (label is null || !Regex.IsMatch(label.Trim(), labelPattern, RegexOptions.IgnoreCase)) continue;
            int colon = r.FindIndex(c => c == ":");
            var idx = colon >= 0 ? colon + 1 : r.IndexOf(label) + 1;
            if (idx < r.Count && r[idx].Length > 0) return r[idx];
        }
        return null;
    }

    public static string Clean(string s)
    {
        s = s.Replace("`", "").Replace(' ', ' ').Replace("\t", " ");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    /// <summary>"Rs. 8814586/-" → 8814586 ; "Rs.108.00 Lakhs" → 10800000 ; "Rs.88.14Lakhs" → 8814000.</summary>
    public static decimal? Money(string? s)
    {
        if (s is null) return null;
        var m = Regex.Match(s, @"(?:Rs\.?\s*)?(?<n>\d[\d,]*(?:\.\d+)?)\s*(?<u>lakhs?|lakh|crores?|cr\b)?", RegexOptions.IgnoreCase);
        // Prefer a figure written with Rs.
        var rs = Regex.Match(s, @"Rs\.?\s*(?<n>\d[\d,]*(?:\.\d+)?)\s*(?<u>lakhs?|lakh|crores?|cr\b)?", RegexOptions.IgnoreCase);
        if (rs.Success) m = rs;
        if (!m.Success) return null;
        if (!decimal.TryParse(m.Groups["n"].Value.Replace(",", "").TrimEnd('.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v)) return null;
        var u = m.Groups["u"].Value.ToLowerInvariant();
        if (u.StartsWith("lakh")) v *= 100000m;
        else if (u.StartsWith("cr")) v *= 10000000m;
        return v;
    }

    private static (decimal? qty, string? unit) QtyUnit(string s)
    {
        var m = Regex.Match(s, @"(?<n>\d[\d,]*(?:\.\d+)?)\s*(?<u>[A-Za-z\.]+)?");
        if (!m.Success) return (null, null);
        decimal.TryParse(m.Groups["n"].Value.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var q);
        return (q, m.Groups["u"].Success ? m.Groups["u"].Value : null);
    }

    private static DateTime? FirstDate(string s)
    {
        var m = Regex.Match(s, @"(\d{1,2})[\.\-/](\d{1,2})[\.\-/](\d{4})");
        return m.Success ? ParseDate(m.Value) : null;
    }

    private static DateTime? ParseDate(string s)
    {
        var m = Regex.Match(s, @"(\d{1,2})[\.\-/](\d{1,2})[\.\-/](\d{4})");
        if (!m.Success) return null;
        try { return new DateTime(int.Parse(m.Groups[3].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value)); }
        catch (ArgumentOutOfRangeException) { return null; }
    }

    [GeneratedRegex(@"NIT\.?\s*No\.?\s*(?<nit>\d+\s*/\s*\S+?)\s+(?:Date|Dt)[\.:]?\s*(?<date>\d{1,2}[\.\-/]\d{1,2}[\.\-/]\d{4})", RegexOptions.IgnoreCase)]
    private static partial Regex NitRegex();

    [GeneratedRegex(@"(?<circle>[A-Za-z]+)[,\s]+Circle\s*(?:No\.?)?\s*-?\s*\d+", RegexOptions.IgnoreCase)]
    private static partial Regex CircleRegex();

    [GeneratedRegex(@"in\s+(?<ward>[A-Za-z\s\.\-]+?ward(?:\s*(?:No\.?)?\s*-?\s*\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex WardRegex();
}
