using System;
using System.Threading.Tasks;

namespace Programmka.Services;

internal sealed class SystemMaintenance(Func<string, string[], Task<(int ExitCode, string Output)>> run)
{
    public async Task<string> RestoreSystemFilesAsync(Action<string> report)
    {
        report("DISM восстанавливает хранилище компонентов...");
        var dism = await RunDismAsync("/RestoreHealth");
        if (dism.ExitCode == 3010)
            return "DISM завершился. Перезагрузите Windows перед проверкой SFC.";
        if (dism.ExitCode != 0)
            return $"DISM завершился с кодом {dism.ExitCode}. SFC не запускался.";

        report("SFC проверяет системные файлы...");
        var sfc = await run("sfc.exe", ["/scannow"]);
        return $"SFC завершился с кодом {sfc.ExitCode}. Подробности в журнале.";
    }

    public Task<(int ExitCode, string Output)> AnalyzeComponentStoreAsync() =>
        RunDismAsync("/AnalyzeComponentStore");

    public Task<(int ExitCode, string Output)> CleanupComponentStoreAsync() =>
        RunDismAsync("/StartComponentCleanup");

    private Task<(int ExitCode, string Output)> RunDismAsync(string operation) =>
        run("dism.exe", ["/Online", "/Cleanup-Image", operation]);
}
