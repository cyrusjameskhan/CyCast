using System.Runtime.InteropServices;

namespace CyCast;

internal static class NativeMethods
{
    private const string WindowTitle = "CyCast";

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private const int SwRestore = 9;

    public static bool ActivateExistingWindow()
    {
        var handle = FindWindow(null, WindowTitle);
        if (handle == IntPtr.Zero)
        {
            return false;
        }

        ShowWindow(handle, SwRestore);
        return SetForegroundWindow(handle);
    }
}
