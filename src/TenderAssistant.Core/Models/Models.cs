namespace TenderAssistant.Core.Models;

public enum GoType { GO66, GO94 }

/// <summary>One BOQ row as read from the Excel file.</summary>
public sealed record BoqItem(
    int ExcelRow,
    int ItemNo,
    decimal Quantity,
    string Description,
    string WorkType,
    string ShortDescription,
    string ClauseNumber,
    decimal Rate,
    string Unit,
    decimal Amount);

public sealed class BoqData
{
    public string SourceFile { get; init; } = "";
    public string SheetName { get; init; } = "";
    public List<string> Headers { get; init; } = new();
    public List<BoqItem> Items { get; } = new();
    public List<string> Warnings { get; } = new();
    public decimal Total => Items.Sum(i => i.Amount);
    /// <summary>ECV as the portal shows it: BOQ total rounded to whole rupees.</summary>
    public decimal Ecv => Math.Round(Total, 0, MidpointRounding.AwayFromZero);
}

/// <summary>A minimum-quantity line as written in the tender document.</summary>
public sealed record DocMinQtyItem(string Label, string Description, decimal? EstimateQty, decimal? RequiredQty, string Unit);

/// <summary>A row of the "Checklist to accompany the tender" (vendor documents on the portal).</summary>
public sealed record ChecklistRow(int SlNo, string Text, bool Mandatory);

/// <summary>Everything the app could read from the tender document. Null = not found.</summary>
public sealed class TenderDocData
{
    public string SourceFile { get; set; } = "";
    public string? Nit { get; set; }
    public DateTime? NitDate { get; set; }
    public string? NameOfWork { get; set; }
    public string? Circle { get; set; }
    public string? Ward { get; set; }
    public decimal? EstimateAmount { get; set; }
    public decimal? AsAmount { get; set; }
    public string? AsAuthority { get; set; }
    public DateTime? AsDate { get; set; }
    public string? TsNumber { get; set; }
    public DateTime? TsDate { get; set; }
    public decimal? Ecv { get; set; }
    public decimal? Emd { get; set; }
    /// <summary>The NIT says EMD is exempted (reserved works).</summary>
    public bool EmdExemptedInDocument { get; set; }
    public int? PeriodMonths { get; set; }
    public decimal? SimilarWorksAmount { get; set; }
    public decimal? SolvencyAmount { get; set; }
    public decimal? BidCapacityAmount { get; set; }
    public bool HasSimilarWorksCondition { get; set; }
    public bool HasMinQuantityCondition { get; set; }
    public string? ConcreteGradeAsked { get; set; }
    public List<DocMinQtyItem> MinQuantities { get; } = new();
    public List<ChecklistRow> Checklist { get; } = new();
    public List<string> Warnings { get; } = new();
}

/// <summary>Details the user types on the first screen (not in the two files).</summary>
public sealed class UserInputs
{
    public GoType Go { get; set; }
    public DateTime? BidStart { get; set; }
    public DateTime? BidClosing { get; set; }
    public string? AsReferenceNumber { get; set; }
    // Filled only when the document does not contain them:
    public string? TsNumber { get; set; }
    public DateTime? TsDate { get; set; }
    public decimal? TsAmount { get; set; }
    public string? AsAuthority { get; set; }
    public DateTime? AsDate { get; set; }
    public decimal? AsAmount { get; set; }
}

public enum CheckStatus { Match, Mismatch, Missing, Info }

public sealed record CheckResult(string Item, string Expected, string InDocument, CheckStatus Status, string Note = "");
