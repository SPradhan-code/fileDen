using Android.App;
using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Filee.Android.Services;

// Offline, stream-based conversions. Office PDF output is text-only, not a layout renderer.
public static class ConversionRegistry
{
    static string Ext(string name) => System.IO.Path.GetExtension(name).ToLowerInvariant();
    public static string[] Tools(string name) => Ext(name) switch {
        ".jpg" or ".jpeg" or ".png" or ".webp" => new[]{"JPG", "PNG", "WEBP", "PDF"},
        ".pdf" => new[]{"PNG ZIP", "JPG ZIP"},
        ".docx" or ".pptx" => new[]{"TXT", "TEXT PDF", "PDF"},
        ".doc" or ".ppt" => new[]{"PDF"},
        ".xlsx" => new[]{"CSV", "JSON", "PDF"},
        ".xls" => new[]{"PDF"},
        ".csv" => new[]{"JSON"},
        ".json" => new[]{"CSV"},
        ".txt" => new[]{"PDF", "ZIP"},
        ".zip" => new[]{"LIST TXT"},
        "" => new[]{"ZIP"},
        _ => new[]{"ZIP"}
    };
    public static bool IsLossy(string name, string tool) => tool is "JPG" or "WEBP" or "JPG ZIP";
    public static (string ext, string mime) Output(string tool) => tool switch {
        "JPG" => ("jpg", "image/jpeg"), "PNG" => ("png", "image/png"),
        "WEBP" => ("webp", "image/webp"), "PDF" or "TEXT PDF" => ("pdf", "application/pdf"),
        "TXT" or "LIST TXT" => ("txt", "text/plain"), "CSV" => ("csv", "text/csv"),
        "JSON" => ("json", "application/json"), _ => ("zip", "application/zip")
    };
    public static void Convert(
        Stream input, Stream output, string name, string tool, int quality, string cache,
        Activity? activity = null, bool excelSinglePageSheets = false,
        CancellationToken cancellationToken = default)
    {
        if (!Tools(name).Contains(tool)) throw new InvalidOperationException("Unsupported conversion");

        if (tool == "PDF" && LokOfficeConverter.IsOfficeDocument(name))
        {
            if (activity == null)
                throw new InvalidOperationException("Android activity is required for Office PDF conversion.");

            LokOfficeConverter.Convert(
                activity, input, output, name, cache,
                excelSinglePageSheets, cancellationToken);
            return;
        }
        if (tool == "ZIP") {
            using var zip = new ZipArchive(output, ZipArchiveMode.Create, true);
            using var entry = zip.CreateEntry(System.IO.Path.GetFileName(name)).Open();
            input.CopyTo(entry); return;
        }
        if (tool == "LIST TXT") {
            using var zip = new ZipArchive(input, ZipArchiveMode.Read, true);
            using var writer = new StreamWriter(output, Encoding.UTF8, leaveOpen:true);
            foreach (var entry in zip.Entries) writer.WriteLine(entry.FullName);
            return;
        }
        if (Ext(name) == ".pdf") { PdfImages(input, output, tool == "PNG ZIP", quality, cache); return; }
        if (Ext(name) is ".jpg" or ".jpeg" or ".png" or ".webp") {
            using var bitmap = BitmapFactory.DecodeStream(input) ?? throw new IOException("Cannot decode image");
            if (tool == "PDF") { ImagePdf(bitmap, output); return; }
            Bitmap.CompressFormat format = tool switch {
                "PNG" => Bitmap.CompressFormat.Png!,
                "WEBP" when OperatingSystem.IsAndroidVersionAtLeast(30) => Bitmap.CompressFormat.WebpLossy!,
#pragma warning disable CA1422
                "WEBP" => Bitmap.CompressFormat.Webp!,
#pragma warning restore CA1422
                _ => Bitmap.CompressFormat.Jpeg!
            };
            if (!bitmap.Compress(format, quality, output)) throw new IOException("Image encoding failed");
            return;
        }
        if (Ext(name) == ".docx" || Ext(name) == ".pptx") {
            string text = OfficeText(input, Ext(name) == ".pptx");
            if (tool == "TEXT PDF") TextPdf(text, output);
            else WriteText(output, text);
            return;
        }
        if (Ext(name) == ".xlsx") {
            var rows = SheetRows(input);
            if (tool == "CSV") WriteText(output, ToCsv(rows));
            else JsonSerializer.Serialize(output, rows, FileeJsonContext.Default.StringRows);
            return;
        }
        using var reader = new StreamReader(input, Encoding.UTF8, true, leaveOpen:true);
        string content = reader.ReadToEnd();
        if (tool == "PDF") TextPdf(content, output);
        else if (tool == "JSON") JsonSerializer.Serialize(output, ParseCsv(content), FileeJsonContext.Default.StringRows);
        else if (tool == "CSV") {
            var rows = JsonSerializer.Deserialize(content, FileeJsonContext.Default.StringRows) ?? throw new IOException("Expected JSON array of rows");
            WriteText(output, ToCsv(rows));
        }
    }
    static void WriteText(Stream output, string text) {
        using var w = new StreamWriter(output, new UTF8Encoding(false), leaveOpen:true); w.Write(text);
    }
    static void ImagePdf(Bitmap bitmap, Stream output) {
        using var pdf = new PdfDocument();
        var info = new PdfDocument.PageInfo.Builder(bitmap.Width, bitmap.Height, 1).Create();
        var page = pdf.StartPage(info) ?? throw new IOException("Cannot create PDF page");
        (page.Canvas ?? throw new IOException("Cannot access PDF canvas")).DrawBitmap(bitmap, 0, 0, null);
        pdf.FinishPage(page); pdf.WriteTo(output);
    }
    static void TextPdf(string text, Stream output) {
        using var pdf = new PdfDocument();
        using var paint = new Paint(PaintFlags.AntiAlias) { TextSize = 12f, Color = Color.Black };
        var lines = new List<string>();
        foreach (string paragraph in text.Replace("\r", "").Split('\n')) {
            string rest = paragraph;
            if (rest.Length == 0) { lines.Add(""); continue; }
            while (rest.Length > 0) {
                int n = Math.Max(1, (int)paint.BreakText(rest, true, 515f, null));
                if (n < rest.Length && char.IsHighSurrogate(rest[n-1])) n++;
                lines.Add(rest.Substring(0,n)); rest = rest.Substring(n);
            }
        }
        if (lines.Count == 0) lines.Add("");
        for (int i=0, pageNo=1; i<lines.Count; pageNo++) {
            var page = pdf.StartPage(new PdfDocument.PageInfo.Builder(595, 842, pageNo).Create()) ?? throw new IOException("Cannot create PDF page");
            for (int line=0; line<52 && i<lines.Count; line++, i++)
                (page.Canvas ?? throw new IOException("Cannot access PDF canvas")).DrawText(lines[i], 40, 45 + line*15, paint);
            pdf.FinishPage(page);
        }
        pdf.WriteTo(output);
    }
    static void PdfImages(Stream input, Stream output, bool png, int quality, string cache) {
        string path = System.IO.Path.Combine(cache, Guid.NewGuid().ToString("N") + ".pdf");
        try {
            using (var f = File.Create(path)) input.CopyTo(f);
            using var fd = ParcelFileDescriptor.Open(new Java.IO.File(path), ParcelFileMode.ReadOnly) ?? throw new IOException("Cannot open PDF");
            using var renderer = new PdfRenderer(fd);
            using var zip = new ZipArchive(output, ZipArchiveMode.Create, true);
            for (int i=0; i<renderer.PageCount; i++) {
                using var page = renderer.OpenPage(i) ?? throw new IOException("Cannot open PDF page");
                // Bound memory usage; render at up to 2x PDF point size.
                float scale = Math.Min(2f, 1800f / Math.Max(page.Width, page.Height));
                int w = Math.Max(1, (int)(page.Width*scale)), h = Math.Max(1, (int)(page.Height*scale));
                using var bitmap = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888!) ?? throw new IOException("Cannot allocate bitmap");
                bitmap.EraseColor(Color.White);
                page.Render(bitmap, null, null, PdfRenderMode.ForDisplay);
                using var entry = zip.CreateEntry($"page_{i+1:D4}.{(png ? "png" : "jpg")}").Open();
                if (!bitmap.Compress(png ? Bitmap.CompressFormat.Png! : Bitmap.CompressFormat.Jpeg!, quality, entry)) throw new IOException("Page encoding failed");
            }
        } finally { if (File.Exists(path)) File.Delete(path); }
    }
    static XDocument Xml(ZipArchive zip, string path) {
        var entry = zip.GetEntry(path) ?? throw new IOException("Missing document part: " + path);
        if (entry.Length > 32*1024*1024) throw new IOException("Document part too large");
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 32*1024*1024 });
        return XDocument.Load(reader);
    }
    static string OfficeText(Stream input, bool slides) {
        // ZIP requires seekable input; copy to a temporary seekable stream with a size limit.
        using var mem = Seekable(input);
        using var zip = new ZipArchive(mem, ZipArchiveMode.Read);
        var paths = slides ? zip.Entries.Where(e => System.Text.RegularExpressions.Regex.IsMatch(e.FullName, @"^ppt/slides/slide\d+\.xml$"))
            .OrderBy(e => int.Parse(System.Text.RegularExpressions.Regex.Match(e.FullName, @"\d+").Value)).Select(e => e.FullName).ToArray()
            : new[]{"word/document.xml"};
        var result = new StringBuilder();
        foreach (var path in paths) {
            var doc = Xml(zip, path);
            foreach (var p in doc.Descendants().Where(e => e.Name.LocalName == "p")) {
                result.AppendLine(string.Concat(p.Descendants().Where(e => e.Name.LocalName == "t").Select(e => e.Value)));
            }
            if (slides) result.AppendLine();
        }
        return result.ToString();
    }
    static MemoryStream Seekable(Stream input) {
        var mem = new MemoryStream(); byte[] buf = new byte[81920]; int n;
        while ((n = input.Read(buf,0,buf.Length)) > 0) {
            if (mem.Length + n > 128L*1024*1024) { mem.Dispose(); throw new IOException("Office file exceeds 128 MB limit"); }
            mem.Write(buf,0,n);
        }
        mem.Position = 0; return mem;
    }
    static List<List<string>> SheetRows(Stream input) {
        using var mem = Seekable(input); using var zip = new ZipArchive(mem, ZipArchiveMode.Read);
        var strings = zip.GetEntry("xl/sharedStrings.xml") == null ? new List<string>() :
            Xml(zip,"xl/sharedStrings.xml").Descendants().Where(e => e.Name.LocalName == "si")
                .Select(e => string.Concat(e.Descendants().Where(t => t.Name.LocalName == "t").Select(t => t.Value))).ToList();
        var sheet = Xml(zip,"xl/worksheets/sheet1.xml");
        var rows = new List<List<string>>();
        foreach (var row in sheet.Descendants().Where(e => e.Name.LocalName == "row")) {
            var cells = new List<string>();
            foreach (var cell in row.Elements().Where(e => e.Name.LocalName == "c")) {
                string addr = (string?)cell.Attribute("r") ?? ""; int col = 0;
                foreach (char c in addr.TakeWhile(char.IsLetter)) { col = col*26 + char.ToUpperInvariant(c)-'A'+1; if (col > 16384) throw new IOException("Invalid column"); }
                if (col == 0) col = cells.Count+1;
                while (cells.Count < col) cells.Add("");
                string val = cell.Elements().FirstOrDefault(e => e.Name.LocalName == "v")?.Value ?? "";
                string? type = (string?)cell.Attribute("t");
                if (type == "s" && int.TryParse(val, out int idx) && idx >= 0 && idx < strings.Count) val = strings[idx];
                if (type == "inlineStr") val = string.Concat(cell.Descendants().Where(e => e.Name.LocalName == "t").Select(e => e.Value));
                cells[col-1] = val;
            }
            rows.Add(cells);
        }
        return rows;
    }
    static string ToCsv(List<List<string>> rows) => string.Join("\r\n", rows.Select(row => string.Join(",", row.Select(s => "\"" + (s ?? "").Replace("\"", "\"\"") + "\""))));
    static List<List<string>> ParseCsv(string s) {
        var rows = new List<List<string>>(); var row = new List<string>(); var field = new StringBuilder(); bool quoted = false;
        for (int i=0; i<s.Length; i++) {
            char c=s[i];
            if (c=='"') { if (quoted && i+1<s.Length && s[i+1]=='"') { field.Append('"'); i++; } else quoted=!quoted; }
            else if (!quoted && c==',') { row.Add(field.ToString()); field.Clear(); }
            else if (!quoted && (c=='\r' || c=='\n')) { if (c=='\r' && i+1<s.Length && s[i+1]=='\n') i++; row.Add(field.ToString()); field.Clear(); rows.Add(row); row=new(); }
            else field.Append(c);
        }
        if (quoted) throw new IOException("Unclosed CSV quote");
        if (field.Length>0 || row.Count>0 || (s.Length>0 && s[^1]==',')) { row.Add(field.ToString()); rows.Add(row); }
        return rows;
    }
}

[System.Text.Json.Serialization.JsonSerializable(
    typeof(List<List<string>>),
    TypeInfoPropertyName = "StringRows")]
internal partial class FileeJsonContext
    : System.Text.Json.Serialization.JsonSerializerContext
{
}
