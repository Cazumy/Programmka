using NUnit.Framework;
using Programmka.Services;

namespace Programmka.Tests;

public sealed class SystemMaintenanceTests
{
    [Test]
    public async Task StartsSfcOnlyAfterDismCompletesSuccessfully()
    {
        var dism = new TaskCompletionSource<(int, string)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var commands = new List<string>();
        var maintenance = new SystemMaintenance((exe, args) =>
        {
            commands.Add(string.Join(' ', new[] { exe }.Concat(args)));
            return exe == "dism.exe" ? dism.Task : Task.FromResult((5, ""));
        });
        var status = new List<string>();
        var restore = maintenance.RestoreSystemFilesAsync(status.Add);

        Assert.That(commands, Is.EqualTo(new[] { "dism.exe /Online /Cleanup-Image /RestoreHealth" }));
        dism.SetResult((0, ""));
        Assert.That(await restore, Does.Contain("кодом 5"));
        Assert.That(commands, Has.Count.EqualTo(2));
        Assert.That(commands[1], Is.EqualTo("sfc.exe /scannow"));
        Assert.That(status, Has.Count.EqualTo(2));
    }

    [TestCase(3010, "Перезагрузите")]
    [TestCase(87, "кодом 87")]
    public async Task DoesNotStartSfcWhenDismNeedsAttention(int exitCode, string expectedStatus)
    {
        var commands = new List<string>();
        var maintenance = new SystemMaintenance((exe, _) =>
        {
            commands.Add(exe);
            return Task.FromResult((exitCode, ""));
        });

        Assert.That(await maintenance.RestoreSystemFilesAsync(_ => { }), Does.Contain(expectedStatus));
        Assert.That(commands, Is.EqualTo(new[] { "dism.exe" }));
    }

    [Test]
    public async Task ComponentStoreCommandsKeepUpdateRollbackAvailable()
    {
        var commands = new List<string>();
        var maintenance = new SystemMaintenance((exe, args) =>
        {
            commands.Add(string.Join(' ', new[] { exe }.Concat(args)));
            return Task.FromResult((0, ""));
        });

        await maintenance.AnalyzeComponentStoreAsync();
        await maintenance.CleanupComponentStoreAsync();

        Assert.That(commands, Is.EqualTo(new[]
        {
            "dism.exe /Online /Cleanup-Image /AnalyzeComponentStore",
            "dism.exe /Online /Cleanup-Image /StartComponentCleanup"
        }));
    }

    [TestCase(false, 0)]
    [TestCase(true, 1)]
    public void RecycleBinRequiresConfirmation(bool confirmed, int expectedCalls)
    {
        var calls = 0;
        Assert.That(TempCleanService.TryEmptyRecycleBin(confirmed, () => calls++), Is.EqualTo(confirmed));
        Assert.That(calls, Is.EqualTo(expectedCalls));
    }
}
