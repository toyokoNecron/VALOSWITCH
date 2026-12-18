using System.Windows;
using System.Windows.Threading;
using ValoSwitch.Models;

namespace ValoSwitch.Views;

public partial class ResolutionConfirmWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _seconds = 15;
    public ResolutionConfirmWindow(ResolutionProfile profile)
    {
        InitializeComponent(); ModeText.Text = profile.ModeSummary;
        _timer.Tick += (_, _) => { _seconds--; TimerText.Text = $"Автовосстановление через {_seconds} сек."; if (_seconds <= 0) { _timer.Stop(); DialogResult = false; } };
        TimerText.Text = $"Автовосстановление через {_seconds} сек.";
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }
    private void Keep_Click(object sender, RoutedEventArgs e) { DialogResult = true; }
    private void Restore_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
}
