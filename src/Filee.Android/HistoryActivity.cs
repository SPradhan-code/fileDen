using Android.App;
using Android.Content;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.Core.Content;
using Filee.Android.Models;
using Filee.Android.Services;

namespace Filee.Android;

[Activity(Label = "Conversion History", Exported = false)]
public class HistoryActivity : Activity
{
    const int RequestExportOutput = 4201;
    const string FileProviderAuthority = "com.spradhan.fileden.fileprovider";

    HistoryDatabaseService? database;
    HistoryFileService? historyFiles;
    ConversionHistoryItem? pendingExportItem;

    LinearLayout? historyList;
    TextView? emptyText;
    TextView? countText;
    EditText? searchBox;
    Spinner? filterSpinner;

    string searchTerm = "";
    int filterIndex;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.history_activity);

        historyList = FindViewById<LinearLayout>(Resource.Id.historyList);
        emptyText = FindViewById<TextView>(Resource.Id.historyEmptyText);
        countText = FindViewById<TextView>(Resource.Id.historyCount);
        searchBox = FindViewById<EditText>(Resource.Id.historySearch);
        filterSpinner = FindViewById<Spinner>(Resource.Id.historyFilter);

        string filesDirectory = FilesDir?.AbsolutePath
            ?? throw new IOException("App storage is unavailable.");

        string outputDirectory = Path.Combine(
            filesDirectory,
            "history-outputs");

        database = new HistoryDatabaseService(
            Path.Combine(filesDirectory, "conversion-history.db"),
            outputDirectory);

        historyFiles = new HistoryFileService(outputDirectory);

        var backButton = FindViewById<Button>(Resource.Id.historyBackButton);
        var clearButton = FindViewById<Button>(Resource.Id.historyClearButton);

        if (backButton != null)
            backButton.Click += (_, _) => Finish();

        if (clearButton != null)
            clearButton.Click += (_, _) => ConfirmClearAll();

        SetupFilter();

        if (searchBox != null)
        {
            searchBox.TextChanged += (_, e) =>
            {
                searchTerm = e.Text?.ToString() ?? "";
                _ = LoadHistoryAsync();
            };
        }

        _ = LoadHistoryAsync();
    }

    void SetupFilter()
    {
        if (filterSpinner == null)
            return;

        var adapter = new ArrayAdapter<string>(
            this,
            Resource.Layout.fileden_spinner_item,
            Resource.Id.filedenSpinnerText,
            new List<string>
            {
                "All history",
                "Today",
                "This week"
            });

        adapter.SetDropDownViewResource(
            Resource.Layout.fileden_spinner_dropdown_item);

        filterSpinner.Adapter = adapter;

        filterSpinner.ItemSelected += (_, e) =>
        {
            filterIndex = e.Position;
            _ = LoadHistoryAsync();
        };
    }

    DateTime? GetFilterStartUtc()
    {
        DateTime now = DateTime.Now;

        return filterIndex switch
        {
            1 => now.Date.ToUniversalTime(),
            2 => now.Date.AddDays(-6).ToUniversalTime(),
            _ => null
        };
    }

    async Task LoadHistoryAsync()
    {
        var db = database;

        if (db == null || historyList == null)
            return;

        try
        {
            var records = await db.GetHistoryAsync(
                searchTerm,
                GetFilterStartUtc());

            if (!IsFinishing && !IsDestroyed)
                RunOnUiThread(() => RenderHistory(records));
        }
        catch (Exception ex)
        {
            if (!IsFinishing && !IsDestroyed)
            {
                RunOnUiThread(() =>
                    ShowToast("Unable to load history: " + ex.Message));
            }
        }
    }

    void RenderHistory(List<ConversionHistoryItem> records)
    {
        if (historyList == null || emptyText == null)
            return;

        historyList.RemoveAllViews();

        if (countText != null)
            countText.Text = $"{records.Count} conversion(s)";

        emptyText.Visibility = records.Count == 0
            ? ViewStates.Visible
            : ViewStates.Gone;

        foreach (var item in records)
            AddHistoryItem(item);
    }

    void AddHistoryItem(ConversionHistoryItem item)
    {
        if (historyList == null)
            return;

        var card = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        int padH = (int)(16 * (Resources?.DisplayMetrics?.Density ?? 2f));
        int padV = (int)(14 * (Resources?.DisplayMetrics?.Density ?? 2f));
        card.SetPadding(padH, padV, padH, padV);
        card.SetBackgroundResource(Resource.Drawable.bg_card);

        var title = new TextView(this)
        {
            Text = string.IsNullOrWhiteSpace(item.InputName)
                ? item.OutputName
                : item.InputName,
            TextSize = 16,
            Typeface = global::Android.Graphics.Typeface.DefaultBold
        };

        title.SetTextColor(global::Android.Graphics.Color.White);

        var details = new TextView(this)
        {
            Text =
                $"{item.InputFormat} → {item.OutputFormat}\n" +
                $"Status: {item.Status}\n" +
                $"{FormatDate(item.CreatedAtUtc)}",
            TextSize = 13
        };

        details.SetTextColor(
            global::Android.Graphics.Color.Rgb(184, 184, 197));
        details.SetPadding(0, (int)(4 * (Resources?.DisplayMetrics?.Density ?? 2f)), 0, (int)(6 * (Resources?.DisplayMetrics?.Density ?? 2f)));

        card.AddView(title);
        card.AddView(details);

        bool outputAvailable =
            historyFiles?.IsManagedOutput(item.OutputPath) == true;

        if (outputAvailable)
        {
            var firstRow = new LinearLayout(this)
            {
                Orientation = Orientation.Horizontal
            };

            firstRow.AddView(CreateActionButton(
                "Download again",
                () => StartExport(item)));

            firstRow.AddView(CreateActionButton(
                "Open",
                () => OpenOutput(item)));

            firstRow.AddView(CreateActionButton(
                "Share",
                () => ShareOutput(item)));

            card.AddView(firstRow);
        }
        else
        {
            var unavailable = new TextView(this)
            {
                Text = "No saved output available",
                TextSize = 13
            };

            unavailable.SetTextColor(
                global::Android.Graphics.Color.Rgb(255, 190, 120));

            card.AddView(unavailable);
        }

        var deleteRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };

        deleteRow.AddView(CreateActionButton(
            "Delete history",
            () => ConfirmDelete(item),
            global::Android.Graphics.Color.Rgb(169, 0, 22),
            isDanger: true));

        card.AddView(deleteRow);

        var parameters = new LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            ViewGroup.LayoutParams.WrapContent);

        parameters.BottomMargin = (int)(12 * (Resources?.DisplayMetrics?.Density ?? 2f));

        historyList.AddView(card, parameters);
    }

    Button CreateActionButton(
        string text,
        Action action,
        global::Android.Graphics.Color? background = null,
        bool isDanger = false)
    {
        var button = new Button(this)
        {
            Text = text,
            TextSize = 12
        };

        button.SetAllCaps(false);
        button.SetTextColor(isDanger
            ? global::Android.Graphics.Color.Rgb(255, 90, 87)
            : global::Android.Graphics.Color.White);

        button.SetBackgroundResource(isDanger
            ? Resource.Drawable.bg_btn_danger_small
            : Resource.Drawable.bg_btn_action_small);

        var parameters = new LinearLayout.LayoutParams(
            0,
            ViewGroup.LayoutParams.WrapContent,
            1f);

        parameters.SetMargins(4, 8, 4, 2);
        button.LayoutParameters = parameters;

        button.Click += (_, _) => action();

        return button;
    }

    static string FormatDate(string value)
    {
        if (!DateTimeOffset.TryParse(value, out var date))
            return value;

        return date.ToLocalTime().ToString("dd MMM yyyy, hh:mm tt");
    }

    string GetMimeType(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".json" => "application/json",
            ".zip" => "application/zip",
            _ => "application/octet-stream"
        };
    }

    void StartExport(ConversionHistoryItem item)
    {
        if (historyFiles?.IsManagedOutput(item.OutputPath) != true)
        {
            ShowToast("The saved output is no longer available.");
            return;
        }

        try
        {
            pendingExportItem = item;

            var intent = new Intent(Intent.ActionCreateDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType(GetMimeType(item.OutputName));
            intent.PutExtra(Intent.ExtraTitle, item.OutputName);

            StartActivityForResult(intent, RequestExportOutput);
        }
        catch (Exception ex)
        {
            pendingExportItem = null;
            ShowToast("Unable to start download: " + ex.Message);
        }
    }

    protected override async void OnActivityResult(
        int requestCode,
        Result resultCode,
        Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);

        if (requestCode != RequestExportOutput)
            return;

        var item = pendingExportItem;
        pendingExportItem = null;

        if (resultCode != Result.Ok || data?.Data == null || item == null)
            return;

        try
        {
            if (historyFiles == null ||
                !historyFiles.IsManagedOutput(item.OutputPath))
            {
                ShowToast("The saved output is no longer available.");
                return;
            }

            var resolver = ContentResolver;

            if (resolver == null)
                throw new IOException("Android storage service is unavailable.");

            await historyFiles.ExportOutputAsync(
                item.OutputPath!,
                data.Data,
                resolver);

            ShowToast("File exported successfully.");
        }
        catch (Exception ex)
        {
            ShowToast("Export failed: " + ex.Message);
        }
    }

    void OpenOutput(ConversionHistoryItem item)
    {
        try
        {
            if (historyFiles?.IsManagedOutput(item.OutputPath) != true)
            {
                ShowToast("The saved output is no longer available.");
                return;
            }

            var uri = FileProvider.GetUriForFile(
                this,
                FileProviderAuthority,
                new Java.IO.File(item.OutputPath!));

            var intent = new Intent(Intent.ActionView);
            intent.SetDataAndType(uri, GetMimeType(item.OutputName));
            intent.AddFlags(ActivityFlags.GrantReadUriPermission);

            StartActivity(intent);
        }
        catch (ActivityNotFoundException)
        {
            ShowToast("No installed app can open this file type.");
        }
        catch (Exception ex)
        {
            ShowToast("Unable to open file: " + ex.Message);
        }
    }

    void ShareOutput(ConversionHistoryItem item)
    {
        try
        {
            if (historyFiles?.IsManagedOutput(item.OutputPath) != true)
            {
                ShowToast("The saved output is no longer available.");
                return;
            }

            var uri = FileProvider.GetUriForFile(
                this,
                FileProviderAuthority,
                new Java.IO.File(item.OutputPath!));

            var intent = new Intent(Intent.ActionSend);
            intent.SetType(GetMimeType(item.OutputName));
            intent.PutExtra(Intent.ExtraStream, uri);
            intent.AddFlags(ActivityFlags.GrantReadUriPermission);

            StartActivity(Intent.CreateChooser(intent, "Share conversion"));
        }
        catch (Exception ex)
        {
            ShowToast("Unable to share file: " + ex.Message);
        }
    }

    void ConfirmDelete(ConversionHistoryItem item)
    {
        var builder = new AlertDialog.Builder(this);

        builder.SetTitle("Delete conversion?");
        builder.SetMessage(
            "This will delete this history record and its saved output. Original input files will not be affected.");

        builder.SetNegativeButton("Cancel", (_, _) => { });
        builder.SetPositiveButton("Delete", (_, _) =>
        {
            _ = DeleteHistoryItemAsync(item.Id);
        });

        builder.Show();
    }

    async Task DeleteHistoryItemAsync(int id)
    {
        try
        {
            var db = database;

            if (db == null)
                return;

            await db.DeleteAsync(id);
            await LoadHistoryAsync();
        }
        catch (Exception ex)
        {
            ShowToast("Delete failed: " + ex.Message);
        }
    }

    void ConfirmClearAll()
    {
        var builder = new AlertDialog.Builder(this);

        builder.SetTitle("Clear all history?");
        builder.SetMessage(
            "All conversion records and saved outputs will be deleted from this device. Original input files will not be affected.");

        builder.SetNegativeButton("Cancel", (_, _) => { });
        builder.SetPositiveButton("Clear all", (_, _) =>
        {
            _ = ClearHistoryAsync();
        });

        builder.Show();
    }

    async Task ClearHistoryAsync()
    {
        try
        {
            var db = database;

            if (db == null)
                return;

            await db.ClearAllAsync();
            await LoadHistoryAsync();
            ShowToast("History cleared.");
        }
        catch (Exception ex)
        {
            ShowToast("Unable to clear history: " + ex.Message);
        }
    }

    void ShowToast(string message)
    {
        if (IsFinishing || IsDestroyed)
            return;

        RunOnUiThread(() =>
            Toast.MakeText(this, message, ToastLength.Long)?.Show());
    }
}

