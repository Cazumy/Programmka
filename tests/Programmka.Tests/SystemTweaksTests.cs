using NUnit.Framework;
using Programmka.Models;
using Programmka.Services;

namespace Programmka.Tests;

public sealed class SystemTweaksTests
{
    [TestCase(true, "off")]
    [TestCase(false, "on")]
    public async Task HibernationUsesPowercfgAndReadsBackState(bool disabled, string argument)
    {
        var readBack = false;
        await SystemTweaks.SetHibernationAsync(disabled, (exe, args) =>
        {
            Assert.That(exe, Is.EqualTo("powercfg.exe"));
            Assert.That(args, Is.EqualTo(new[] { "/hibernate", argument }));
            return Task.FromResult((0, ""));
        }, () =>
        {
            readBack = true;
            return disabled;
        });
        Assert.That(readBack, Is.True);
    }

    [TestCase(5, true)]
    [TestCase(0, false)]
    public async Task HibernationToggleRollsBackWhenCommandFailsOrStateDoesNotChange(int exitCode, bool reportedDisabled)
    {
        var process = new TaskCompletionSource<(int, string)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var changeFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var toggle = new ToggleAction("Выкл.", "Вкл.", false, value =>
            SystemTweaks.SetHibernationAsync(value, (_, _) => process.Task, () => reportedDisabled));
        toggle.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ToggleAction.CanChange) && toggle.CanChange)
                changeFinished.TrySetResult();
        };
        toggle.IsChecked = true;
        Assert.That(toggle.CanChange, Is.False);
        process.SetResult((exitCode, ""));
        await changeFinished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(toggle.IsChecked, Is.False);
            Assert.That(toggle.CanChange, Is.True);
            Assert.That(toggle.StatusText, Is.EqualTo("Вкл."));
        });
    }

    [TestCase(true, 0)]
    [TestCase(false, 1)]
    public void MousePreservesExistingThresholds(bool disabled, int expectedAcceleration)
    {
        int[] settings = [4, 12, 2];
        SystemTweaks.UpdateMouseAcceleration(settings, disabled);
        Assert.That(settings, Is.EqualTo(new[] { 4, 12, expectedAcceleration }));
    }

    [TestCase(true, 0x1FFu, 0x1FAu)]
    [TestCase(false, 0x1FAu, 0x1FFu)]
    public void StickyKeysOnlyChangesModeAndHotkey(bool disabled, uint flags, uint expectedFlags) =>
        Assert.That(SystemTweaks.UpdateStickyKeys(flags, disabled), Is.EqualTo(expectedFlags));
}
