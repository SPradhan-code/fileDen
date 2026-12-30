using Android.App;
using Android.Content;
using Android.OS;
using Android.Provider;
using Android.Views;
using Android.Widget;
using Filee.Android.Services;
using Filee.Android.Models;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.IO.Compression;
using AndroidUri = Android.Net.Uri;

namespace Filee.Android;

[Activity(Label = "fileDen", Icon = "@mipmap/fileden_icon", MainLauncher = true)]
public class MainActivity : Activity
{
    const int PickRequest = 1001;
    const int SaveRequest = 1002;

    readonly List<AndroidUri> inputUris = new();
    readonly List<string> fileNames = new();

    ConversionWheelView? wheel;
    TextView? fileText, toolText, status, qualityText, progressText;
    FrameLayout? wheelContainer;
    LinearLayout? qualityPanel, progressPanel, excelLayoutPanel;
    Button? convert, pick, cancel;
    ProgressBar? progressBar;
    SeekBar? seek;
    Spinner? excelLayoutSpinner;
    ImageView? developerGithubIcon;
    TextView? developerName;

    string selected = "";
    int quality = 80;
    bool busy;
    bool awaitingSave;
    bool destroyed;
    CancellationTokenSource? cancellation;

    record BatchResult(
        int Succeeded,
        List<string> Errors,
        string OutputPath,
        string OutputName,
        long OutputSizeBytes,
        string? ExportError);

    HistoryDatabaseService? historyDatabase;
    HistoryFileService? historyFiles;

    protected override void OnCreate(Bundle? state)
    {
        base.OnCreate(state);

        SetContentView(Resource.Layout.activity_main);

        string privateDirectory = FilesDir?.AbsolutePath
            ?? throw new IOException("App storage is unavailable.");

        historyDatabase = new HistoryDatabaseService(
            Path.Combine(privateDirectory, "conversion-history.db"),
            Path.Combine(privateDirectory, "history-outputs"));

        historyFiles = new HistoryFileService(
            Path.Combine(privateDirectory, "history-outputs"));

        fileText = FindViewById<TextView>(Resource.Id.selectedFileText);
        toolText = FindViewById<TextView>(Resource.Id.selectedToolText);
        status = FindViewById<TextView>(Resource.Id.statusText);
        qualityText = FindViewById<TextView>(Resource.Id.qualityText);
        qualityPanel = FindViewById<LinearLayout>(Resource.Id.qualityPanel);
        excelLayoutPanel = FindViewById<LinearLayout>(Resource.Id.excelLayoutPanel);
        excelLayoutSpinner = FindViewById<Spinner>(Resource.Id.excelLayoutSpinner);
        developerGithubIcon = FindViewById<ImageView>(Resource.Id.developerGithubIcon);
        developerName = FindViewById<TextView>(Resource.Id.developerName);

        if (excelLayoutSpinner != null)
        {
            var excelLayoutAdapter = new ArrayAdapter<string>(
                this,
                Resource.Layout.fileden_spinner_item,
                Resource.Id.filedenSpinnerText,
                new[] { "Original pagination", "One page per worksheet" });
            excelLayoutAdapter.SetDropDownViewResource(
                Resource.Layout.fileden_spinner_dropdown_item);
            excelLayoutSpinner.Adapter = excelLayoutAdapter;
            excelLayoutSpinner.SetSelection(0);
        }

        if (developerGithubIcon != null)
        {
            developerGithubIcon.Click += (_, _) =>
            {
                try
                {
                    StartActivity(new Intent(
                        Intent.ActionView,
                        AndroidUri.Parse("https://github.com/SPradhan-code")));
                }
                catch (Exception ex)
                {
                    SetStatus("Cannot open developer GitHub profile: " + ex.Message);
                }
            };
        }

        wheelContainer = FindViewById<FrameLayout>(Resource.Id.wheelContainer);
        convert = FindViewById<Button>(Resource.Id.convertButton);
        pick = FindViewById<Button>(Resource.Id.selectFileButton);
        seek = FindViewById<SeekBar>(Resource.Id.qualitySeekBar);

        progressPanel = FindViewById<LinearLayout>(Resource.Id.progressPanel);
        progressText = FindViewById<TextView>(Resource.Id.progressText);
        progressBar = FindViewById<ProgressBar>(Resource.Id.conversionProgress);
        cancel = FindViewById<Button>(Resource.Id.cancelButton);

        wheel = new ConversionWheelView(this);

        wheelContainer?.AddView(
            wheel, new FrameLayout.LayoutParams(-1, -1));

        wheel.ToolSelected += SelectTool;

        var historyButton = FindViewById<Button>(Resource.Id.historyButton);

        if (historyButton != null)
        {
            historyButton.Click += (_, _) =>
            {
                if (!busy && !awaitingSave)
                {
                    StartActivity(
                        new Intent(this, typeof(HistoryActivity)));
                }
            };
        }


        if (pick != null)
            pick.Click += (_, _) => PickFiles();

        if (convert != null)
        {
            convert.Enabled = false;
            convert.Click += (_, _) => SaveDialog();
        }

        if (cancel != null)
        {
            cancel.Click += (_, _) =>
            {
                if (!busy || cancellation == null)
                    return;

                cancellation.Cancel();
                cancel.Enabled = false;

                SetStatus("Cancellation requested. Finishing the current operation safely...");
            };
        }

        if (seek != null)
        {
            seek.ProgressChanged += (_, e) =>
            {
                quality = Math.Max(1, e.Progress);

                if (qualityText != null)
                    qualityText.Text = $"Image quality: {quality}%";
            };
        }

        var savedUris = state?.GetStringArray("uris");
        var savedNames = state?.GetStringArray("names");

        if (savedUris != null &&
            savedNames != null &&
            savedUris.Length == savedNames.Length)
        {
            foreach (string uri in savedUris)
                inputUris.Add(AndroidUri.Parse(uri)!);

            fileNames.AddRange(savedNames);

            Configure();

            string? previous = state?.GetString("format");

            if (previous != null && CommonTools().Contains(previous))
                SelectTool(previous);

            quality = state?.GetInt("quality", 80) ?? 80;

            if (seek != null)
                seek.Progress = quality;

            if (qualityText != null)
                qualityText.Text = $"Image quality: {quality}%";

            excelLayoutSpinner?.SetSelection(
                Math.Clamp(state?.GetInt("excelLayout", 0) ?? 0, 0, 1));
        }

        awaitingSave = state?.GetBoolean("awaitingSave", false) ?? false;

        _ = CheckForUpdatesAsync();
    }

    async Task CheckForUpdatesAsync()
    {
        try
        {
            var packageInfo = PackageManager?.GetPackageInfo(
                PackageName!,
                (global::Android.Content.PM.PackageInfoFlags)0);

            string currentVersion = packageInfo?.VersionName ?? "1.1.0";
            var checker = new UpdateCheckService();
            var update = await checker.CheckForUpdateAsync(currentVersion);

            if (update == null || IsFinishing || IsDestroyed)
                return;

            RunOnUiThread(() =>
            {
                if (IsFinishing || IsDestroyed) return;

                string notes = string.IsNullOrWhiteSpace(update.ReleaseNotes)
                    ? "Bug fixes and improvements."
                    : update.ReleaseNotes.Trim();

                if (notes.Length > 1200) notes = notes[..1200] + "...";

                new AlertDialog.Builder(this)
                    .SetTitle($"fileDen {update.Version} is available")
                    .SetMessage($"A newer version is available.\n\n{notes}\n\nDownload from GitHub. Android will ask you to approve installation.")
                    .SetNegativeButton("Later", (_, _) => { })
                    .SetPositiveButton("Download APK", (_, _) =>
                    {
                        var intent = new Intent(Intent.ActionView, AndroidUri.Parse(update.DownloadUrl));
                        StartActivity(intent);
                    })
                    .Show();
            });
        }
        catch (Exception ex)
        {
            global::Android.Util.Log.Warn("fileDenUpdate", ex.Message);
        }
    }
    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);

        outState.PutStringArray(
            "uris", inputUris.Select(u => u.ToString()!).ToArray());

        outState.PutStringArray("names", fileNames.ToArray());
        outState.PutString("format", selected);
        outState.PutInt("quality", quality);
        outState.PutInt("excelLayout", excelLayoutSpinner?.SelectedItemPosition ?? 0);
        outState.PutBoolean("awaitingSave", awaitingSave);
    }

    void PickFiles()
    {
        if (busy || awaitingSave)
            return;

        var intent = new Intent(Intent.ActionOpenDocument);

        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("*/*");
        intent.PutExtra(Intent.ExtraAllowMultiple, true);

        intent.AddFlags(
            ActivityFlags.GrantReadUriPermission |
            ActivityFlags.GrantPersistableUriPermission);

        StartActivityForResult(intent, PickRequest);
    }

    protected override void OnActivityResult(
        int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);

        if (requestCode == SaveRequest)
        {
            awaitingSave = false;

            if (resultCode == Result.Ok &&
                data?.Data != null &&
                inputUris.Count > 0 &&
                selected != "" &&
                !busy)
            {
                StartConversion(data.Data);
            }

            return;
        }

        if (requestCode != PickRequest ||
            resultCode != Result.Ok ||
            data == null ||
            busy)
            return;

        var picked = new List<AndroidUri>();

        if (data.ClipData != null)
        {
            for (int i = 0; i < data.ClipData.ItemCount; i++)
            {
                var uri = data.ClipData.GetItemAt(i)?.Uri;

                if (uri != null)
                    picked.Add(uri);
            }
        }
        else if (data.Data != null)
        {
            picked.Add(data.Data);
        }

        if (picked.Count == 0)
            return;

        inputUris.Clear();
        fileNames.Clear();

        foreach (var uri in picked)
        {
            inputUris.Add(uri);
            fileNames.Add(GetFileName(uri));

            try
            {
                ContentResolver?.TakePersistableUriPermission(
                    uri, ActivityFlags.GrantReadUriPermission);
            }
            catch (Exception)
            {
                // Provider may not support persistent permissions.
            }
        }

        Configure();
    }

    string GetFileName(AndroidUri uri)
    {
        try
        {
            using var cursor = ContentResolver?.Query(
                uri, null, null, null, null);

            if (cursor != null && cursor.MoveToFirst())
            {
                int index = cursor.GetColumnIndex(
                    IOpenableColumns.DisplayName);

                if (index >= 0)
                    return cursor.GetString(index) ?? "Unknown";
            }
        }
        catch (Exception)
        {
        }

        return uri.LastPathSegment ?? "Unknown";
    }

    string[] CommonTools()
    {
        if (fileNames.Count == 0)
            return Array.Empty<string>();

        IEnumerable<string> common =
            ConversionRegistry.Tools(fileNames[0]);

        foreach (string name in fileNames.Skip(1))
            common = common.Intersect(ConversionRegistry.Tools(name));

        return common.ToArray();
    }

    void Configure()
    {
        selected = "";

        var tools = CommonTools();

        wheel?.SetTools(tools);
        wheel?.SetFileCount(inputUris.Count);

        if (wheelContainer != null)
        {
            wheelContainer.Visibility = tools.Length > 0
                ? ViewStates.Visible : ViewStates.Gone;
        }

        if (fileText != null)
        {
            fileText.Text =
                $"{fileNames.Count} file(s) selected\n\n" +
                string.Join("\n", fileNames);
        }

        if (convert != null)
        {
            convert.Enabled = false;
            convert.Text = inputUris.Count > 1
                ? "Convert and Save ZIP"
                : "Convert and Save";
        }

        if (qualityPanel != null)
            qualityPanel.Visibility = ViewStates.Gone;

        if (excelLayoutPanel != null)
            excelLayoutPanel.Visibility = ViewStates.Gone;

        if (excelLayoutSpinner != null)
            excelLayoutSpinner.SetSelection(0);

        if (toolText != null)
        {
            toolText.Text = tools.Length > 0
                ? "Tap a wheel segment."
                : "No common conversion format.";
        }

        SetStatus(tools.Length > 0
            ? "Choose an output format."
            : "Select files with compatible conversion formats.");
    }

    void SelectTool(string tool)
    {
        if (busy || awaitingSave)
            return;

        selected = tool;

        bool showExcelLayout =
            tool == "PDF" &&
            fileNames.Count > 0 &&
            fileNames.All(LokOfficeConverter.IsExcelDocument);

        if (excelLayoutPanel != null)
            excelLayoutPanel.Visibility = showExcelLayout
                ? ViewStates.Visible : ViewStates.Gone;

        if (toolText != null)
            toolText.Text = showExcelLayout
                ? "Selected conversion: PDF\nChoose Excel pagination below."
                : "Selected conversion: " + tool;

        bool lossy = fileNames.Any(
            name => ConversionRegistry.IsLossy(name, tool));

        if (qualityPanel != null)
        {
            qualityPanel.Visibility = lossy
                ? ViewStates.Visible : ViewStates.Gone;
        }

        if (convert != null)
            convert.Enabled = true;

        SetStatus("Ready to convert.");
    }

    void SaveDialog()
    {
        if (busy || awaitingSave ||
            inputUris.Count == 0 || selected == "")
            return;

        var (ext, mime) = ConversionRegistry.Output(selected);

        bool batch = inputUris.Count > 1;

        string title = batch
            ? "Filee_Batch.zip"
            : System.IO.Path.GetFileNameWithoutExtension(
                fileNames[0]) + "_Filee." + ext;

        if (batch)
            mime = "application/zip";

        var intent = new Intent(Intent.ActionCreateDocument);

        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType(mime);
        intent.PutExtra(Intent.ExtraTitle, title);

        awaitingSave = true;

        try
        {
            StartActivityForResult(intent, SaveRequest);
        }
        catch (Exception ex)
        {
            awaitingSave = false;
            SetStatus("Cannot open save dialog: " + ex.Message);
        }
    }

    async void StartConversion(AndroidUri destination)
    {
        if (busy)
            return;

        busy = true;
        cancellation = new CancellationTokenSource();

        var cts = cancellation;
        var token = cts.Token;
        var stopwatch = Stopwatch.StartNew();

        var uris = inputUris.ToArray();
        var names = fileNames.ToArray();
        string tool = selected;
        int imageQuality = quality;
        bool excelSinglePageSheets =
            tool == "PDF" &&
            fileNames.All(LokOfficeConverter.IsExcelDocument) &&
            excelLayoutSpinner?.SelectedItemPosition == 1;

        bool usesLok = tool == "PDF" &&
            names.Any(LokOfficeConverter.IsOfficeDocument);

        SetBusy(true);
        UpdateProgress(0, "Preparing conversion...");

        try
        {
            if (usesLok)
            {
                if (progressBar != null)
                    progressBar.Indeterminate = true;                UpdateProgress(0, "Converting...");


                }

            BatchResult result = await Task.Run(() =>
                ProcessFiles(
                    uris, names, tool, imageQuality,
                    destination, excelSinglePageSheets, token));

            stopwatch.Stop();

            string statusValue = result.Errors.Count == 0
                ? "Success"
                : "Partial";

            await SaveHistoryRecordAsync(new ConversionHistoryItem
            {
                InputName = string.Join(", ", names),
                OutputName = result.OutputName,
                Tool = tool,
                InputFormat = string.Join(", ",
                    names.Select(Path.GetExtension).Distinct()),
                OutputFormat = Path.GetExtension(result.OutputName),
                CreatedAtUtc = DateTimeOffset.UtcNow.ToString("O"),
                Status = statusValue,
                OutputPath = result.OutputPath,
                OutputSizeBytes = result.OutputSizeBytes,
                DurationMilliseconds = stopwatch.ElapsedMilliseconds,
                ErrorMessage = BuildErrorMessage(
                    result.Errors, result.ExportError),
                SucceededCount = result.Succeeded,
                FailedCount = result.Errors.Count
            });

            string summary =
                $"Completed: {result.Succeeded}/{names.Length}\n" +
                $"Failed: {result.Errors.Count}";

            if (result.ExportError != null)
                summary += "\nExport issue: " + result.ExportError;

            if (result.Errors.Count > 0)
                summary += "\n\n" + string.Join("\n", result.Errors);

            if (!destroyed)
            {
                SetStatus(summary);

                Toast.MakeText(
                    this,
                    result.Errors.Count > 0
                        ? "Batch finished with errors"
                        : result.ExportError != null
                            ? "Conversion completed; export unsuccessful. Available in History."
                            : "Conversion saved successfully",
                    ToastLength.Long)?.Show();
            }
        }
        catch (System.OperationCanceledException)
        {
            stopwatch.Stop();

            await SaveHistoryRecordAsync(new ConversionHistoryItem
            {
                InputName = string.Join(", ", names),
                OutputName = "",
                Tool = tool,
                InputFormat = string.Join(", ",
                    names.Select(Path.GetExtension).Distinct()),
                OutputFormat = "",
                CreatedAtUtc = DateTimeOffset.UtcNow.ToString("O"),
                Status = "Cancelled",
                DurationMilliseconds = stopwatch.ElapsedMilliseconds,
                ErrorMessage = "Conversion was cancelled.",
                SucceededCount = 0,
                FailedCount = names.Length
            });

            if (!destroyed)
                SetStatus("Conversion cancelled.");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            await SaveHistoryRecordAsync(new ConversionHistoryItem
            {
                InputName = string.Join(", ", names),
                OutputName = "",
                Tool = tool,
                InputFormat = string.Join(", ",
                    names.Select(Path.GetExtension).Distinct()),
                OutputFormat = "",
                CreatedAtUtc = DateTimeOffset.UtcNow.ToString("O"),
                Status = "Failed",
                DurationMilliseconds = stopwatch.ElapsedMilliseconds,
                ErrorMessage = ex.Message,
                SucceededCount = 0,
                FailedCount = names.Length
            });

            if (!destroyed)
                SetStatus("Conversion failed: " + ex.Message);
        }
        finally
        {


            if (progressBar != null)
                progressBar.Indeterminate = false;

            cts.Dispose();
            cancellation = null;
            busy = false;

            if (!destroyed)
                SetBusy(false);
        }
    }

    static string BuildErrorMessage(
        List<string> errors,
        string? exportError)
    {
        var messages = new List<string>(errors);

        if (!string.IsNullOrWhiteSpace(exportError))
            messages.Add("Export: " + exportError);

        return string.Join(System.Environment.NewLine, messages);
    }

    async Task SaveHistoryRecordAsync(ConversionHistoryItem item)
    {
        try
        {
            if (historyDatabase != null)
                await historyDatabase.AddAsync(item);
        }
        catch (Exception ex)
        {
            if (!destroyed)
                SetStatus("History could not be saved: " + ex.Message);
        }
    }
    BatchResult ProcessFiles(
        AndroidUri[] uris,
        string[] names,
        string tool,
        int imageQuality,
        AndroidUri destination,
        bool excelSinglePageSheets,
        CancellationToken token)
    {
        var resolver = ContentResolver
            ?? throw new IOException("Content resolver unavailable");

        string cache = CacheDir?.AbsolutePath
            ?? throw new IOException("Cache unavailable");

        string job = System.IO.Path.Combine(
            cache, "filee_" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(job);

        string finalPath = System.IO.Path.Combine(job, "output.tmp");
        string itemPath = System.IO.Path.Combine(job, "item.tmp");

        var errors = new List<string>();
        int succeeded = 0;

        var (ext, _) = ConversionRegistry.Output(tool);

        try
        {
            if (uris.Length == 1)
            {
                token.ThrowIfCancellationRequested();

                Report(0, "Converting: " + names[0]);

                using (var input = resolver.OpenInputStream(uris[0])
                    ?? throw new IOException("Cannot read input"))
                using (var output = File.Create(finalPath))
                {
                    ConversionRegistry.Convert(
                        input, output, names[0],
                        tool, imageQuality, job,
                        this, excelSinglePageSheets, token);
                }

                token.ThrowIfCancellationRequested();
                succeeded = 1;
            }
            else
            {
                using var output = File.Create(finalPath);
                using var zip = new ZipArchive(
                    output, ZipArchiveMode.Create);

                var usedNames = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < uris.Length; i++)
                {
                    token.ThrowIfCancellationRequested();

                    Report(
                        i * 100 / uris.Length,
                        $"Converting {i + 1}/{uris.Length}: {names[i]}");

                    try
                    {
                        using var input = resolver.OpenInputStream(uris[i])
                            ?? throw new IOException("Cannot read input");

                        using var temp = File.Create(itemPath);

                        ConversionRegistry.Convert(
                            input, temp, names[i],
                            tool, imageQuality, job,
                            this, excelSinglePageSheets, token);
                    }
                    catch (System.OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        errors.Add(names[i] + ": " + ex.Message);
                        TryDelete(itemPath);
                        continue;
                    }

                    token.ThrowIfCancellationRequested();

                    string baseName =
                        System.IO.Path.GetFileNameWithoutExtension(
                            names[i].Replace('\\', '/').Split('/').Last());

                    if (string.IsNullOrWhiteSpace(baseName))
                        baseName = $"File_{i + 1}";

                    string entryName = $"{baseName}.{ext}";
                    int suffix = 2;

                    while (!usedNames.Add(entryName))
                        entryName = $"{baseName}_{suffix++}.{ext}";

                    // ZIP writing errors are fatal to the batch.
                    using (var entry = zip.CreateEntry(entryName).Open())
                    using (var temp = File.OpenRead(itemPath))
                    {
                        CopyWithCancellation(temp, entry, token);
                    }

                    succeeded++;
                    TryDelete(itemPath);
                }
            }

            token.ThrowIfCancellationRequested();

            if (succeeded == 0)
                throw new IOException(
                    "All conversions failed. " + string.Join("; ", errors));

            Report(95, "Saving private history copy...");

            string outputName;

            if (uris.Length > 1)
            {
                outputName = "fileDen_Batch.zip";
            }
            else
            {
                outputName =
                    Path.GetFileNameWithoutExtension(names[0]) +
                    "_fileDen." + ext;
            }

            var fileService = historyFiles
                ?? throw new IOException("History file service unavailable.");

            string savedOutputPath =
                fileService.SaveOutput(finalPath, outputName);

            string? exportError = null;

            try
            {
                using var input = File.OpenRead(savedOutputPath);
                using var output = resolver.OpenOutputStream(destination)
                    ?? throw new IOException("Cannot write output.");

                CopyWithCancellation(input, output, token);
                output.Flush();
            }
            catch (System.OperationCanceledException)
            {
                exportError =
                    "Export was cancelled. The converted file remains available in History.";
            }
            catch (Exception ex)
            {
                exportError = ex.Message;
            }

            Report(100, "Conversion completed.");

            return new BatchResult(
                succeeded,
                errors,
                savedOutputPath,
                outputName,
                new FileInfo(savedOutputPath).Length,
                exportError);
        }
        finally
        {
            try
            {
                if (Directory.Exists(job))
                    Directory.Delete(job, true);
            }
            catch (Exception)
            {
                // Cache cleanup is best effort.
            }
        }
    }

    static void CopyWithCancellation(
        Stream input, Stream output, CancellationToken token)
    {
        byte[] buffer = new byte[81920];
        int count;

        while (true)
        {
            token.ThrowIfCancellationRequested();

            count = input.Read(buffer, 0, buffer.Length);

            if (count == 0)
                break;

            output.Write(buffer, 0, count);
        }
    }

    static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception)
        {
        }
    }

    void Report(int percent, string message)
    {
        if (destroyed)
            return;

        RunOnUiThread(() =>
        {
            if (!destroyed && busy)
                UpdateProgress(percent, message);
        });
    }

    void UpdateProgress(int percent, string message)
    {
        if (progressBar != null)
            progressBar.Progress = Math.Clamp(percent, 0, 100);

        if (progressText != null)
            progressText.Text = $"{percent}%  •  {message}";
    }

    void SetBusy(bool value)
    {
        if (pick != null)
            pick.Enabled = !value;

        if (convert != null)
            convert.Enabled = !value && selected != "";

        if (seek != null)
            seek.Enabled = !value;

        if (excelLayoutSpinner != null)
            excelLayoutSpinner.Enabled = !value;

        if (wheelContainer != null)
            wheelContainer.Enabled = !value;

        if (progressPanel != null)
            progressPanel.Visibility = value
                ? ViewStates.Visible : ViewStates.Gone;

        if (cancel != null)
            cancel.Enabled = value;

        if (value)
            SetStatus("Conversion running in background.");
    }

    void SetStatus(string message)
    {
        if (status != null)
            status.Text = message;
    }

    protected override void OnDestroy()
    {
        destroyed = true;
        cancellation?.Cancel();

        if (wheel != null)
            wheel.ToolSelected -= SelectTool;

        base.OnDestroy();
    }
}















