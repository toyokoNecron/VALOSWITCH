using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Input;

namespace ValoSwitch.Services;

[Flags]
public enum HotkeyModifiers : uint { None = 0, Alt = 1, Control = 2, Shift = 4, Windows = 8, NoRepeat = 0x4000 }

public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _actions = [];
    private int _nextId = 0x5100;
    public event Action<string>? RegistrationFailed;
    public event Action<string>? HotkeyTriggered;
    public HotkeyService(IntPtr hwnd)
    {
        _source = HwndSource.FromHwnd(hwnd) ?? throw new InvalidOperationException("Не удалось установить обработчик горячих клавиш.");
        _source.AddHook(WindowHook);
    }

    public void Clear()
    {
        foreach (var id in _actions.Keys.ToArray()) UnregisterHotKey(_source.Handle, id);
        _actions.Clear();
    }

    public void Register(string gesture, Action action)
    {
        if (string.IsNullOrWhiteSpace(gesture)) return;
        try
        {
            var (key, modifiers) = Parse(gesture);
            var id = _nextId++;
            if (!RegisterHotKey(_source.Handle, id, (uint)(modifiers | HotkeyModifiers.NoRepeat), KeyInterop.VirtualKeyFromKey(key)))
            {
                RegistrationFailed?.Invoke(gesture);
                return;
            }
            _actions.Add(id, () => { action(); HotkeyTriggered?.Invoke(gesture); });
        }
        catch { RegistrationFailed?.Invoke(gesture); }
    }

    public static (Key Key, HotkeyModifiers Modifiers) Parse(string text)
    {
        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) throw new FormatException("Пустая комбинация.");
        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1]) modifiers |= part.ToLowerInvariant() switch
        {
            "ctrl" or "control" => HotkeyModifiers.Control,
            "alt" => HotkeyModifiers.Alt,
            "shift" => HotkeyModifiers.Shift,
            "win" or "windows" => HotkeyModifiers.Windows,
            _ => throw new FormatException("Неизвестный модификатор.")
        };
        if (!Enum.TryParse<Key>(parts[^1], true, out var key) || key is Key.None or Key.System or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
            throw new FormatException("Неизвестная клавиша.");
        return (key, modifiers);
    }

    private IntPtr WindowHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && _actions.TryGetValue(wParam.ToInt32(), out var action)) { action(); handled = true; }
        return IntPtr.Zero;
    }
    public void Dispose() { Clear(); _source.RemoveHook(WindowHook); }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, int vk);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
