using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace Programmka.Services;

internal sealed class AppUpdaterService(HttpClient client)
{
    private const string ManifestUrl = "https://raw.githubusercontent.com/Cazumy/Programmka/refs/heads/main/version.json";
    private const string ReleasesUrl = "https://github.com/Cazumy/Programmka/releases";

    public static Version CurrentVersion { get; } = typeof(AppUpdaterService).Assembly.GetName().Version!;
    public static string DisplayVersion => CurrentVersion.ToString(3);

    public async Task<UpdateInfo?> CheckForUpdateAsync()
    {
        var manifest = await client.GetFromJsonAsync<ReleaseManifest>(ManifestUrl);
        if (manifest is null || !Version.TryParse(manifest.Version, out var version) ||
            version.Build < 0 || version.Revision > 0)
            throw new InvalidDataException("Invalid release version.");

        var normalized = new Version(version.Major, version.Minor, version.Build, 0);
        if (normalized <= CurrentVersion)
            return null;

        var releasePage = new Uri($"{ReleasesUrl}/tag/v{version.ToString(3)}");
        var expectedDownload = $"{ReleasesUrl}/download/v{version.ToString(3)}/Programmka.exe";
        if (!string.Equals(manifest.DownloadUrl, expectedDownload, StringComparison.Ordinal))
            throw new InvalidDataException("Unexpected release download URL.");

        if (manifest.Sha256 is { } hash && (hash.Length != 64 || !hash.All(Uri.IsHexDigit)))
            throw new InvalidDataException("Invalid release checksum.");

        return new UpdateInfo(releasePage, new Uri(expectedDownload), manifest.Sha256);
    }

    public async Task DownloadVerifiedAsync(UpdateInfo update, string destination)
    {
        if (update.Sha256 is null)
            throw new InvalidOperationException("The release has no checksum.");

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var partialPath = destination + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            await using (var remote = await client.GetStreamAsync(update.DownloadUrl, timeout.Token))
            await using (var local = new FileStream(partialPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                await remote.CopyToAsync(local, timeout.Token);
                local.Position = 0;
                var hash = await SHA256.HashDataAsync(local, timeout.Token);
                if (!CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(update.Sha256)))
                    throw new InvalidDataException("Release checksum mismatch.");
            }

            File.Move(partialPath, destination, overwrite: true);
        }
        finally
        {
            try
            {
                File.Delete(partialPath);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                System.Diagnostics.Trace.TraceWarning("Could not remove partial update: {0}", error);
            }
        }
    }

    internal sealed record UpdateInfo(Uri ReleasePage, Uri DownloadUrl, string? Sha256);
    private sealed record ReleaseManifest(string? Version, string? DownloadUrl, string? Sha256);
}
