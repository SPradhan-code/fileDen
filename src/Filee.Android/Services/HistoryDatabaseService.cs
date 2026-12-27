using System.Globalization;
using System.Diagnostics.CodeAnalysis;
using Filee.Android.Models;
using SQLite;

namespace Filee.Android.Services;

public sealed class HistoryDatabaseService
{
    const int RetentionDays = 30;

    readonly SQLiteAsyncConnection database;
    readonly string outputDirectory;

    readonly SemaphoreSlim initializationLock = new(1, 1);
    bool initialized;

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(ConversionHistoryItem))]
    public HistoryDatabaseService(
        string databasePath,
        string outputDirectory)
    {
        this.outputDirectory = Path.GetFullPath(outputDirectory);

        database = new SQLiteAsyncConnection(
            databasePath,
            SQLiteOpenFlags.ReadWrite |
            SQLiteOpenFlags.Create |
            SQLiteOpenFlags.SharedCache);
    }

    public async Task InitializeAsync()
    {
        if (initialized)
            return;

        await initializationLock.WaitAsync();

        try
        {
            if (initialized)
                return;

            Directory.CreateDirectory(outputDirectory);

            await database.CreateTableAsync<ConversionHistoryItem>();

            await CleanupExpiredAsync();

            initialized = true;
        }
        finally
        {
            initializationLock.Release();
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "ConversionHistoryItem members are preserved by DynamicDependency for SQLite reflection.")]
    public async Task<int> AddAsync(ConversionHistoryItem item)
    {
        await InitializeAsync();

        if (string.IsNullOrWhiteSpace(item.CreatedAtUtc))
        {
            item.CreatedAtUtc =
                DateTimeOffset.UtcNow.ToString("O");
        }

        return await database.InsertAsync(item);
    }

    public async Task<ConversionHistoryItem?> GetByIdAsync(int id)
    {
        await InitializeAsync();

        return await database.FindAsync<ConversionHistoryItem>(id);
    }

    public async Task<List<ConversionHistoryItem>> GetHistoryAsync(
        string? searchTerm = null,
        DateTime? fromUtc = null)
    {
        await InitializeAsync();

        var records = await database
            .Table<ConversionHistoryItem>()
            .ToListAsync();

        IEnumerable<ConversionHistoryItem> filtered = records;

        if (fromUtc.HasValue)
        {
            filtered = filtered.Where(item =>
                DateTimeOffset.TryParse(
                    item.CreatedAtUtc,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var created) &&
                created.UtcDateTime >= fromUtc.Value.ToUniversalTime());
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string query = searchTerm.Trim();

            filtered = filtered.Where(item =>
                item.InputName.Contains(
                    query, StringComparison.OrdinalIgnoreCase) ||
                item.OutputName.Contains(
                    query, StringComparison.OrdinalIgnoreCase) ||
                item.Tool.Contains(
                    query, StringComparison.OrdinalIgnoreCase));
        }

        return filtered
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToList();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "ConversionHistoryItem members are preserved by DynamicDependency for SQLite reflection.")]
    public async Task<bool> DeleteAsync(int id)
    {
        await InitializeAsync();

        var item = await database.FindAsync<ConversionHistoryItem>(id);

        if (item == null)
            return false;

        DeleteOutputSafely(item.OutputPath);

        await database.DeleteAsync(item);

        return true;
    }

    public async Task<int> ClearAllAsync()
    {
        await InitializeAsync();

        var records = await database
            .Table<ConversionHistoryItem>()
            .ToListAsync();

        foreach (var item in records)
            DeleteOutputSafely(item.OutputPath);

        await database.DeleteAllAsync<ConversionHistoryItem>();

        return records.Count;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "ConversionHistoryItem members are preserved by DynamicDependency for SQLite reflection.")]
    public async Task<int> CleanupExpiredAsync()
    {
        await InitializeAsyncForCleanup();

        DateTimeOffset cutoff =
            DateTimeOffset.UtcNow.AddDays(-RetentionDays);

        var records = await database
            .Table<ConversionHistoryItem>()
            .ToListAsync();

        int deleted = 0;

        foreach (var item in records)
        {
            bool validDate = DateTimeOffset.TryParse(
                item.CreatedAtUtc,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var created);

            if (!validDate || created < cutoff)
            {
                DeleteOutputSafely(item.OutputPath);

                await database.DeleteAsync(item);

                deleted++;
            }
        }

        return deleted;
    }

    async Task InitializeAsyncForCleanup()
    {
        await database.CreateTableAsync<ConversionHistoryItem>();
    }

    void DeleteOutputSafely(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            string fullPath = Path.GetFullPath(path);

            string relativePath = Path.GetRelativePath(
                outputDirectory,
                fullPath);

            if (Path.IsPathRooted(relativePath) ||
                relativePath == ".." ||
                relativePath.StartsWith(
                    ".." + Path.DirectorySeparatorChar,
                    StringComparison.Ordinal))
            {
                return;
            }

            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (Exception)
        {
            // Database cleanup must continue if a file cannot be deleted.
        }
    }
}

