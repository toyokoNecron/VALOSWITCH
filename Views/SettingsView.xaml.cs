using System.Windows;
using System.Windows.Controls;

namespace ValoSwitch.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() { InitializeComponent(); }
    private void CheckUpdates_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Сервер обновлений не настроен для этой сборки.", "VALOSWITCH", MessageBoxButton.OK, MessageBoxImage.Information);
}
