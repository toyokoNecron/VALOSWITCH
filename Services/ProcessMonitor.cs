using System.Diagnostics;
using System.Windows.Threading;

namespace ValoSwitch.Services;

public sealed class ProcessMonitor : IDisposable
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _running;
    public event Action<bool>? GameStateChanged;
    public ProcessMonitor() { _timer.Tick += (_, _) => Poll(); }
    public void Start() { Poll(); _timer.Start(); }
    private void Poll()
    {
        bool active;
        try { active = HasProcess("VALORANT-Win64-Shipping") || HasProcess("VALORANT"); }
        catch { active = false; }
        if (active == _running) return;
        _running = active;
        GameStateChanged?.Invoke(active);
    }
    private static bool HasProcess(string name)
    {
        var processes = Process.GetProcessesByName(name);
        try { return processes.Length > 0; }
        finally { foreach (var process in processes) process.Dispose(); }
    }
    public void Dispose() => _timer.Stop();
}
