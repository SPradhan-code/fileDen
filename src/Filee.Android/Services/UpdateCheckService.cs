using System.Net.Http.Headers;
using System.Text.Json;

namespace Filee.Android.Services;

public sealed record UpdateInfo(
    string Version,
    string ReleaseNotes,
    string DownloadUrl,
    string ReleaseUrl);

public sealed class UpdateCheckService
{
    private const string ApiUrl =
        "https://api.github.com/repos/SPradhan-code/fileDen/releases/latest";

    private const string OfficialDownloadPrefix =
        "/SPradhan-code/fileDen/releases/download/";

    private static readonly HttpClient Client = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(12)
        };

        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("fileDen-Android", "1.0"));

        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        return client;
    }

    public async Task<UpdateInfo?> CheckForUpdateAsync(
        string currentVersion,
        CancellationToken cancellationToken = default)
    {
        if (!Version.TryParse(
            currentVersion.TrimStart('v', 'V'),
            out Version? installedVersion))
        {
            return null;
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            ApiUrl);

        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");

        using var response = await Client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        await using var stream =
            await response.Content.ReadAsStreamAsync(cancellationToken);

        using var document = await JsonDocument.ParseAsync(
            stream,
            cancellationToken: cancellationToken);

        JsonElement root = document.RootElement;

        string tag = GetString(root, "tag_name");
        string releaseUrl = GetString(root, "html_url");
        string notes = GetString(root, "body");

        if (!Version.TryParse(
            tag.TrimStart('v', 'V'),
            out Version? latestVersion))
        {
            return null;
        }

        if (latestVersion <= installedVersion)
            return null;

        if (!Uri.TryCreate(releaseUrl, UriKind.Absolute, out Uri? parsedReleaseUrl) ||
            parsedReleaseUrl.Scheme != Uri.UriSchemeHttps ||
            !parsedReleaseUrl.Host.Equals(
                "github.com",
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!root.TryGetProperty("assets", out JsonElement assets) ||
            assets.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (JsonElement asset in assets.EnumerateArray())
        {
            string name = GetString(asset, "name");
            string downloadUrl = GetString(asset, "browser_download_url");

            if (!name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!Uri.TryCreate(
                downloadUrl,
                UriKind.Absolute,
                out Uri? parsedDownloadUrl))
            {
                continue;
            }

            if (parsedDownloadUrl.Scheme != Uri.UriSchemeHttps ||
                !parsedDownloadUrl.Host.Equals(
                    "github.com",
                    StringComparison.OrdinalIgnoreCase) ||
                !parsedDownloadUrl.AbsolutePath.StartsWith(
                    OfficialDownloadPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return new UpdateInfo(
                latestVersion.ToString(),
                notes,
                parsedDownloadUrl.AbsoluteUri,
                parsedReleaseUrl.AbsoluteUri);
        }

        return null;
    }

    private static string GetString(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out JsonElement value) &&
            value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? "";
        }

        return "";
    }
}
