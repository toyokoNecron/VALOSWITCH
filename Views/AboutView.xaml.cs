using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ValoSwitch.Views;

public partial class AboutView : UserControl
{
    public AboutView() { InitializeComponent(); AboutLogo.Source = AssetImageLoader.Load("valoswitch.png"); }
    private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch { }
        e.Handled = true;
    }
}
