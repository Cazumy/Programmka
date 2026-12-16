using System;
using System.Runtime.InteropServices;

namespace Programmka.Services;

public static class TempCleanService
{
    private const uint NoConfirmation = 0x00000001;

    public static bool TryEmptyRecycleBin(IntPtr owner, bool confirmed) =>
        TryEmptyRecycleBin(confirmed, () => EmptyRecycleBin(owner));

    internal static bool TryEmptyRecycleBin(bool confirmed, Action empty)
    {
        if (!confirmed) return false;
        empty();
        return true;
    }

    private static void EmptyRecycleBin(IntPtr owner)
    {
        int result = SHEmptyRecycleBin(owner, null, NoConfirmation);
        Marshal.ThrowExceptionForHR(result);
    }

    [DllImport("shell32.dll", EntryPoint = "SHEmptyRecycleBinW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHEmptyRecycleBin(IntPtr owner, string? rootPath, uint flags);
}
