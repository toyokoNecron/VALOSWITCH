using System.ComponentModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using ValoSwitch.Models;
using ValoSwitch.Services;
using ValoSwitch.ViewModels;
using ValoSwitch.Views;

namespace ValoSwitch;

public partial class MainWindow : Window
{
    private HotkeyService? _hotkeys;
    private TrayService? _tray;
    private bool _allowClose;
    private Storyboard? _ambientStoryboard;
    private Storyboard? _pageStoryboard;
    private MainViewModel ViewModel => (MainViewModel)DataContext;

    public MainWindow() { InitializeComponent(); }
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        HeaderLogo.Source = AssetImageLoader.Load("valoswitch.png");
        FooterLogo.Source = AssetImageLoader.Load("valoswitch.png");
        _hotkeys = new HotkeyService(new WindowInteropHelper(this).Handle);
        _hotkeys.RegistrationFailed += key => Dispatcher.Invoke(() => ViewModel.StatusText = $"Горячая клавиша {key} занята другим приложением или конфликтует.");
        ViewModel.HotkeysChanged += RegisterHotkeys;
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(MainViewModel.GameHotkey) or nameof(MainViewModel.RestoreHotkey)) RegisterHotkeys();
            if (args.PropertyName == nameof(MainViewModel.CurrentPage)) AnimatePageTransition();
            if (args.PropertyName == nameof(MainViewModel.DecorativeAnimationsEnabled)) SetMotionEnabled(ViewModel.DecorativeAnimationsEnabled);
        };
        ViewModel.Profiles.CollectionChanged += (_, _) => RegisterHotkeys();
        RegisterHotkeys();
        _tray = new TrayService(this, ViewModel);
        SetMotionEnabled(ViewModel.DecorativeAnimationsEnabled);
        if (Environment.GetCommandLineArgs().Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase)) || ViewModel.StartMinimized) { WindowState = WindowState.Minimized; Hide(); }
    }
    private void RegisterHotkeys()
    {
        if (_hotkeys is null) return;
        _hotkeys.Clear();
        _hotkeys.Register(ViewModel.RestoreHotkey, () => ViewModel.OnHotkey(ViewModel.RestoreHotkey));
        if (ViewModel.GameProfile is not null) _hotkeys.Register(ViewModel.GameHotkey, () => ViewModel.OnHotkey(ViewModel.GameHotkey));
        foreach (var profile in ViewModel.Profiles.Where(p => !string.IsNullOrWhiteSpace(p.Hotkey) && !string.Equals(p.Hotkey, ViewModel.GameHotkey, StringComparison.OrdinalIgnoreCase) && !string.Equals(p.Hotkey, ViewModel.RestoreHotkey, StringComparison.OrdinalIgnoreCase))) _hotkeys.Register(profile.Hotkey, () => ViewModel.OnHotkey(profile.Hotkey));
    }
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) { if (e.ClickCount == 2) Maximize_Click(sender, e); else DragMove(); }
    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            _ambientStoryboard?.Stop(this);
            if (ViewModel.MinimizeToTray) Hide();
        }
        else SetMotionEnabled(ViewModel.DecorativeAnimationsEnabled);
    }
    public void ShowFromTray() { Show(); WindowState = WindowState.Normal; Activate(); }
    public void RequestExit() { _allowClose = true; Close(); }
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_allowClose)
        {
            if (ViewModel.MinimizeToTray) { e.Cancel = true; Hide(); return; }
            _allowClose = true;
        }
        ViewModel.Shutdown(); _hotkeys?.Dispose(); _tray?.Dispose();
    }

    private void SetMotionEnabled(bool enabled)
    {
        _ambientStoryboard?.Stop(this);
        _pageStoryboard?.Stop(this);
        PageHost.Opacity = 1;
        if (PageHost.RenderTransform is System.Windows.Media.TranslateTransform pageTransform) pageTransform.Y = 0;
        if (!enabled || WindowState == WindowState.Minimized || !IsLoaded)
        {
            GlowOrbA.Opacity = 0.28;
            GlowOrbB.Opacity = 0.16;
            return;
        }

        _ambientStoryboard = new Storyboard();
        AddAmbientAnimation(_ambientStoryboard, GlowOrbA, "Opacity", 0.22, 0.42, 18);
        AddAmbientAnimation(_ambientStoryboard, GlowOrbA, "(UIElement.RenderTransform).(TranslateTransform.X)", -12, 12, 24);
        AddAmbientAnimation(_ambientStoryboard, GlowOrbB, "Opacity", 0.12, 0.27, 21);
        AddAmbientAnimation(_ambientStoryboard, GlowOrbB, "(UIElement.RenderTransform).(TranslateTransform.Y)", 10, -10, 27);
        _ambientStoryboard.Begin(this, true);
    }

    private void AnimatePageTransition()
    {
        _pageStoryboard?.Stop(this);
        if (!ViewModel.DecorativeAnimationsEnabled)
        {
            PageHost.Opacity = 1;
            if (PageHost.RenderTransform is System.Windows.Media.TranslateTransform transform) transform.Y = 0;
            return;
        }
        _pageStoryboard = new Storyboard();
        var opacity = new DoubleAnimation(0.35, 1, TimeSpan.FromMilliseconds(480)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(opacity, PageHost);
        Storyboard.SetTargetProperty(opacity, new PropertyPath(UIElement.OpacityProperty));
        _pageStoryboard.Children.Add(opacity);
        var slide = new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(480)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(slide, PageHost);
        Storyboard.SetTargetProperty(slide, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
        _pageStoryboard.Children.Add(slide);
        _pageStoryboard.Begin(this, true);
    }

    private static void AddAmbientAnimation(Storyboard storyboard, UIElement target, string property, double from, double to, int seconds)
    {
        var animation = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, new PropertyPath(property));
        storyboard.Children.Add(animation);
    }
}
