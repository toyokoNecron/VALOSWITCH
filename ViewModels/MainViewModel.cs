using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using ValoSwitch.Models;
using ValoSwitch.Services;
using ValoSwitch.Views;

namespace ValoSwitch.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly DisplayService _display;
    private readonly SettingsService _settingsService;
    private readonly StartupService _startup = new();
    private readonly ProcessMonitor _processMonitor = new();
    private readonly string _logPath;
    private readonly DispatcherTimer _displayTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly DispatcherTimer _amdTimer = new() { Interval = TimeSpan.FromSeconds(15) };
    private RecoveryState? _sessionOriginal;
    private DisplayMode? _currentMode;
    private ResolutionProfile? _selectedProfile;
    private PageKind _currentPage;
    private string _statusText = "Приложение готово";
    private bool _isGameRunning;
    private bool _autoSwitchEnabled;
    private bool _startWithWindows;
    private bool _startMinimized;
    private bool _minimizeToTray = true;
    private bool _decorativeAnimationsEnabled = true;
    private bool _isBusy;
    private string _gameHotkey = "F1";
    private string _restoreHotkey = "F2";
    private string _amdGpuText = "Не удалось определить";
    private string _amdModeText = "Не удалось определить";
    private string _amdDetail = "";
    private ResolutionProfile? _gameProfile;

    public ObservableCollection<ResolutionProfile> Profiles { get; } = [];
    public ObservableCollection<DisplayMode> SupportedModes { get; } = [];
    public ObservableCollection<NavigationItem> NavigationItems { get; } = [];
    public event Action? HotkeysChanged;
    public RelayCommand NavigateCommand { get; }
    public RelayCommand ApplyProfileCommand { get; }
    public RelayCommand EditProfileCommand { get; }
    public RelayCommand DeleteProfileCommand { get; }
    public RelayCommand SetGameProfileCommand { get; }
    public RelayCommand AddProfileCommand { get; }
    public RelayCommand RestoreCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public MainViewModel(DisplayService display, SettingsService settingsService, string logPath)
    {
        _display = display; _settingsService = settingsService; _logPath = logPath;
        var saved = settingsService.Load();
        _autoSwitchEnabled = saved.AutoSwitchEnabled;
        _startWithWindows = _startup.IsEnabled();
        _startMinimized = saved.StartMinimized;
        _minimizeToTray = saved.MinimizeToTray;
        _decorativeAnimationsEnabled = saved.DecorativeAnimationsEnabled;
        _gameHotkey = saved.GameHotkey; _restoreHotkey = saved.RestoreHotkey;
        if (Enum.TryParse<PageKind>(saved.SelectedPage, out var savedPage)) _currentPage = savedPage;

        SupportedModes = new ObservableCollection<DisplayMode>(_display.GetSupportedModes());
        var current = _display.GetCurrentMode();
        if (current is not null && !SupportedModes.Any(m => SameMode(m, current))) SupportedModes.Add(current);
        foreach (var profile in saved.Profiles) Profiles.Add(profile);
        if (Profiles.Count == 0) CreateDefaultProfiles(current);
        if (Profiles.Count > 0 && !Profiles.Any(p => p.IsGameProfile)) Profiles[0].IsGameProfile = true;
        foreach (var profile in Profiles) profile.IsModeAvailable = IsProfileSupported(profile);
        _gameProfile = Profiles.FirstOrDefault(p => p.Id == saved.GameProfileId && IsProfileSupported(p)) ?? Profiles.FirstOrDefault(p => p.IsGameProfile && IsProfileSupported(p)) ?? Profiles.FirstOrDefault(IsProfileSupported) ?? Profiles.FirstOrDefault();
        if (_gameProfile is not null) { foreach (var profile in Profiles) profile.IsGameProfile = profile.Id == _gameProfile.Id; }

        NavigationItems.Add(new() { Label = "Главная", Glyph = "⌂", Page = PageKind.Home });
        NavigationItems.Add(new() { Label = "Профили", Glyph = "▣", Page = PageKind.Profiles });
        NavigationItems.Add(new() { Label = "AMD Scaling", Glyph = "◩", Page = PageKind.AmdScaling });
        NavigationItems.Add(new() { Label = "Горячие клавиши", Glyph = "⌨", Page = PageKind.Hotkeys });
        NavigationItems.Add(new() { Label = "Автозапуск", Glyph = "⟲", Page = PageKind.Startup });
        NavigationItems.Add(new() { Label = "Настройки", Glyph = "⚙", Page = PageKind.Settings });
        NavigationItems.Add(new() { Label = "О программе", Glyph = "ⓘ", Page = PageKind.About });
        SelectPage(_currentPage);

        NavigateCommand = new RelayCommand(p => { if (p is PageKind page) SelectPage(page); });
        ApplyProfileCommand = new RelayCommand(p => { if (p is ResolutionProfile profile) _ = ApplyProfileAsync(profile, true); }, p => p is ResolutionProfile profile && IsProfileSupported(profile) && !IsBusy);
        EditProfileCommand = new RelayCommand(p => { if (p is ResolutionProfile profile) EditProfile(profile); });
        DeleteProfileCommand = new RelayCommand(p => { if (p is ResolutionProfile profile) DeleteProfile(profile); }, p => p is ResolutionProfile profile && Profiles.Count > 1);
        SetGameProfileCommand = new RelayCommand(p => { if (p is ResolutionProfile profile) SetGameProfile(profile); }, p => p is ResolutionProfile profile && IsProfileSupported(profile));
        AddProfileCommand = new RelayCommand(_ => AddProfile(), _ => SupportedModes.Count > 0);
        RestoreCommand = new RelayCommand(_ => RestoreOriginal());
        RefreshCommand = new RelayCommand(_ => RefreshHardware());

        var recovered = _settingsService.ReadRecovery();
        if (recovered is not null)
        {
            if (_display.TryRestore(recovered)) { _settingsService.ClearRecovery(); _statusText = "После предыдущего завершения восстановлен исходный режим"; AppLog.Info(_logPath, "Восстановлен режим из crash-recovery marker."); }
            else _statusText = "Не удалось восстановить исходный режим. Проверьте режим дисплея.";
        }
        RefreshCurrentMode(); ReadAmdScaling(); Save();
        _displayTimer.Tick += (_, _) => RefreshCurrentMode(); _displayTimer.Start();
        _amdTimer.Tick += (_, _) => ReadAmdScaling(); _amdTimer.Start();
        _processMonitor.GameStateChanged += OnGameStateChanged; _processMonitor.Start();
    }

    public PageKind CurrentPage { get => _currentPage; private set => Set(ref _currentPage, value); }
    public string PageTitle => CurrentPage switch { PageKind.Home => "Добро пожаловать", PageKind.Profiles => "Профили разрешения", PageKind.AmdScaling => "AMD Scaling", PageKind.Hotkeys => "Горячие клавиши", PageKind.Startup => "Автозапуск", PageKind.Settings => "Настройки", _ => "О программе" };
    public string StatusText { get => _statusText; set => Set(ref _statusText, value); }
    public string CurrentModeText => _currentMode?.Resolution ?? "Не удалось определить";
    public string CurrentRefreshText => _currentMode?.RefreshLabel ?? "—";
    public string PrimaryDisplayText => _display.PrimaryDisplayText;
    public string ActiveProfileText => _selectedProfile?.Name ?? "Исходный / пользовательский режим";
    public string GameProfileText => GameProfile?.Name ?? "Не выбран";
    public bool IsGameRunning { get => _isGameRunning; private set { if (Set(ref _isGameRunning, value)) { Changed(nameof(GameStateText)); Changed(nameof(GameStateColor)); } } }
    public string GameStateText => IsGameRunning ? "VALORANT запущен" : "Ожидание VALORANT";
    public string GameStateColor => IsGameRunning ? "#FF28D69B" : "#FF9F98BA";
    public bool AutoSwitchEnabled { get => _autoSwitchEnabled; set { if (Set(ref _autoSwitchEnabled, value)) { Save(); Changed(nameof(AutoSwitchText)); if (value && IsGameRunning) OnGameStateChanged(true); else if (!value && IsGameRunning && _sessionOriginal is not null) RestoreAutoBaseline("Автопереключение отключено — исходный режим восстановлен."); } } }
    public string AutoSwitchText => AutoSwitchEnabled ? "Автопереключение включено" : "Автопереключение выключено";
    public bool StartWithWindows { get => _startWithWindows; set { if (Set(ref _startWithWindows, value)) { try { _startup.SetEnabled(value); if (value) _startup.UpdateMinimized(StartMinimized); Save(); } catch (Exception ex) { AppLog.Write(_logPath, ex); Set(ref _startWithWindows, !value, nameof(StartWithWindows)); StatusText = "Не удалось изменить запись автозапуска."; } } } }
    public bool StartMinimized { get => _startMinimized; set { if (Set(ref _startMinimized, value)) { if (StartWithWindows) { try { _startup.UpdateMinimized(value); } catch (Exception ex) { AppLog.Write(_logPath, ex); } } Save(); } } }
    public bool MinimizeToTray { get => _minimizeToTray; set { if (Set(ref _minimizeToTray, value)) Save(); } }
    public bool DecorativeAnimationsEnabled { get => _decorativeAnimationsEnabled; set { if (Set(ref _decorativeAnimationsEnabled, value)) Save(); } }
    public bool IsBusy { get => _isBusy; private set { if (Set(ref _isBusy, value)) ApplyProfileCommand?.Refresh(); } }
    public string GameHotkey { get => _gameHotkey; set { if (Set(ref _gameHotkey, value)) { Save(); Changed(nameof(HotkeySummary)); } } }
    public string RestoreHotkey { get => _restoreHotkey; set { if (Set(ref _restoreHotkey, value)) { Save(); Changed(nameof(HotkeySummary)); } } }
    public string HotkeySummary => $"{GameHotkey} — игровой профиль    •    {RestoreHotkey} — исходный режим";
    public string AmdGpuText { get => _amdGpuText; private set => Set(ref _amdGpuText, value); }
    public string AmdModeText { get => _amdModeText; private set => Set(ref _amdModeText, value); }
    public string AmdDetail { get => _amdDetail; private set => Set(ref _amdDetail, value); }
    public ResolutionProfile? GameProfile { get => _gameProfile; set { if (value is null) return; if (!IsProfileSupported(value)) { StatusText = "Выберите игровой профиль, доступный на этом мониторе."; return; } SetGameProfile(value); } }
    public ResolutionProfile? SelectedProfile { get => _selectedProfile; set => Set(ref _selectedProfile, value); }
    public bool IsProfileSupported(ResolutionProfile profile) => SupportedModes.Any(m => m.Width == profile.Width && m.Height == profile.Height && m.RefreshRate == profile.RefreshRate && (profile.BitsPerPixel <= 0 || m.BitsPerPixel == profile.BitsPerPixel));

    public void RefreshHardware()
    {
        SupportedModes.Clear(); foreach (var mode in _display.GetSupportedModes()) SupportedModes.Add(mode);
        foreach (var profile in Profiles) profile.IsModeAvailable = IsProfileSupported(profile);
        ApplyProfileCommand.Refresh();
        SetGameProfileCommand.Refresh();
        RefreshCurrentMode(); ReadAmdScaling(); StatusText = $"Найдено режимов дисплея: {SupportedModes.Count}";
    }

    public void OnHotkey(string gesture)
    {
        if (string.Equals(gesture, RestoreHotkey, StringComparison.OrdinalIgnoreCase)) { RestoreOriginal(); return; }
        if (GameProfile is not null && string.Equals(gesture, GameHotkey, StringComparison.OrdinalIgnoreCase)) { _ = ApplyProfileAsync(GameProfile, false); return; }
        var profile = Profiles.FirstOrDefault(p => string.Equals(p.Hotkey, gesture, StringComparison.OrdinalIgnoreCase));
        if (profile is not null) _ = ApplyProfileAsync(profile, false);
    }

    public void RefreshHotkeys() => HotkeysChanged?.Invoke();

    public void Save()
    {
        try { _settingsService.Save(new AppSettings { Profiles = Profiles.Select(p => p.Copy()).ToList(), GameProfileId = GameProfile?.Id, GameHotkey = GameHotkey, RestoreHotkey = RestoreHotkey, AutoSwitchEnabled = AutoSwitchEnabled, StartWithWindows = StartWithWindows, StartMinimized = StartMinimized, MinimizeToTray = MinimizeToTray, DecorativeAnimationsEnabled = DecorativeAnimationsEnabled, SelectedPage = CurrentPage.ToString() }); }
        catch (Exception ex) { AppLog.Write(_logPath, ex); StatusText = "Не удалось сохранить настройки. Подробности записаны в журнал."; }
    }

    public void Shutdown()
    {
        _displayTimer.Stop(); _amdTimer.Stop(); _processMonitor.Dispose();
        var recoveryNeeded = IsGameRunning && _sessionOriginal is not null && !_display.TryRestore(_sessionOriginal);
        if (!recoveryNeeded) _settingsService.ClearRecovery();
    }

    private void SelectPage(PageKind page)
    {
        CurrentPage = page;
        foreach (var item in NavigationItems) item.IsSelected = item.Page == page;
        Changed(nameof(PageTitle)); Save();
    }

    private void CreateDefaultProfiles(DisplayMode? current)
    {
        if (current is null) return;
        AddDefault("Рабочий стол", current, false);
        AddAvailableExample("VALORANT 4:3", 1280, 960);
        AddAvailableExample("VALORANT 4:3", 1440, 1080);
        AddAvailableExample("VALORANT 5:4", 1280, 1024);
        if (!Profiles.Any(p => p.Width == 1280 && p.Height == 960))
        {
            var safe = Profiles.FirstOrDefault(p => p.Width != current.Width || p.Height != current.Height) ?? Profiles[0];
            safe.IsGameProfile = true;
        }
        else Profiles.First(p => p.Width == 1280 && p.Height == 960).IsGameProfile = true;
    }
    private void AddAvailableExample(string name, int width, int height)
    {
        var mode = SupportedModes.FirstOrDefault(m => m.Width == width && m.Height == height);
        if (mode is not null) AddDefault(name, mode, false);
    }
    private void AddDefault(string name, DisplayMode mode, bool game) => Profiles.Add(new ResolutionProfile { Name = name, Width = mode.Width, Height = mode.Height, RefreshRate = mode.RefreshRate, BitsPerPixel = mode.BitsPerPixel, DisplayName = mode.DisplayName, IsGameProfile = game });

    private Task ApplyProfileAsync(ResolutionProfile profile, bool askToKeep)
    {
        if (!IsProfileSupported(profile)) { StatusText = "Этот режим отсутствует в списке режимов основного монитора."; return Task.CompletedTask; }
        if (IsBusy) return Task.CompletedTask;
        IsBusy = true;
        var before = _display.GetCurrentMode();
        if (before is null) { IsBusy = false; StatusText = "Не удалось определить текущий режим."; return Task.CompletedTask; }
        var priorSession = _sessionOriginal;
        var baseline = priorSession ?? _display.ToRecoveryState(before);
        try
        {
            _settingsService.SaveRecovery(baseline);
            _display.Apply(ToMode(profile));
            if (askToKeep)
            {
                var confirmation = new ResolutionConfirmWindow(profile) { Owner = System.Windows.Application.Current.MainWindow };
                var kept = confirmation.ShowDialog() == true;
                if (!kept)
                {
                    var reverted = _display.TryRestore(_display.ToRecoveryState(before));
                    _sessionOriginal = reverted ? priorSession : baseline;
                    if (reverted && priorSession is null) _settingsService.ClearRecovery();
                    StatusText = reverted ? "Режим отменён, исходное разрешение восстановлено." : "Windows не подтвердила откат режима. Сохранена запись для восстановления при следующем запуске.";
                    RefreshCurrentMode(); return Task.CompletedTask;
                }
            }
            _sessionOriginal = baseline;
            SelectedProfile = profile; StatusText = $"Применён профиль «{profile.Name}»."; AppLog.Info(_logPath, $"Applied profile {profile.Name}: {profile.Width}x{profile.Height}@{profile.RefreshRate}.");
            RefreshCurrentMode();
        }
        catch (Exception ex)
        {
            AppLog.Write(_logPath, ex);
            var reverted = _display.TryRestore(_display.ToRecoveryState(before));
            _sessionOriginal = reverted ? priorSession : baseline;
            if (reverted && priorSession is null) _settingsService.ClearRecovery();
            StatusText = reverted ? ex.Message : "Ошибка переключения; Windows не подтвердила откат. Запись восстановления сохранена.";
        }
        finally { IsBusy = false; }
        return Task.CompletedTask;
    }

    private void OnGameStateChanged(bool running)
    {
        IsGameRunning = running;
        if (!running && _sessionOriginal is not null) { RestoreAutoBaseline("VALORANT завершён — исходный режим восстановлен."); return; }
        if (!AutoSwitchEnabled) { StatusText = running ? "Обнаружен процесс VALORANT; автопереключение выключено." : "Процесс VALORANT завершён."; return; }
        if (running && GameProfile is not null)
        {
            var current = _display.GetCurrentMode();
            if (current is null) return;
            _sessionOriginal ??= _display.ToRecoveryState(current);
            _settingsService.SaveRecovery(_sessionOriginal);
            _ = ApplyProfileAsync(GameProfile, false);
            StatusText = $"VALORANT обнаружен — переключаюсь на «{GameProfile.Name}».";
        }
    }

    private void RestoreAutoBaseline(string message)
    {
        if (_sessionOriginal is null) return;
        if (_display.TryRestore(_sessionOriginal)) { _sessionOriginal = null; _settingsService.ClearRecovery(); StatusText = message; RefreshCurrentMode(); }
        else StatusText = "Не удалось восстановить исходный режим после завершения VALORANT.";
    }

    private void RestoreOriginal()
    {
        if (_sessionOriginal is null) { StatusText = "Исходный режим ещё не сохранён. Сначала переключите профиль."; return; }
        var original = _sessionOriginal;
        if (_display.TryRestore(original))
        {
            _sessionOriginal = null; _settingsService.ClearRecovery(); SelectedProfile = null; StatusText = "Исходный режим восстановлен."; AppLog.Info(_logPath, "Restored original display mode."); RefreshCurrentMode();
        }
        else StatusText = "Windows не смогла восстановить сохранённый режим. Он мог стать недоступным.";
    }

    private void RefreshCurrentMode()
    {
        _currentMode = _display.GetCurrentMode();
        var old = _selectedProfile;
        _selectedProfile = _currentMode is null ? null : Profiles.FirstOrDefault(p => p.Width == _currentMode.Width && p.Height == _currentMode.Height && p.RefreshRate == _currentMode.RefreshRate);
        Changed(nameof(CurrentModeText)); Changed(nameof(CurrentRefreshText)); Changed(nameof(ActiveProfileText));
        if (!ReferenceEquals(old, _selectedProfile)) Changed(nameof(SelectedProfile));
    }
    private void ReadAmdScaling()
    {
        var state = new AmdScalingService().Read();
        AmdGpuText = state.GpuScalingEnabled switch { true => "Включено", false => "Выключено", _ => "Не удалось определить" };
        AmdModeText = state.ScalingMode switch { "FULL_PANEL" => "Full Panel", "PRESERVE_ASPECT_RATIO" => "Preserve Aspect Ratio", "CENTERED" => "Center", _ => "Не удалось определить" };
        AmdDetail = state.Detail;
    }
    private void SetGameProfile(ResolutionProfile profile)
    {
        if (!IsProfileSupported(profile)) { StatusText = "Нельзя назначить игровой профиль: режим недоступен на этом мониторе."; return; }
        foreach (var item in Profiles) item.IsGameProfile = item.Id == profile.Id;
        if (Set(ref _gameProfile, profile)) { Changed(nameof(GameProfileText)); Save(); }
        StatusText = $"«{profile.Name}» выбран игровым профилем.";
    }
    private void AddProfile()
    {
        var mode = _currentMode ?? SupportedModes.FirstOrDefault(); if (mode is null) return;
        var editor = new ProfileEditorWindow(SupportedModes, new ResolutionProfile { Name = "Пользовательский профиль", Width = mode.Width, Height = mode.Height, RefreshRate = mode.RefreshRate, BitsPerPixel = mode.BitsPerPixel, DisplayName = mode.DisplayName }) { Owner = System.Windows.Application.Current.MainWindow };
        if (editor.ShowDialog() != true || editor.Result is null) return;
        editor.Result.IsModeAvailable = IsProfileSupported(editor.Result);
        Profiles.Add(editor.Result); if (editor.Result.IsGameProfile) SetGameProfile(editor.Result); Save(); RefreshHotkeys(); StatusText = "Профиль создан.";
    }
    private void EditProfile(ResolutionProfile profile)
    {
        var editor = new ProfileEditorWindow(SupportedModes, profile.Copy()) { Owner = System.Windows.Application.Current.MainWindow };
        if (editor.ShowDialog() != true || editor.Result is null) return;
        editor.Result.IsModeAvailable = IsProfileSupported(editor.Result);
        var index = Profiles.IndexOf(profile); if (index >= 0) Profiles[index] = editor.Result;
        if (GameProfile?.Id == editor.Result.Id) { if (editor.Result.IsGameProfile) SetGameProfile(editor.Result); else if (Profiles.Count > 0) SetGameProfile(Profiles[0]); }
        else if (editor.Result.IsGameProfile) SetGameProfile(editor.Result);
        Save(); RefreshHotkeys(); StatusText = "Профиль обновлён.";
    }
    private void DeleteProfile(ResolutionProfile profile)
    {
        if (Profiles.Count <= 1) return;
        var result = MessageBox.Show($"Удалить профиль «{profile.Name}»?", "VALOSWITCH", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;
        Profiles.Remove(profile);
        if (GameProfile?.Id == profile.Id) SetGameProfile(Profiles[0]);
        Save(); StatusText = "Профиль удалён.";
    }
    private static DisplayMode ToMode(ResolutionProfile p) => new(p.Width, p.Height, p.RefreshRate, p.BitsPerPixel, p.DisplayName);
    private static bool SameMode(DisplayMode a, DisplayMode b) => a.Width == b.Width && a.Height == b.Height && a.RefreshRate == b.RefreshRate;
}
