namespace ValoSwitch.Models;

public sealed record DisplayMode(int Width, int Height, int RefreshRate, int BitsPerPixel, string DisplayName)
{
    public string Resolution => $"{Width} × {Height}";
    public string RefreshLabel => RefreshRate > 1 ? $"{RefreshRate} Гц" : "частота по умолчанию";
    public string Summary => $"{Resolution}  •  {RefreshLabel}";
    public override string ToString() => Summary;
}
