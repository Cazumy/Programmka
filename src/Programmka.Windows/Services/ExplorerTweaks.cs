using Microsoft.Win32;
using System;

namespace Programmka.Services
{
    public static class ExplorerTweaks
    {
        public static void SetDiskDuplicate(bool value)
        {
            const string subkey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace\DelegateFolders";
            const string dir = "{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}";
            if (value)
            {
                RegeditService.DeleteSubkey(subkey, dir);
            }
            else
            {
                const string key = "Removable Drives";
                RegeditService.CreateReg<String>(RegistryHive.LocalMachine, subkey, key, dir);
            }
        }
        public static bool CheckDuplicate()
        {
            const string subkey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace\DelegateFolders\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}";
            return Registry.LocalMachine.OpenSubKey(subkey) == null;
        }
        public static void SetQuickAccess(bool value)
        {
            const string subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer";
            const string key = "HubMode";
            if (value)
            {
                RegeditService.CreateReg(RegistryHive.LocalMachine, subKey, key, value: "1");
            }
            else
            {
                RegeditService.DeleteReg(RegistryHive.LocalMachine, subKey, key);
            }
        }
        public static bool CheckQuickAccess()
        {
            const string subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", key = "HubMode";
            return RegeditService.ContainsReg(RegistryHive.LocalMachine, subKey, key);
        }
        public static void SetObjects3D(bool value)
        {
            if (value)
            {
                const string subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\"; const string dir = "{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}";
                RegeditService.DeleteSubkey(subKey, dir);
            }
            else
            {
                const string subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}";
                RegeditService.CreateSubkey(subKey);
            }
        }
        public static bool Check3DObjects()
        {
            const string subkey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}";
            return Registry.LocalMachine.OpenSubKey(subkey) == null;
        }
        public static async void SetNetworkIcon(bool value)
        {
            if (value)
            {
                var commands = new[]
                {
                    "reg add \"HKCU\\Software\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0940064\" /f >nul 2>&1",
                    "reg add \"HKCU\\Software\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /t REG_DWORD /d \"0\" /f >nul 2>&1",
                    "reg add \"HKCU\\Software\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0940064\" /f >nul",
                    "reg add \"HKCU\\Software\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /t REG_DWORD /d \"0\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg add \"HKLM\\SOFTWARE\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0040064\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg delete \"HKLM\\SOFTWARE\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg add \"HKLM\\SOFTWARE\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0040064\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg delete \"HKLM\\SOFTWARE\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /f >nul 2>&1",
                };
                await WinCmdService.RunInCMD(commands);
            }
            else
            {
                var commands = new[]
                {
                    "reg add \"HKCU\\Software\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0040064\" /f >nul 2>&1",
                    "reg delete \"HKCU\\Software\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /f >nul 2>&1",
                    "reg add \"HKCU\\Software\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0040064\" /f >nul",
                    "reg delete \"HKCU\\Software\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg add \"HKLM\\SOFTWARE\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0940064\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg delete \"HKLM\\SOFTWARE\\Classes\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg add \"HKLM\\SOFTWARE\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\ShellFolder\" /v \"Attributes\" /t REG_DWORD /d \"0xb0940064\" /f >nul 2>&1",
                    "TI.exe cmd.exe /c reg delete \"HKLM\\SOFTWARE\\Classes\\WOW6432Node\\CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\" /v \"System.IsPinnedtoNameSpaceTree\" /f >nul 2>&1",
                };
                await WinCmdService.RunInCMD(commands);
            }
        }
        public static bool CheckNetworkIcon()
        {
            bool attributes = RegeditService.ContainsRegValue(RegistryHive.CurrentUser, @"SOFTWARE\Classes\CLSID\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\ShellFolder", "Attributes", 0xb0940064U);
            const string subkey = @"SOFTWARE\Classes\CLSID\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}"; const string key = "System.IsPinnedtoNameSpaceTree";
            return !(!attributes && !RegeditService.ContainsRegValue<int>(RegistryHive.CurrentUser, subkey, key));
        }
        public static void SetFileExtensions(bool value)
        {
            const string subkey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
            const string key = "HideFileExt";
            if (value)
            {
                RegeditService.CreateReg(RegistryHive.CurrentUser, subkey, key, value: 0);
            }
            else
            {
                const int iValue = 1;
                RegeditService.CreateReg(RegistryHive.CurrentUser, subkey, key, value: iValue);
            }
        }
        public static bool CheckFileExtensions()
        {
            const string subkey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
            const string key = "HideFileExt";
            return RegeditService.ContainsRegValue(RegistryHive.CurrentUser, subkey, key, 0);
        }
    }
}
