using System.Xml.Linq;
using System.Text.RegularExpressions;
using System.Linq;
using System.IO;
using System.IO.Compression;
using Android.App;
using Android.Runtime;

namespace Filee.Android.Services;

/// <summary>
/// Offline Office document renderer backed by the bundled LibreOfficeKit runtime.
/// Calls are serialized because the embedded LibreOfficeKit instance is process-wide.
/// </summary>
internal static class LokOfficeConverter
{
    private const string BridgeClass = "org/fileden/lok/LokBridge";

    private const string OriginalPaginationOptions =
        "{\"UseLosslessCompression\":{\"type\":\"boolean\",\"value\":\"false\"},\"Quality\":{\"type\":\"long\",\"value\":\"75\"},\"ReduceImageResolution\":{\"type\":\"boolean\",\"value\":\"true\"},\"MaxImageResolution\":{\"type\":\"long\",\"value\":\"150\"}}";

    private const string SinglePageSheetsOptions =
        "{\"UseLosslessCompression\":{\"type\":\"boolean\",\"value\":\"false\"},\"Quality\":{\"type\":\"long\",\"value\":\"75\"},\"ReduceImageResolution\":{\"type\":\"boolean\",\"value\":\"true\"},\"MaxImageResolution\":{\"type\":\"long\",\"value\":\"150\"},\"SinglePageSheets\":{\"type\":\"boolean\",\"value\":\"true\"}}";

    private static readonly object NativeGate = new();

    internal static bool IsOfficeDocument(string name) =>
        Path.GetExtension(name).ToLowerInvariant() is
            ".doc" or ".docx" or ".ppt" or ".pptx" or ".xls" or ".xlsx";

    internal static bool IsExcelDocument(string name) =>
        Path.GetExtension(name).ToLowerInvariant() is ".xls" or ".xlsx";

    internal static void Convert(
        Activity activity,
        Stream input,
        Stream output,
        string name,
        string cache,
        bool excelSinglePageSheets,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        string extension = Path.GetExtension(name).ToLowerInvariant();
        if (!IsOfficeDocument(name))
            throw new InvalidOperationException("Unsupported Office document: " + extension);

        cancellationToken.ThrowIfCancellationRequested();

        string workDirectory = Path.Combine(
            cache, "lok_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDirectory);

        string inputPath = Path.Combine(workDirectory, "input" + extension);
        string outputPath = Path.Combine(workDirectory, "output.pdf");

        try
        {
            using (var stagedInput = File.Create(inputPath))
                CopyWithCancellation(input, stagedInput, cancellationToken);

            ValidateOfficeHeader(inputPath, extension);
            cancellationToken.ThrowIfCancellationRequested();

            string result;
            lock (NativeGate)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string init = CallBridgeInitialize(activity);
                if (!init.StartsWith("OK:", StringComparison.Ordinal))
                    throw new IOException("LibreOfficeKit initialization failed: " + init);

                string options = excelSinglePageSheets && IsExcelDocument(name)
                    ? SinglePageSheetsOptions
                    : OriginalPaginationOptions;

                if (extension == ".xls")
                {
                    string normalizedXlsxPath =
                        Path.Combine(workDirectory, "normalized-input.xlsx");

                    result = CallBridgeConvert(inputPath, normalizedXlsxPath, "xlsx", "");

                    if (!result.StartsWith("OK:", StringComparison.Ordinal))
                        throw new IOException("XLS to XLSX preparation failed: " + result);

                    if (!File.Exists(normalizedXlsxPath) ||
                        new FileInfo(normalizedXlsxPath).Length == 0)
                        throw new IOException("Intermediate XLSX file is missing.");

                    NormalizeOversizedExcelMerges(normalizedXlsxPath);
                    cancellationToken.ThrowIfCancellationRequested();

                    result = CallBridgeConvert(normalizedXlsxPath, outputPath, "pdf", options);
                }
                else
                {
                    if (extension == ".xlsx")
                        NormalizeOversizedExcelMerges(inputPath);

                    result = CallBridgeConvert(inputPath, outputPath, "pdf", options);
                }
            }

            if (!result.StartsWith("OK:", StringComparison.Ordinal))
                throw new IOException("Office-to-PDF conversion failed: " + result);

            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(outputPath) || new FileInfo(outputPath).Length < 5)
                throw new IOException("LibreOfficeKit did not create a valid PDF.");

            using (var pdf = File.OpenRead(outputPath))
            {
                Span<byte> header = stackalloc byte[5];
                int read = pdf.Read(header);
                if (read != 5 || !header.SequenceEqual("%PDF-"u8))
                    throw new IOException("LibreOfficeKit output is not a valid PDF file.");

                pdf.Position = 0;
                CopyWithCancellation(pdf, output, cancellationToken);
                output.Flush();
            }
        }
        finally
        {
            try
            {
                if (Directory.Exists(workDirectory))
                    Directory.Delete(workDirectory, recursive: true);
            }
            catch
            {
                // Best-effort cleanup; the OS also clears app cache when needed.
            }
        }
    }

    private static void ValidateOfficeHeader(string path, string extension)
    {
        Span<byte> header = stackalloc byte[8];
        using var stream = File.OpenRead(path);
        int read = stream.Read(header);

        if (extension is ".docx" or ".pptx" or ".xlsx")
        {
            if (read < 4 || header[0] != 0x50 || header[1] != 0x4B ||
                header[2] != 0x03 || header[3] != 0x04)
                throw new IOException($"Invalid {extension} file: expected an OOXML ZIP header.");
        }
        else
        {
            if (read < 8 || header[0] != 0xD0 || header[1] != 0xCF ||
                header[2] != 0x11 || header[3] != 0xE0 ||
                header[4] != 0xA1 || header[5] != 0xB1 ||
                header[6] != 0x1A || header[7] != 0xE1)
                throw new IOException($"Invalid {extension} file: expected an OLE2 document header.");
        }
    }

    private static void CopyWithCancellation(
        Stream input, Stream output, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[81920];
        int count;
        while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            output.Write(buffer, 0, count);
        }
    }

    private static string CallBridgeInitialize(Activity activity)
    {
        IntPtr cls = JNIEnv.FindClass(BridgeClass);
        if (cls == IntPtr.Zero)
            throw new IOException("Cannot locate the LibreOfficeKit Java bridge.");

        try
        {
            IntPtr method = JNIEnv.GetStaticMethodID(
                cls, "initialize", "(Landroid/app/Activity;)Ljava/lang/String;");
            IntPtr result = JNIEnv.CallStaticObjectMethod(
                cls, method, new JValue(activity));
            return JNIEnv.GetString(
                result, JniHandleOwnership.TransferLocalRef) ?? "ERR:null return";
        }
        finally
        {
            JNIEnv.DeleteGlobalRef(cls);
        }
    }

    private static string CallBridgeConvert(
        string inputPath, string outputPath, string format, string filterOptions)
    {
        IntPtr cls = JNIEnv.FindClass(BridgeClass);
        if (cls == IntPtr.Zero)
            throw new IOException("Cannot locate the LibreOfficeKit Java bridge.");

        IntPtr input = IntPtr.Zero;
        IntPtr output = IntPtr.Zero;
        IntPtr fmt = IntPtr.Zero;
        IntPtr options = IntPtr.Zero;

        try
        {
            IntPtr method = JNIEnv.GetStaticMethodID(
                cls,
                "convert",
                "(Ljava/lang/String;Ljava/lang/String;Ljava/lang/String;Ljava/lang/String;)Ljava/lang/String;");

            input = JNIEnv.NewString(inputPath);
            output = JNIEnv.NewString(outputPath);
            fmt = JNIEnv.NewString(format);
            options = JNIEnv.NewString(filterOptions);

            IntPtr result = JNIEnv.CallStaticObjectMethod(
                cls, method,
                new JValue(input),
                new JValue(output),
                new JValue(fmt),
                new JValue(options));

            return JNIEnv.GetString(
                result, JniHandleOwnership.TransferLocalRef) ?? "ERR:null return";
        }
        finally
        {
            if (input != IntPtr.Zero) JNIEnv.DeleteLocalRef(input);
            if (output != IntPtr.Zero) JNIEnv.DeleteLocalRef(output);
            if (fmt != IntPtr.Zero) JNIEnv.DeleteLocalRef(fmt);
            if (options != IntPtr.Zero) JNIEnv.DeleteLocalRef(options);
            JNIEnv.DeleteGlobalRef(cls);
        }
    }

    // Repairs only abnormally oversized merged ranges in the staged XLSX copy.
    // The user's original workbook is never modified.
    private static void NormalizeOversizedExcelMerges(string xlsxPath)
    {
        using var archive = ZipFile.Open(xlsxPath, ZipArchiveMode.Update);

        var sheets = archive.Entries
            .Where(e => e.FullName.StartsWith(
                "xl/worksheets/", StringComparison.OrdinalIgnoreCase)
                && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        foreach (var entry in sheets)
        {
            XDocument document;

            using (var stream = entry.Open())
                document = XDocument.Load(stream);

            var ns = document.Root?.Name.Namespace;
            if (ns == null) continue;

            int lastUsedColumn = 0;

            foreach (var cell in document.Descendants(ns + "c"))
            {
                bool populated =
                    !string.IsNullOrWhiteSpace(cell.Element(ns + "v")?.Value) ||
                    !string.IsNullOrWhiteSpace(cell.Element(ns + "f")?.Value) ||
                    cell.Elements(ns + "is").Any(e =>
                        !string.IsNullOrWhiteSpace(
                            string.Concat(e.DescendantNodes()
                                .OfType<XText>().Select(t => t.Value))));

                if (!populated) continue;

                var match = Regex.Match(
                    (string?)cell.Attribute("r") ?? "",
                    @"^\$?([A-Z]+)\$?\d+$",
                    RegexOptions.IgnoreCase);

                if (match.Success)
                    lastUsedColumn = Math.Max(
                        lastUsedColumn,
                        ColumnNumber(match.Groups[1].Value));
            }

            if (lastUsedColumn == 0) continue;

            bool changed = false;

            foreach (var merge in document.Descendants(ns + "mergeCell"))
            {
                string range = (string?)merge.Attribute("ref") ?? "";
                var parts = range.Split(':');

                if (parts.Length != 2) continue;

                var end = Regex.Match(
                    parts[1], @"^\$?([A-Z]+)(\$?\d+)$",
                    RegexOptions.IgnoreCase);

                if (!end.Success) continue;

                int endColumn = ColumnNumber(end.Groups[1].Value);

                // Avoid altering normal merged cells. Repair only extreme
                // ranges extending at least 64 columns beyond real content.
                if (endColumn <= lastUsedColumn ||
                    endColumn - lastUsedColumn < 64)
                    continue;

                if (ColumnNumber(
                    Regex.Match(parts[0], @"^\$?([A-Z]+)")
                    .Groups[1].Value) > lastUsedColumn)
                    continue;

                merge.SetAttributeValue(
                    "ref",
                    parts[0] + ":" +
                    ColumnLetters(lastUsedColumn) + end.Groups[2].Value);

                changed = true;
            }

            if (!changed) continue;

            using var memory = new MemoryStream();
            document.Save(memory);
            memory.Position = 0;

            string entryName = entry.FullName;
            entry.Delete();

            var replacement = archive.CreateEntry(
                entryName, CompressionLevel.Optimal);

            using var output = replacement.Open();
            memory.CopyTo(output);
        }
    }

    private static int ColumnNumber(string letters)
    {
        int value = 0;
        foreach (char c in letters.ToUpperInvariant())
            value = checked(value * 26 + c - 'A' + 1);
        return value;
    }

    private static string ColumnLetters(int value)
    {
        string result = "";
        while (value > 0)
        {
            value--;
            result = (char)('A' + value % 26) + result;
            value /= 26;
        }
        return result;
    }
}