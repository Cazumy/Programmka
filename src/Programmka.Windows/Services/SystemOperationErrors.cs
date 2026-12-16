using System;
using System.Diagnostics;

namespace Programmka.Services;

public static class SystemOperationErrors
{
    public static event Action<Exception>? Failed;

    internal static void Report(Exception error)
    {
        Trace.TraceError("{0}", error);
        Failed?.Invoke(error);
    }
}
