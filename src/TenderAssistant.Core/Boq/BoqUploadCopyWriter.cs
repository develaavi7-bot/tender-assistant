using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using TenderAssistant.Core.Models;
using TenderAssistant.Core.Rules;

namespace TenderAssistant.Core.Boq;

/// <summary>
/// Writes the BOQ copy that the portal accepts (runbook section 6, 15 Dec 2026):
/// only the 8 BOQ columns, values only, no total row, saved as .xls, and the characters
/// &lt; &gt; " ' ≥ written out in words. Quantities, rates, units and amounts are unchanged.
/// The same file is used for the Estimate of Building Materials upload.
/// </summary>
public static class BoqUploadCopyWriter
{
    public sealed record CleanedRow(int ExcelRow, string Before, string After);

    public static List<CleanedRow> Write(BoqData boq, TenderRules rules, string outputXlsPath)
    {
        var changes = new List<CleanedRow>();
        var wb = new HSSFWorkbook();
        var sheet = wb.CreateSheet(string.IsNullOrWhiteSpace(boq.SheetName) ? "BT" : boq.SheetName);

        var header = sheet.CreateRow(0);
        for (int c = 0; c < 8; c++)
            header.CreateCell(c).SetCellValue(c < boq.Headers.Count ? boq.Headers[c] : "");

        int r = 1;
        foreach (var item in boq.Items)
        {
            var row = sheet.CreateRow(r++);
            row.CreateCell(0, CellType.Numeric).SetCellValue((double)item.Quantity);
            row.CreateCell(1).SetCellValue(Clean(item.Description, item.ExcelRow, rules, changes));
            row.CreateCell(2).SetCellValue(Clean(item.WorkType, item.ExcelRow, rules, changes));
            row.CreateCell(3).SetCellValue(Clean(item.ShortDescription, item.ExcelRow, rules, changes));
            row.CreateCell(4).SetCellValue(Clean(item.ClauseNumber, item.ExcelRow, rules, changes));
            row.CreateCell(5, CellType.Numeric).SetCellValue((double)item.Rate);
            row.CreateCell(6).SetCellValue(Clean(item.Unit, item.ExcelRow, rules, changes));
            row.CreateCell(7, CellType.Numeric).SetCellValue((double)item.Amount);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputXlsPath))!);
        using var fs = new FileStream(outputXlsPath, FileMode.Create, FileAccess.Write);
        wb.Write(fs);
        return changes;
    }

    private static string Clean(string text, int excelRow, TenderRules rules, List<CleanedRow> changes)
    {
        if (!rules.NeedsPortalCleaning(text)) return text;
        var cleaned = rules.PortalSafe(text);
        changes.Add(new CleanedRow(excelRow, text, cleaned));
        return cleaned;
    }
}
