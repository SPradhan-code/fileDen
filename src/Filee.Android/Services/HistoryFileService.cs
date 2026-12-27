using Android.Content;

namespace Filee.Android.Services;

public sealed class HistoryFileService
{
    private readonly string outputDirectory;

    public HistoryFileService(string outputDirectory)
    {
        this.outputDirectory = Path.GetFullPath(outputDirectory);

        Directory.CreateDirectory(this.outputDirectory);
    }

    public string SaveOutput(string sourcePath, string outputName)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ArgumentException("Source path is required.", nameof(sourcePath));

        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Converted output was not found.", sourcePath);

        string extension = Path.GetExtension(outputName);

        if (string.IsNullOrWhiteSpace(extension))
            extension = ".bin";

        string safeExtension = new string(
            extension.Where(c => char.IsLetterOrDigit(c) || c == '.').ToArray());

        if (string.IsNullOrWhiteSpace(safeExtension))
            safeExtension = ".bin";

        string fileName = $"{Guid.NewGuid():N}{safeExtension}";
        string destinationPath = Path.Combine(outputDirectory, fileName);

        File.Copy(sourcePath, destinationPath, overwrite: false);

        return destinationPath;
    }

    public long GetOutputSize(string? outputPath)
    {
        if (!IsManagedOutput(outputPath))
            return 0;

        var fileInfo = new FileInfo(outputPath!);

        return fileInfo.Exists ? fileInfo.Length : 0;
    }

    public bool IsManagedOutput(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        try
        {
            string fullPath = Path.GetFullPath(path);

            string relativePath = Path.GetRelativePath(
                outputDirectory,
                fullPath);

            return !Path.IsPathRooted(relativePath)
                && relativePath != "."
                && relativePath != ".."
                && !relativePath.StartsWith(
                    ".." + Path.DirectorySeparatorChar,
                    StringComparison.Ordinal)
                && File.Exists(fullPath);
        }
        catch
        {
            return false;
        }
    }

    public async Task ExportOutputAsync(
        string outputPath,
        global::Android.Net.Uri destinationUri,
        ContentResolver contentResolver,
        CancellationToken cancellationToken = default)
    {
        if (!IsManagedOutput(outputPath))
            throw new InvalidOperationException("The history output file is unavailable.");

        await using var source = File.OpenRead(outputPath);

        using var destination = contentResolver.OpenOutputStream(destinationUri);

        if (destination == null)
            throw new IOException("Unable to open the selected destination.");

        await source.CopyToAsync(
            destination,
            81920,
            cancellationToken);

        await destination.FlushAsync(cancellationToken);
    }
}

