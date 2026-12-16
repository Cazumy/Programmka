using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Programmka.Services;

public static class SystemTweaks
{
    private const uint GetMouse = 0x0003;
    private const uint SetMouse = 0x0004;
    private const uint GetStickyKeys = 0x003A;
    private const uint SetStickyKeys = 0x003B;
    private const uint SaveAndNotify = 0x0003;
    private const uint StickyKeysOn = 0x0001;
    private const uint StickyKeysHotkey = 0x0004;

    public static bool CheckHibernation()
    {
        if (!GetPwrCapabilities(out var capabilities))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        return capabilities.HiberFilePresent == 0;
    }

    public static Task SetHibernationAsync(bool disabled) =>
        SetHibernationAsync(disabled, WindowsMaintenance.RunAsync, CheckHibernation);

    internal static async Task SetHibernationAsync(bool disabled,
        Func<string, string[], Task<(int ExitCode, string Output)>> run, Func<bool> isDisabled)
    {
        var result = await run("powercfg.exe", ["/hibernate", disabled ? "off" : "on"]).ConfigureAwait(false);
        if (result.ExitCode != 0 || isDisabled() != disabled)
            throw new InvalidOperationException($"Не удалось изменить состояние гибернации. Код powercfg: {result.ExitCode}.");
    }

    public static bool CheckMouseAcceleration() => ReadMouseSettings()[2] == 0;

    public static void SetMouseAcceleration(bool disabled)
    {
        var settings = ReadMouseSettings();
        UpdateMouseAcceleration(settings, disabled);
        if (!SystemParametersInfoMouse(SetMouse, 0, settings, SaveAndNotify))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public static bool CheckKeySticking() => (ReadStickyKeys().Flags & (StickyKeysOn | StickyKeysHotkey)) == 0;

    public static void SetKeySticking(bool disabled)
    {
        var settings = ReadStickyKeys();
        settings.Flags = UpdateStickyKeys(settings.Flags, disabled);
        if (!SystemParametersInfoStickyKeys(SetStickyKeys, settings.Size, ref settings, SaveAndNotify))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    internal static void UpdateMouseAcceleration(int[] settings, bool disabled) =>
        settings[2] = disabled ? 0 : 1;

    internal static uint UpdateStickyKeys(uint flags, bool disabled)
    {
        const uint mask = StickyKeysOn | StickyKeysHotkey;
        return disabled ? flags & ~mask : flags | mask;
    }

    private static int[] ReadMouseSettings()
    {
        var settings = new int[3];
        if (!SystemParametersInfoMouse(GetMouse, 0, settings, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        return settings;
    }

    private static StickyKeys ReadStickyKeys()
    {
        var settings = new StickyKeys { Size = (uint)Marshal.SizeOf<StickyKeys>() };
        if (!SystemParametersInfoStickyKeys(GetStickyKeys, settings.Size, ref settings, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        return settings;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StickyKeys
    {
        public uint Size;
        public uint Flags;
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfoMouse(uint action, uint parameter, [In, Out] int[] values, uint flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfoStickyKeys(uint action, uint parameter, ref StickyKeys values, uint flags);

    // SYSTEM_POWER_CAPABILITIES from the Windows SDK. Only HiberFilePresent is read.
    [StructLayout(LayoutKind.Explicit, Size = 76)]
    private struct PowerCapabilities
    {
        [FieldOffset(8)] public byte HiberFilePresent;
    }

    [DllImport("powrprof.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool GetPwrCapabilities(out PowerCapabilities capabilities);
}
