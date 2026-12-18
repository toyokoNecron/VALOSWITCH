using System.Windows.Controls;
using System.Windows;

namespace ValoSwitch.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        JettPortrait.Source = AssetImageLoader.Load("jett-reference.png");
    }
    private void OpenProfileMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: { } menu } button) { menu.PlacementTarget = button; menu.IsOpen = true; }
    }
}
