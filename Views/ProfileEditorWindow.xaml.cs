using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ValoSwitch.Models;
using ValoSwitch.Services;

namespace ValoSwitch.Views;

public sealed class ProfileEditorModel
{
    public ObservableCollection<DisplayMode> Modes { get; }
    public string Name { get; set; }
    public string Hotkey { get; set; }
    public bool IsGameProfile { get; set; }
    public DisplayMode? SelectedMode { get; set; }
    public Guid Id { get; }
    public ProfileEditorModel(IEnumerable<DisplayMode> modes, ResolutionProfile profile)
    {
        Modes = new ObservableCollection<DisplayMode>(modes);
        Id = profile.Id; Name = profile.Name; Hotkey = profile.Hotkey; IsGameProfile = profile.IsGameProfile;
        SelectedMode = Modes.FirstOrDefault(m => m.Width == profile.Width && m.Height == profile.Height && m.RefreshRate == profile.RefreshRate && m.BitsPerPixel == profile.BitsPerPixel);
    }
    public ResolutionProfile Build() => new() { Id = Id, Name = Name.Trim(), Hotkey = Hotkey.Trim(), IsGameProfile = IsGameProfile, Width = SelectedMode!.Width, Height = SelectedMode.Height, RefreshRate = SelectedMode.RefreshRate, BitsPerPixel = SelectedMode.BitsPerPixel, DisplayName = SelectedMode.DisplayName };
}

public partial class ProfileEditorWindow : Window
{
    public ResolutionProfile? Result { get; private set; }
    public ProfileEditorWindow(IEnumerable<DisplayMode> modes, ResolutionProfile profile)
    {
        InitializeComponent(); DataContext = new ProfileEditorModel(modes, profile);
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ProfileEditorModel model || string.IsNullOrWhiteSpace(model.Name) || model.SelectedMode is null) { MessageBox.Show("Укажите название профиля и поддерживаемый режим.", "VALOSWITCH", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        Result = model.Build(); DialogResult = true;
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape) { if (DataContext is ProfileEditorModel vm) vm.Hotkey = ""; HotkeyBox.Text = ""; return; }
        var parts = new List<string>();
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) parts.Add("Win");
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        parts.Add(key.ToString()); HotkeyBox.Text = string.Join("+", parts);
        if (DataContext is ProfileEditorModel vm2) vm2.Hotkey = HotkeyBox.Text;
    }
}
