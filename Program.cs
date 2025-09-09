using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Newtonsoft.Json;
using UglyToad.PdfPig;

// ✅ TocEntry model inline so you don't need extra file
public class TocEntry
{
    public string DocTitle { get; set; } = "USB Power Delivery Specification Rev X";
    public string SectionId { get; set; } = "";
    public string Title { get; set; } = "";
    public int Page { get; set; }
    public int Level { get; set; }
    public string? ParentId { get; set; }
    public string FullPath { get; set; } = "";
    public List<string> Tags { get; set; } = new();
}

class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: dotnet run <input.pdf|input.txt> [output.jsonl]");
            return;
        }

        string inputPath = args[0];
        string outputPath = args.Length > 1 ? args[1] : "usb_pd_spec.jsonl";

        List<TocEntry> entries;

        if (inputPath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            entries = ExtractTocFromText(inputPath);
        else
            entries = ExtractToc(inputPath);

        using (var writer = new StreamWriter(outputPath))
        {
            foreach (var entry in entries)
            {
                writer.WriteLine(JsonConvert.SerializeObject(entry));
            }
        }

        Console.WriteLine($"✅ Extracted {entries.Count} TOC entries → {outputPath}");
    }

    // 🔎 Extract ToC from PDF
    static List<TocEntry> ExtractToc(string pdfPath)
    {
        var tocEntries = new List<TocEntry>();

        // Regex supports dotted leaders (...) or spaces before page number
        var regex = new Regex(@"^(\d+(?:\.\d+)*)(?:\s+)(.+?)(?:\.{2,}|\s+)(\d+)$");

        using var pdf = PdfDocument.Open(pdfPath);
        int maxPages = Math.Min(15, pdf.NumberOfPages); // check first 15 pages
        for (int i = 1; i <= maxPages; i++)
        {
            var page = pdf.GetPage(i);
            var lines = page.Text.Split('\n');

            foreach (var line in lines)
            {
                var match = regex.Match(line.Trim());
                if (match.Success)
                {
                    var sectionId = match.Groups[1].Value;
                    var title = match.Groups[2].Value.Trim();
                    var pageNum = int.Parse(match.Groups[3].Value);

                    tocEntries.Add(new TocEntry
                    {
                        SectionId = sectionId,
                        Title = title,
                        Page = pageNum,
                        Level = sectionId.Split('.').Length,
                        ParentId = sectionId.Contains('.')
                                   ? sectionId.Substring(0, sectionId.LastIndexOf('.'))
                                   : null,
                        FullPath = $"{sectionId} {title}"
                    });
                }
            }
        }

        return tocEntries;
    }

    // 🔎 Extract ToC from plain text (for dummy testing)
    static List<TocEntry> ExtractTocFromText(string txtPath)
    {
        var tocEntries = new List<TocEntry>();
        var regex = new Regex(@"^(\d+(?:\.\d+)*)(?:\s+)(.+?)(?:\.{2,}|\s+)(\d+)$");

        foreach (var line in File.ReadAllLines(txtPath))
        {
            var match = regex.Match(line.Trim());
            if (match.Success)
            {
                var sectionId = match.Groups[1].Value;
                var title = match.Groups[2].Value.Trim();
                var pageNum = int.Parse(match.Groups[3].Value);

                tocEntries.Add(new TocEntry
                {
                    SectionId = sectionId,
                    Title = title,
                    Page = pageNum,
                    Level = sectionId.Split('.').Length,
                    ParentId = sectionId.Contains('.')
                               ? sectionId.Substring(0, sectionId.LastIndexOf('.'))
                               : null,
                    FullPath = $"{sectionId} {title}"
                });
            }
        }

        return tocEntries;
    }
}
