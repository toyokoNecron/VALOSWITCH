using System.Text.Json.Serialization;

namespace ValoSwitch.Models;

public sealed class ResolutionProfile : System.ComponentModel.INotifyPropertyChanged
{
    private Guid _id = Guid.NewGuid();
    private string _name = "Новый профиль";
    private int _width, _height, _refreshRate;
    private int _bitsPerPixel = 32;
    private string _displayName = "";
    private bool _isGameProfile, _isModeAvailable;
    private string _hotkey = "";
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public Guid Id { get => _id; set => Set(ref _id, value); }
    public string Name { get => _name; set => Set(ref _name, value); }
    public int Width { get => _width; set => Set(ref _width, value); }
    public int Height { get => _height; set => Set(ref _height, value); }
    public int RefreshRate { get => _refreshRate; set => Set(ref _refreshRate, value); }
    public int BitsPerPixel { get => _bitsPerPixel; set => Set(ref _bitsPerPixel, value); }
    public string DisplayName { get => _displayName; set => Set(ref _displayName, value); }
    public bool IsGameProfile { get => _isGameProfile; set => Set(ref _isGameProfile, value); }
    [JsonIgnore] public bool IsModeAvailable { get => _isModeAvailable; set => Set(ref _isModeAvailable, value); }
    public string Hotkey { get => _hotkey; set => Set(ref _hotkey, value); }
    [JsonIgnore] public string ModeSummary => $"{Width} × {Height}  •  {(RefreshRate > 1 ? $"{RefreshRate} Гц" : "частота по умолчанию")}";
    private void Set<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value; PropertyChanged?.Invoke(this, new(name));
    }
    public ResolutionProfile Copy() => new() { Id = Id, Name = Name, Width = Width, Height = Height, RefreshRate = RefreshRate, BitsPerPixel = BitsPerPixel, DisplayName = DisplayName, IsGameProfile = IsGameProfile, IsModeAvailable = IsModeAvailable, Hotkey = Hotkey };
}

public enum PageKind { Home, Profiles, AmdScaling, Hotkeys, Startup, Settings, About }

public sealed class NavigationItem : System.ComponentModel.INotifyPropertyChanged
{
    public string Label { get; set; } = "";
    public string Glyph { get; set; } = "";
    public PageKind Page { get; set; }
    private bool _isSelected;
    public bool IsSelected { get => _isSelected; set { if (_isSelected == value) return; _isSelected = value; PropertyChanged?.Invoke(this, new(nameof(IsSelected))); } }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
}
