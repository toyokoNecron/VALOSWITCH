using System.Text.Json.Serialization;

namespace ValoSwitch.Models;

public sealed class AppSettings
{
    public List<ResolutionProfile> Profiles { get; set; } = [];
    public Guid? GameProfileId { get; set; }
    public string GameHotkey { get; set; } = "F1";
    public string RestoreHotkey { get; set; } = "F2";
    public bool AutoSwitchEnabled { get; set; }
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public bool DecorativeAnimationsEnabled { get; set; } = true;
    public string SelectedPage { get; set; } = "Home";
    [JsonIgnore] public string? ActiveProfileName { get; set; }
}

public sealed record RecoveryState(string DisplayName, int Width, int Height, int RefreshRate, int BitsPerPixel);

public sealed record AmdScalingSnapshot(bool? GpuScalingEnabled, string? ScalingMode, string Detail);
