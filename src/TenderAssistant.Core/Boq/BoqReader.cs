using System.Data;
using System.Globalization;
using System.Text;
using ExcelDataReader;
using TenderAssistant.Core.Models;

namespace TenderAssistant.Core.Boq;

/// <summary>
/// Reads a BOQ in the portal's 8-column layout (.xlsx or .xls):
/// A Estimate Quantity, B Item Detailed Specification, C Work Type, D Item Short Description,
/// E APSS/Morth Cl. Number, F Rate, G UOM, H Amount. Row 1 = headers. Columns after H are ignored.
/// An item row has a number in A and a number in H; reading stops at the first row without a quantity.
/// </summary>
public static class BoqReader
{
    static BoqReader() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static BoqData Read(string path)
    {
        using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = ExcelReaderFactory.CreateReader(stream);
        var ds = reader.AsDataSet(new ExcelDataSetConfiguration
        {
            ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = false }
        });
        if (ds.Tables.Count == 0) throw new InvalidDataException("The BOQ file has no sheets.");

        var table = ds.Tables[0];
        var data = new BoqData
        {
            SourceFile = path,
            SheetName = table.TableName,
            Headers = Enumerable.Range(0, Math.Min(8, table.Columns.Count))
                .Select(c => Cell(table, 0, c)).ToList()
        };
        if (ds.Tables.Count > 1)
            data.Warnings.Add($"The file has {ds.Tables.Count} sheets; only the first sheet \"{table.TableName}\" was read.");
        if (table.Columns.Count < 8)
            throw new InvalidDataException($"The BOQ sheet has only {table.Columns.Count} columns; the portal layout needs 8 (A to H).");
        if (!data.Headers[0].Contains("Quantity", StringComparison.OrdinalIgnoreCase) ||
            !data.Headers[7].Contains("Amount", StringComparison.OrdinalIgnoreCase))
            data.Warnings.Add("Row 1 does not look like the portal BOQ headers (A should be Estimate Quantity, H Amount). Please check the file.");

        int itemNo = 0;
        for (int r = 1; r < table.Rows.Count; r++)
        {
            var qty = Number(table, r, 0);
            var amount = Number(table, r, 7);
            if (qty is null)
            {
                // Total row typed or calculated in the file: compare with the sum of the items
                if (amount is decimal typedTotal && data.Items.Count > 0)
                {
                    var sum = data.Items.Sum(i => i.Amount);
                    if (Math.Abs(typedTotal - sum) >= 0.01m)
                        data.Warnings.Add($"Excel row {r + 1}: the total written in the file is {typedTotal:N2}, but the items add up to {sum:N2}. " +
                                          $"The portal will use the items total ({Math.Round(sum, 0, MidpointRounding.AwayFromZero):N0}).");
                }
                // A row without quantity: total row or end of items. Anything after it with a quantity is suspicious.
                for (int rr = r + 1; rr < table.Rows.Count; rr++)
                    if (Number(table, rr, 0) is not null)
                    { data.Warnings.Add($"Excel row {rr + 1} has a quantity after the end of the items (row {r + 1} is blank or a total). It was NOT read."); break; }
                break;
            }
            if (amount is null) { data.Warnings.Add($"Excel row {r + 1}: quantity found but no amount in column H."); continue; }

            var rate = Number(table, r, 5) ?? 0m;
            itemNo++;
            var item = new BoqItem(r + 1, itemNo, qty.Value, Cell(table, r, 1), Cell(table, r, 2), Cell(table, r, 3),
                Cell(table, r, 4), rate, Cell(table, r, 6).Trim(), amount.Value);
            data.Items.Add(item);

            var calc = qty.Value * rate;
            if (Math.Abs(calc - amount.Value) > Math.Max(1m, amount.Value * 0.005m))
                data.Warnings.Add($"Excel row {r + 1}: quantity × rate = {calc:N2} but amount = {amount:N2}.");
            if (string.IsNullOrWhiteSpace(item.Unit))
                data.Warnings.Add($"Excel row {r + 1}: unit (column G) is empty.");
        }
        if (data.Items.Count == 0) data.Warnings.Add("No BOQ items were found.");
        return data;
    }

    private static string Cell(DataTable t, int r, int c) =>
        c < t.Columns.Count && r < t.Rows.Count ? Convert.ToString(t.Rows[r][c], CultureInfo.InvariantCulture)?.Trim() ?? "" : "";

    private static decimal? Number(DataTable t, int r, int c)
    {
        if (c >= t.Columns.Count) return null;
        var v = t.Rows[r][c];
        switch (v)
        {
            case null or DBNull: return null;
            case double d: return (decimal)d;
            case int i: return i;
            case decimal m: return m;
            case string s when decimal.TryParse(s.Replace(",", "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var p): return p;
            default: return null;
        }
    }
}
