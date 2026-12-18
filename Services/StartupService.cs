using Microsoft.Win32;

namespace ValoSwitch.Services;

public sealed class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "VALOSWITCH";
    public bool IsEnabled()
    {
        try { using var key = Registry.CurrentUser.OpenSubKey(RunKey, false); return key?.GetValue(ValueName) is string; }
        catch { return false; }
    }
    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey, true);
        if (enabled) key.SetValue(ValueName, BuildCommand(false));
        else key.DeleteValue(ValueName, false);
    }
    public void UpdateMinimized(bool minimized)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
        if (key?.GetValue(ValueName) is string) key.SetValue(ValueName, BuildCommand(minimized));
    }
    private static string BuildCommand(bool minimized)
    {
        var path = Environment.ProcessPath ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "VALOSWITCH.exe";
        return $"\"{path}\"{(minimized ? " --minimized" : "")}";
    }
}
