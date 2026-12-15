using System.Text.Json;
using System.Text.Json.Serialization;

namespace TenderAssistant.Core.Rules;

/// <summary>All office rules, loaded from rules.json so they can be changed without rebuilding the app.</summary>
public sealed class RuleSet
{
    public string Version { get; set; } = "";
    public Dictionary<string, ClassTable> ClassTables { get; set; } = new();
    public EmdRules Emd { get; set; } = new();
    public FormulaRules Formulas { get; set; } = new();
    public GeographyRules Geography { get; set; } = new();
    public List<KeywordRule> SubWorkRules { get; set; } = new();
    public string SubWorkDefault { get; set; } = "Civil works";
    public List<KeywordRule> NameOfProjectGO94Rules { get; set; } = new();
    public string NameOfProjectGO66 { get; set; } = "Civil works";
    public string NameOfProjectDefault { get; set; } = "Civil works";
    public List<MinQtyGroupRule> MinQuantityGroups { get; set; } = new();
    public Dictionary<string, List<string>> UnitSynonyms { get; set; } = new();
    public List<TextReplacement> PortalTextReplacements { get; set; } = new();
    public LimitRules Limits { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static RuleSet Load(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<RuleSet>(json, JsonOptions)
               ?? throw new InvalidDataException($"Rules file could not be read: {path}");
    }

    /// <summary>Loads rules.json from beside the program (the copy shipped with the app).</summary>
    public static RuleSet LoadDefault()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Rules", "rules.json");
        return Load(path);
    }

    /// <summary>Returns the standard unit name (cum, sqm, kg …) or the lower-cased original.</summary>
    public string NormaliseUnit(string? unit)
    {
        var u = (unit ?? "").Trim().ToLowerInvariant().TrimEnd('.');
        foreach (var (std, list) in UnitSynonyms)
            if (list.Any(s => s.TrimEnd('.') == u)) return std;
        return u;
    }
}

public sealed class ClassTable
{
    public string PortalText { get; set; } = "";
    public List<ClassBand> Bands { get; set; } = new();
}

public sealed class ClassBand
{
    public decimal? UpToRupees { get; set; }
    public string Class { get; set; } = "";
}

public sealed class EmdRules
{
    public decimal Percent { get; set; } = 1m;
    public string ExemptionKeyword { get; set; } = "reserved";
    public decimal ExemptionMaxEcvRupees { get; set; } = 10000000m;
    public string PayableTo { get; set; } = "Commissioner MMC";
}

public sealed class FormulaRules
{
    public decimal SolvencyMonths { get; set; } = 3m;
    public decimal SimilarWorksFactor { get; set; } = 0.5m;
    public decimal MinQuantityFactor { get; set; } = 0.5m;
    public decimal MinQuantityThresholdPercentOfEcv { get; set; } = 10m;
}

public sealed class GeographyRules
{
    public string State { get; set; } = "";
    public string District { get; set; } = "";
    public List<string> MandalDropdown { get; set; } = new();
    public string DefaultMandal { get; set; } = "Uppal";
    public List<string> AssemblyUppalCircles { get; set; } = new();
    public string Assembly { get; set; } = "Uppal";
    public string ParliamentOthers { get; set; } = "Malkajgiri";
}

public sealed class KeywordRule
{
    public List<string> Any { get; set; } = new();
    public string Value { get; set; } = "";
}

public sealed class MinQtyGroupRule
{
    public string Name { get; set; } = "";
    public string PortalItemName { get; set; } = "";
    public List<string> AnyWords { get; set; } = new();
    public List<string> ExcludeWords { get; set; } = new();
    public List<string> Units { get; set; } = new();
    public bool UsesGrade { get; set; }
    public int DefaultMinGrade { get; set; } = 20;
    public bool SqmToCumByThickness { get; set; }
}

public sealed class TextReplacement
{
    public string Find { get; set; } = "";
    public string Replace { get; set; } = "";
}

public sealed class LimitRules
{
    public int VendorDocumentRowMaxChars { get; set; } = 400;
    public int EligibilityGoTextMaxChars { get; set; } = 40;
    public int UploadFileNameMaxChars { get; set; } = 70;
}
