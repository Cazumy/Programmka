using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using NUnit.Framework;
using Programmka.Services;

namespace Programmka.Tests;

public sealed class AppUpdaterTests
{
    private const string Releases = "https://github.com/Cazumy/Programmka/releases";
    private static readonly byte[] Payload = "test release binary"u8.ToArray();
    private static readonly Version NewVersion = new(AppUpdaterService.CurrentVersion.Major + 1, 0, 0);
    private static string DownloadUrl => $"{Releases}/download/v{NewVersion}/Programmka.exe";

    [Test]
    public async Task CurrentVersionDoesNotOfferUpdate()
    {
        using var client = new HttpClient(new ResponseHandler(_ =>
            Manifest(AppUpdaterService.DisplayVersion, $"{Releases}/download/v{AppUpdaterService.DisplayVersion}/Programmka.exe")));
        Assert.That(await new AppUpdaterService(client).CheckForUpdateAsync(), Is.Null);
    }

    [Test]
    public async Task LegacyManifestReturnsReleasePageWithoutChecksum()
    {
        using var client = new HttpClient(new ResponseHandler(_ => Manifest(NewVersion.ToString(), DownloadUrl)));
        var update = await new AppUpdaterService(client).CheckForUpdateAsync();
        Assert.That(update?.ReleasePage.AbsoluteUri, Is.EqualTo($"{Releases}/tag/v{NewVersion}"));
        Assert.That(update?.Sha256, Is.Null);
    }

    [Test]
    public void RejectsUnexpectedDownloadUrl()
    {
        using var client = new HttpClient(new ResponseHandler(_ =>
            Manifest(NewVersion.ToString(), "https://example.invalid/Programmka.exe")));
        Assert.ThrowsAsync<InvalidDataException>(async () => await new AppUpdaterService(client).CheckForUpdateAsync());
    }

    [TestCase("valid")]
    [TestCase("mismatch")]
    [TestCase("interrupted")]
    public async Task DownloadOnlyReplacesExistingFileAfterVerification(string scenario)
    {
        var hash = scenario == "mismatch" ? new string('0', 64) : Convert.ToHexString(SHA256.HashData(Payload));
        using var client = new HttpClient(new ResponseHandler(uri => uri.Host == "raw.githubusercontent.com"
            ? Manifest(NewVersion.ToString(), DownloadUrl, hash)
            : new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = scenario == "interrupted"
                    ? new StreamContent(new InterruptedStream())
                    : new ByteArrayContent(Payload)
            }));
        var updater = new AppUpdaterService(client);
        var update = await updater.CheckForUpdateAsync() ?? throw new AssertionException("Expected an update.");
        var directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N")));
        try
        {
            var destination = Path.Combine(directory.FullName, "Programmka.exe");
            var original = "existing executable"u8.ToArray();
            await File.WriteAllBytesAsync(destination, original);
            switch (scenario)
            {
                case "valid":
                    await updater.DownloadVerifiedAsync(update, destination);
                    break;
                case "mismatch":
                    Assert.ThrowsAsync<InvalidDataException>(() => updater.DownloadVerifiedAsync(update, destination));
                    break;
                default:
                    Assert.CatchAsync<IOException>(() => updater.DownloadVerifiedAsync(update, destination));
                    break;
            }

            Assert.That(await File.ReadAllBytesAsync(destination), Is.EqualTo(scenario == "valid" ? Payload : original));
            Assert.That(directory.GetFiles().Select(file => file.Name), Is.EqualTo(new[] { "Programmka.exe" }));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static HttpResponseMessage Manifest(string version, string downloadUrl, string? sha256 = null) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(new { version, downloadUrl, sha256 }) };

    private sealed class ResponseHandler(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request.RequestUri!));
    }

    private sealed class InterruptedStream : Stream
    {
        private bool _first = true;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (count == 0) return 0;
            if (!_first) throw new IOException("Connection interrupted.");
            _first = false;
            buffer[offset] = Payload[0];
            return 1;
        }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
