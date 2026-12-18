using System.Drawing;
using System.Collections.Specialized;
using System.Windows;
using ValoSwitch.Models;
using ValoSwitch.ViewModels;
using Forms = System.Windows.Forms;

namespace ValoSwitch.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Window _window;
    private readonly MainViewModel _vm;
    private Icon? _trayIcon;
    public TrayService(Window window, MainViewModel vm)
    {
        _window = window; _vm = vm;
        try { _trayIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? ""); } catch { }
        _icon = new Forms.NotifyIcon { Text = "VALOSWITCH — Resolution & Display Manager", Visible = true, Icon = _trayIcon ?? SystemIcons.Application, ContextMenuStrip = BuildMenu() };
        _icon.DoubleClick += (_, _) => window.Dispatcher.Invoke(() => ((MainWindow)window).ShowFromTray());
        _vm.Profiles.CollectionChanged += Profiles_CollectionChanged;
    }
    private void Profiles_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => _window.Dispatcher.Invoke(() => { var oldMenu = _icon.ContextMenuStrip; _icon.ContextMenuStrip = BuildMenu(); oldMenu?.Dispose(); });
    private Forms.ContextMenuStrip BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Открыть VALOSWITCH", null, (_, _) => _window.Dispatcher.Invoke(() => ((MainWindow)_window).ShowFromTray()));
        var profiles = new Forms.ToolStripMenuItem("Применить профиль");
        foreach (var profile in _vm.Profiles)
        {
            var item = new Forms.ToolStripMenuItem($"{profile.Name} — {profile.Width}×{profile.Height}") { Enabled = _vm.IsProfileSupported(profile) };
            item.Click += (_, _) => _window.Dispatcher.Invoke(() => _vm.ApplyProfileCommand.Execute(profile));
            profiles.DropDownItems.Add(item);
        }
        menu.Items.Add(profiles);
        menu.Items.Add("Вернуть исходное разрешение", null, (_, _) => _window.Dispatcher.Invoke(() => _vm.RestoreCommand.Execute(null)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => _window.Dispatcher.Invoke(() => ((MainWindow)_window).RequestExit()));
        return menu;
    }
    public void Dispose() { _vm.Profiles.CollectionChanged -= Profiles_CollectionChanged; _icon.Visible = false; _icon.Dispose(); _trayIcon?.Dispose(); }
}
