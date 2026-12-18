using System.Windows.Controls;
using System.Windows.Input;
using ValoSwitch.Models;
using ValoSwitch.ViewModels;

namespace ValoSwitch.Views;

public partial class HotkeysView : UserControl
{
    public HotkeysView() { InitializeComponent(); }
    private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var text = Capture(key);
        if (text is null) return;
        if (sender is not TextBox box || DataContext is not MainViewModel vm) return;
        box.Text = text;
        if (box.Tag?.ToString() == "Game") vm.GameHotkey = text; else vm.RestoreHotkey = text;
        vm.Save(); vm.RefreshHotkeys();
    }
    private void ProfileHotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var text = Capture(key);
        if (sender is not TextBox box || box.DataContext is not ResolutionProfile profile || DataContext is not MainViewModel vm) return;
        profile.Hotkey = text ?? ""; box.Text = profile.Hotkey; vm.Save(); vm.RefreshHotkeys();
    }
    private static string? Capture(Key key)
    {
        if (key == Key.Escape) return "";
        if (key is Key.None or Key.System or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return null;
        var parts = new List<string>();
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) parts.Add("Win");
        parts.Add(key.ToString()); return string.Join("+", parts);
    }
}
