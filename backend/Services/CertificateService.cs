using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ServiceApi.Models;
using ZXing;
using ZXing.Common;
using ZXing.SkiaSharp;

namespace ServiceApi.Services;

public class CertificateService
{
    public byte[] GenerateExcel(EmployeeRecord record)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("EmployeeExport");

        ws.Cell("A1").Value = "Name";
        ws.Cell("B1").Value = "DOB";
        ws.Cell("C1").Value = "Email";
        ws.Cell("D1").Value = "Address";
        ws.Cell("E1").Value = "Salary";
        ws.Cell("F1").Value = "Barcode";
        ws.Range("A1:F1").Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.LightGray);

        ws.Cell("A2").Value = record.EmployeeName;
        ws.Cell("B2").Value = record.Dob.ToString("yyyy-MM-dd");
        ws.Cell("C2").Value = record.Email;
        ws.Cell("D2").Value = record.Address;
        ws.Cell("E2").Value = record.Salary?.ToString("0.00") ?? "N/A";

        using var barcodeStream = new MemoryStream(GenerateBarcode(record.CertificateCode));
        ws.AddPicture(barcodeStream)
            .MoveTo(ws.Cell("F2"))
            .WithSize(220, 60);

        ws.Columns("A:F").AdjustToContents();
        ws.Row(2).Height = 50;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] GeneratePdf(EmployeeRecord record)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.EnableDebugging = true;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.PageColor(Colors.White);
                page.Margin(28);

                page.Header().Column(column =>
                {
                    column.Item().AlignCenter().Width(100).Height(100).Image(GenerateLogo()).FitArea();
                    column.Item().PaddingTop(8).AlignCenter().Text("Employee Certificate").Bold().FontSize(20);
                });

                page.Content().PaddingTop(24).Column(column =>
                {
                    column.Spacing(14);
                    column.Item().Element(InfoRowStyle).Text($"Name: {record.EmployeeName}").FontSize(14);
                    column.Item().Element(InfoRowStyle).Text($"Dob: {record.Dob:yyyy-MM-dd}").FontSize(14);
                    column.Item().Element(InfoRowStyle).Text($"email: {record.Email}").FontSize(14);
                    column.Item().Element(InfoRowStyle).Text($"Salary: {(record.Salary?.ToString("0.00") ?? "N/A")}").FontSize(14);
                });

                page.Footer().Column(column =>
                {
                    column.Item().PaddingBottom(8).AlignCenter().Text(record.CertificateCode).FontSize(10).FontColor(Colors.Grey.Darken1);
                    column.Item().AlignCenter().Width(280).Image(GenerateBarcode(record.CertificateCode)).FitWidth();
                });
            });
        }).GeneratePdf();
    }

    private static IContainer InfoRowStyle(IContainer container) =>
        container.Border(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(8).PaddingHorizontal(12);

    private static byte[] GenerateBarcode(string text)
    {
        var writer = new BarcodeWriter<SkiaSharp.SKBitmap>
        {
            Format = BarcodeFormat.CODE_128,
            Options = new EncodingOptions
            {
                Height = 60,
                Width = 320,
                Margin = 2
            },
            Renderer = new ZXing.SkiaSharp.Rendering.SKBitmapRenderer()
        };

        using var bitmap = writer.Write(text);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] GenerateLogo()
    {
        using var surface = SkiaSharp.SKSurface.Create(new SkiaSharp.SKImageInfo(220, 220));
        var canvas = surface.Canvas;
        canvas.Clear(SkiaSharp.SKColors.White);

        using var bluePaint = new SkiaSharp.SKPaint
        {
            Color = new SkiaSharp.SKColor(0, 87, 183),
            IsAntialias = true,
            Style = SkiaSharp.SKPaintStyle.Fill
        };
        canvas.DrawRoundRect(new SkiaSharp.SKRoundRect(new SkiaSharp.SKRect(10, 10, 210, 210), 24, 24), bluePaint);

        using var textPaint = new SkiaSharp.SKPaint
        {
            Color = SkiaSharp.SKColors.White,
            IsAntialias = true,
            TextAlign = SkiaSharp.SKTextAlign.Center,
            TextSize = 78,
            FakeBoldText = true
        };
        canvas.DrawText("PMP", 110, 130, textPaint);

        using var subtitlePaint = new SkiaSharp.SKPaint
        {
            Color = new SkiaSharp.SKColor(214, 231, 255),
            IsAntialias = true,
            TextAlign = SkiaSharp.SKTextAlign.Center,
            TextSize = 20
        };
        canvas.DrawText("CERTIFIED", 110, 170, subtitlePaint);

        using var image = surface.Snapshot();
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}