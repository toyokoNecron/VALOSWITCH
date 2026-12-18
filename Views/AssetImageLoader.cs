using System.Reflection;
using System.Windows.Media.Imaging;

namespace ValoSwitch.Views;

internal static class AssetImageLoader
{
    public static BitmapImage? Load(string fileName)
    {
        var resourceName = Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith($"Assets.{fileName}", StringComparison.OrdinalIgnoreCase));
        if (resourceName is null) return null;

        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        if (stream is null) return null;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
