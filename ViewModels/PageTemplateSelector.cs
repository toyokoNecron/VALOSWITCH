using System.Windows;
using System.Windows.Controls;
using ValoSwitch.Models;

namespace ValoSwitch.ViewModels;

public sealed class PageTemplateSelector : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (Application.Current is null || item is not PageKind page) return base.SelectTemplate(item, container);
        var key = page switch
        {
            PageKind.Home => "HomePageTemplate", PageKind.Profiles => "ProfilesPageTemplate", PageKind.AmdScaling => "AmdPageTemplate",
            PageKind.Hotkeys => "HotkeysPageTemplate", PageKind.Startup => "StartupPageTemplate", PageKind.Settings => "SettingsPageTemplate", _ => "AboutPageTemplate"
        };
        return Application.Current.FindResource(key) as DataTemplate;
    }
}
