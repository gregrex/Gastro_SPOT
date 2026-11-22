using System.Globalization;
using System.Text;
using GastroSpot.Shared.Models;

namespace GastroSpot.Web.Services;

/// <summary>Prosty, beznatywny generator tekstowego PDF dla raportu operacyjnego.</summary>
public static class PdfReportService
{
    public static byte[] BuildOrdersReport(IReadOnlyCollection<Order> orders)
    {
        var lines = new List<string>
        {
            "GASTRO-SPOT - Raport zamowien",
            $"Wygenerowano: {DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}",
            string.Empty,
            "ID | Klient | Status | Typ | Kwota | Data",
            new('-', 92)
        };
        lines.AddRange(orders.Select(o =>
            $"{o.Id} | {o.CustomerName} | {o.Status} | {o.Type} | {o.TotalAmount:F2} PLN | {o.OrderDate:yyyy-MM-dd HH:mm}"));

        return BuildTextDocument(lines);
    }

    private static byte[] BuildTextDocument(IReadOnlyList<string> lines)
    {
        var pages = lines.Chunk(48).ToArray();
        if (pages.Length == 0) pages = [Array.Empty<string>()];

        var objects = new List<string> { "<< /Type /Catalog /Pages 2 0 R >>", "", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>" };
        var pageNumbers = new List<int>();
        var nextObject = 4;
        foreach (var page in pages)
        {
            var content = BuildPageContent(page);
            var contentNumber = nextObject++;
            var pageNumber = nextObject++;
            pageNumbers.Add(pageNumber);
            objects.Add($"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}endstream");
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {contentNumber} 0 R >>");
        }
        objects[1] = $"<< /Type /Pages /Kids [{string.Join(' ', pageNumbers.Select(n => $"{n} 0 R"))}] /Count {pageNumbers.Count} >>";

        using var output = new MemoryStream();
        WriteAscii(output, "%PDF-1.4\n");
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            WriteAscii(output, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        var xref = output.Position;
        WriteAscii(output, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++) WriteAscii(output, $"{offsets[i]:D10} 00000 n \n");
        WriteAscii(output, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }

    private static string BuildPageContent(IEnumerable<string> lines)
    {
        var result = new StringBuilder("BT\n/F1 9 Tf\n50 790 Td\n");
        var first = true;
        foreach (var value in lines)
        {
            if (!first) result.Append("0 -15 Td\n");
            first = false;
            result.Append('(').Append(Escape(NormalizeAscii(value))).Append(") Tj\n");
        }
        return result.Append("ET\n").ToString();
    }

    private static string NormalizeAscii(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
            if (char.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark)
                result.Append(character <= 127 ? character : '?');
        return result.ToString();
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    private static void WriteAscii(Stream stream, string value) => stream.Write(Encoding.ASCII.GetBytes(value));
}
