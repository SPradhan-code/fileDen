using SQLite;

namespace Filee.Android.Models;

[Table("ConversionHistory")]
public class ConversionHistoryItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string InputName { get; set; } = "";

    public string OutputName { get; set; } = "";

    public string Tool { get; set; } = "";

    public string InputFormat { get; set; } = "";

    public string OutputFormat { get; set; } = "";

    [Indexed]
    public string CreatedAtUtc { get; set; } = "";

    [Indexed]
    public string Status { get; set; } = "";

    public string? OutputPath { get; set; }

    public long OutputSizeBytes { get; set; }

    public long DurationMilliseconds { get; set; }

    public string? ErrorMessage { get; set; }

    public int SucceededCount { get; set; }

    public int FailedCount { get; set; }
}
