using System.Globalization;
using System.Net;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.Playwright;
using web_robotics.Models;

namespace web_robotics.Services;

public static class ProjectReports
{
    private static readonly SemaphoreSlim PdfSlots = new(2);
    private static readonly string[] Headers = ["Dự án", "Lĩnh vực", "Năm", "Trạng thái", "Tiến độ", "Chủ nhiệm đề tài",
        "Thành viên nghiên cứu", "Lượt xem", "Hiển thị", "Ghim", "Lịch công khai (UTC+7)", "Cập nhật (UTC+7)"];
    private static readonly double[] Widths = [42, 26, 10, 22, 13, 27, 36, 14, 18, 11, 27, 24];

    private static IEnumerable<object?[]> Values(ProjectManagement model)
    {
        foreach (var p in model.Rows)
            yield return [p.Title, p.Category, p.Year, p.Status, p.Progress / 100m, p.LeadResearcher,
                p.ResearchTeam, p.ViewCount, ProjectWorkflow.Visibility(p), p.IsPinned ? "Có" : "Không",
                p.PublishUtc?.AddHours(7), model.Updates.TryGetValue(p.Id, out var date) ? date.AddHours(7) : null];
    }

    public static byte[] Excel(ProjectManagement model)
    {
        using var buffer = new MemoryStream();
        using (var file = SpreadsheetDocument.Create(buffer, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook))
        {
            var book = file.AddWorkbookPart();
            book.Workbook = new Workbook();
            var styles = book.AddNewPart<WorkbookStylesPart>();
            styles.Stylesheet = new Stylesheet(
                new Fonts(new Font(), new Font(new Bold(), new Color { Rgb = "FFFFFFFF" })),
                new Fills(new Fill(new PatternFill { PatternType = PatternValues.None }),
                    new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
                    new Fill(new PatternFill(new ForegroundColor { Rgb = "FF104A78" }) { PatternType = PatternValues.Solid })),
                new Borders(new Border()),
                new CellStyleFormats(new CellFormat()),
                new CellFormats(new CellFormat(),
                    new CellFormat(new Alignment { WrapText = true }) { ApplyAlignment = true },
                    new CellFormat { NumberFormatId = 9, ApplyNumberFormat = true },
                    new CellFormat { NumberFormatId = 22, ApplyNumberFormat = true },
                    new CellFormat { FontId = 1, FillId = 2, ApplyFont = true, ApplyFill = true }),
                new CellStyles(new CellStyle { Name = "Normal", FormatId = 0, BuiltinId = 0 }));
            var part = book.AddNewPart<WorksheetPart>();
            var rows = new SheetData();
            var columns = new Columns();
            for (uint i = 1; i <= Headers.Length; i++)
                columns.Append(new Column { Min = i, Max = i, Width = Widths[i - 1], CustomWidth = true });
            part.Worksheet = new Worksheet(
                new SheetViews(new SheetView(new Pane { VerticalSplit = 1, TopLeftCell = "A2",
                    ActivePane = PaneValues.BottomLeft, State = PaneStateValues.Frozen }) { WorkbookViewId = 0 }),
                columns, rows, new AutoFilter { Reference = $"A1:L{model.Rows.Count + 1}" });
            book.Workbook.Append(new Sheets(new Sheet { Name = "Dự án", SheetId = 1, Id = book.GetIdOfPart(part) }));
            rows.Append(new Row(Headers.Select(h => TextCell(h, 4))) { Height = 22, CustomHeight = true });
            foreach (var values in Values(model))
            {
                var row = new Row();
                foreach (var value in values)
                    row.Append(value switch {
                        null => new Cell(),
                        DateTime date => new Cell { CellValue = new CellValue(date.ToOADate()), StyleIndex = 3 },
                        decimal progress => new Cell { CellValue = new CellValue(progress), StyleIndex = 2 },
                        long or int => new Cell { CellValue = new CellValue(Convert.ToString(value, CultureInfo.InvariantCulture)!) },
                        _ => TextCell(value.ToString()!, 1)
                    });
                rows.Append(row);
            }
        }
        return buffer.ToArray();
    }

    // Inline strings also keep user-supplied project titles from being evaluated as formulas.
    private static Cell TextCell(string text, uint style) => new(new InlineString(new Text(text)))
        { DataType = CellValues.InlineString, StyleIndex = style };

    public static async Task<byte[]> Pdf(ProjectManagement model, IConfiguration configuration, CancellationToken ct)
    {
        var html = new StringBuilder("""
            <!doctype html><html lang="vi"><meta charset="utf-8">
            <style>
            body{font:10px Arial,sans-serif;color:#102c46} h1{font-size:22px;margin:0 0 5px}
            p{margin:0 0 16px;color:#38536a}table{width:100%;border-collapse:collapse;table-layout:fixed}
            th,td{padding:7px 5px;text-align:left;vertical-align:top;overflow-wrap:anywhere;white-space:pre-line}
            th{background:#104a78;color:white}td{border-bottom:1px solid #ccdae5;line-height:1.4}
            tr:nth-child(even){background:#f1f6fa}tr{break-inside:avoid}th:nth-child(1){width:14%}
            th:nth-child(3),th:nth-child(5),th:nth-child(8),th:nth-child(10){width:4%}
            </style><body><h1>Báo cáo dự án</h1>
            """);
        html.Append($"<p>{model.Total} dự án · {DateTime.UtcNow.AddHours(7):dd/MM/yyyy HH:mm} (UTC+7)</p><table><thead><tr>");
        foreach (var header in Headers) html.Append("<th>").Append(header).Append("</th>");
        html.Append("</tr></thead><tbody>");
        foreach (var values in Values(model))
        {
            html.Append("<tr>");
            foreach (var value in values)
            {
                var text = value switch {
                    DateTime date => date.ToString("dd/MM/yyyy HH:mm"),
                    decimal progress => progress.ToString("0%", CultureInfo.InvariantCulture),
                    _ => value?.ToString() ?? "—"
                };
                html.Append("<td>").Append(WebUtility.HtmlEncode(text)).Append("</td>");
            }
            html.Append("</tr>");
        }
        html.Append("</tbody></table></body></html>");
        await PdfSlots.WaitAsync(ct);
        try
        {
            using var playwright = await Playwright.CreateAsync();
            var channel = configuration["MagazinePdf:BrowserChannel"] ?? (OperatingSystem.IsWindows() ? "msedge" : null);
            await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = channel, Headless = true, Timeout = 15000 });
            var page = await browser.NewPageAsync(new() { JavaScriptEnabled = false });
            await page.SetContentAsync(html.ToString());
            ct.ThrowIfCancellationRequested();
            return await page.PdfAsync(new() {
                Format = "A4", Landscape = true, PrintBackground = true, DisplayHeaderFooter = true,
                HeaderTemplate = "<span></span>",
                FooterTemplate = "<div style='width:100%;text-align:center;font-size:9px'><span class='pageNumber'></span> / <span class='totalPages'></span></div>",
                Margin = new Margin { Top = "12mm", Left = "10mm", Right = "10mm", Bottom = "15mm" }
            });
        }
        finally { PdfSlots.Release(); }
    }
}
