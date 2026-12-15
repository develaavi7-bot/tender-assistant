using TenderAssistant.Core.Boq;
using TenderAssistant.Core.Checks;
using TenderAssistant.Core.Documents;
using TenderAssistant.Core.Models;
using TenderAssistant.Core.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TenderAssistant.Tests;

/// <summary>
/// Tests against the user's real tenders (NIT 27-189/190/191). The files live in the folder
/// "samples" at the repository root (or the folder named by TA_SAMPLES). If the folder is
/// missing the tests report that and pass without checking – see the test report.
/// </summary>
public class SampleTenderTests
{
    private readonly ITestOutputHelper _out;
    private static readonly TenderRules R = new(RuleSet.LoadDefault());
    public SampleTenderTests(ITestOutputHelper output) => _out = output;

    public static IEnumerable<object[]> Cases() => new[]
    {
        //            nit   items  boqEcv    docEcv    emdDoc  period circle      tsNo                              sanction
        new object[] { "189", 76, 8814586m, 8814586m, 88145m, 6, "Ghatkesar", "142/SE(M)/UZ/MMC/2026-27", 10800000m },
        new object[] { "190", 63, 7524548m, 7524548m, 75245m, 6, "Boduppal",  "143/SE(M)/UZ/MMC/2026-27", 9400000m },
        // 27-191: items add up to 58,05,003; the file's typed total row says 58,05,003.83 and the document says 58,05,004 (Re.1 apart)
        new object[] { "191", 56, 5805003m, 5805004m, 58050m, 6, "Uppal",     "144/SE(M)/UZ/MMC/2026-27", 7400000m },
    };

    private static string? SampleDir()
    {
        var env = Environment.GetEnvironmentVariable("TA_SAMPLES");
        if (!string.IsNullOrEmpty(env) && Directory.Exists(env)) return env;
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var s = Path.Combine(dir.FullName, "samples");
            if (Directory.Exists(s)) return s;
            dir = dir.Parent;
        }
        return null;
    }

    private static string Find(string dir, string pattern) =>
        Directory.GetFiles(dir, pattern).Single();

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReadsAndChecksTender(string nit, int items, decimal boqEcv, decimal ecv, decimal emdDoc, int period, string circle, string tsNo, decimal sanction)
    {
        var dir = SampleDir();
        if (dir is null) { _out.WriteLine("SKIPPED: no samples folder."); return; }

        var boq = BoqReader.Read(Find(dir, $"*27-{nit}_BOQ.xlsx"));
        Assert.Equal(items, boq.Items.Count);
        Assert.Equal(boqEcv, boq.Ecv);

        var doc = TenderDocReader.Read(Find(dir, $"*27-{nit}.docx"));
        foreach (var w in doc.Warnings) _out.WriteLine("doc warning: " + w);
        Assert.Equal($"27/SE(M)/UZ/MMC/{nit}/2026-27", doc.Nit);
        Assert.Equal(new DateTime(2026, 12, 10), doc.NitDate);
        Assert.StartsWith("Development of sports infrastructure", doc.NameOfWork);
        Assert.EndsWith("Uppal Zone, MMC for the year 2026-27", doc.NameOfWork);
        Assert.Equal(circle, doc.Circle);
        Assert.Equal(ecv, doc.Ecv);
        Assert.Equal(emdDoc, doc.Emd);
        Assert.Equal(period, doc.PeriodMonths);
        Assert.Equal(tsNo, doc.TsNumber);
        Assert.Equal(new DateTime(2026, 12, 10), doc.TsDate);
        Assert.Equal(sanction, doc.AsAmount);
        Assert.Equal(sanction, doc.EstimateAmount);
        Assert.Equal("Commissioner, MMC", doc.AsAuthority);
        Assert.True(doc.HasSimilarWorksCondition);
        Assert.True(doc.HasMinQuantityCondition);
        Assert.Equal(19, doc.Checklist.Count);
        Assert.True(doc.Checklist[0].Mandatory);
        Assert.False(doc.Checklist[1].Mandatory);

        var minQty = MinQuantityProposer.Propose(boq, R, doc.ConcreteGradeAsked is { } g ? int.Parse(g) : null);
        foreach (var i in minQty.DocumentItems)
            _out.WriteLine($"proposed: {i.Name} {i.DocumentQty:0.##} {i.DocumentUnit} {i.PercentOfEcv:0.0}% selected={i.Selected} rows={string.Join(",", i.Rows.Select(r => r.ExcelRow))}");

        var input = new UserInputs
        {
            Go = GoType.GO94,
            BidStart = new DateTime(2026, 12, 11, 10, 0, 0),
            BidClosing = new DateTime(2026, 12, 18, 15, 0, 0),
            AsReferenceNumber = "TEST",
        };
        var results = DocumentCheck.Run(doc, boq, input, R, minQty);
        foreach (var c in results) _out.WriteLine($"{c.Status,-9} {c.Item} | expected {c.Expected} | document {c.InDocument} {c.Note}");
        Assert.DoesNotContain(results, c => c.Status is CheckStatus.Mismatch or CheckStatus.Missing);
    }

    /// <summary>Every sample pair in the folder (NIT.docx + NIT_BOQ.xlsx/.xls), including ones added later.</summary>
    public static IEnumerable<object[]> AllSamples()
    {
        var dir = SampleDir();
        if (dir is null) yield break;
        foreach (var docx in Directory.GetFiles(dir, "*.docx").OrderBy(f => f))
        {
            var stem = Path.GetFileNameWithoutExtension(docx);
            var boq = Directory.GetFiles(dir, stem + "_BOQ.xls*").FirstOrDefault();
            if (boq != null) yield return new object[] { stem };
        }
    }

    /// <summary>
    /// Each sample was approved by the user before it was added, so the app must read it
    /// and find no mismatch. G.O. is taken from the document: minimum quantities present = G.O.94.
    /// </summary>
    [Theory]
    [MemberData(nameof(AllSamples))]
    public void EveryApprovedSamplePassesDocumentCheck(string stem)
    {
        var dir = SampleDir()!;
        var boq = BoqReader.Read(Directory.GetFiles(dir, stem + "_BOQ.xls*").First());
        var doc = TenderDocReader.Read(Path.Combine(dir, stem + ".docx"));
        var go = doc.HasMinQuantityCondition ? GoType.GO94 : GoType.GO66;
        var minQty = go == GoType.GO94
            ? MinQuantityProposer.Propose(boq, R, doc.ConcreteGradeAsked is { } g ? int.Parse(g) : null) : null;
        var input = new UserInputs
        {
            Go = go,
            BidStart = (doc.TsDate ?? doc.NitDate ?? DateTime.Today).AddDays(1).AddHours(10),
            BidClosing = (doc.TsDate ?? doc.NitDate ?? DateTime.Today).AddDays(8).AddHours(15),
            AsReferenceNumber = "TEST",
        };
        var results = DocumentCheck.Run(doc, boq, input, R, minQty);
        _out.WriteLine($"{stem}: {go}, {boq.Items.Count} items, ECV {boq.Ecv:N0}");
        foreach (var c in results) _out.WriteLine($"{c.Status,-9} {c.Item} | expected {c.Expected} | document {c.InDocument} {c.Note}");
        Assert.DoesNotContain(results, c => c.Status is CheckStatus.Mismatch or CheckStatus.Missing);
    }

    [Theory]
    [InlineData("189", new[] { 4, 30, 41, 44, 62, 70, 72, 76 })]
    public void UploadCopyCleansPortalCharacters(string nit, int[] rowsWithQuotes)
    {
        var dir = SampleDir();
        if (dir is null) { _out.WriteLine("SKIPPED: no samples folder."); return; }
        var boq = BoqReader.Read(Find(dir, $"*27-{nit}_BOQ.xlsx"));
        var outPath = Path.Combine(Path.GetTempPath(), $"27-{nit}_upload.xls");
        var changes = BoqUploadCopyWriter.Write(boq, R, outPath);
        foreach (var c in changes) _out.WriteLine($"row {c.ExcelRow}: ...{c.After[..Math.Min(80, c.After.Length)]}");
        Assert.Superset(rowsWithQuotes.ToHashSet(), changes.Select(c => c.ExcelRow).ToHashSet());

        var back = BoqReader.Read(outPath);
        Assert.Equal(boq.Items.Count, back.Items.Count);
        Assert.Equal(boq.Total, back.Total);
        Assert.DoesNotContain(back.Items, i => R.NeedsPortalCleaning(i.Description));
    }
}
