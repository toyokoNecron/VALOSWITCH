using System.Runtime.InteropServices;
using ValoSwitch.Models;

namespace ValoSwitch.Services;

public sealed class DisplayService
{
    private const int EnumCurrentSettings = -1;
    private const int CdsTest = 0x00000002;
    private const int CdsFullscreen = 0x00000004;
    private const int DispChangeSuccessful = 0;
    private const int DisplayDevicePrimary = 0x00000004;
    private const int DmBitsPerPel = 0x00040000;
    private const int DmPelsWidth = 0x00080000;
    private const int DmPelsHeight = 0x00100000;
    private const int DmDisplayFrequency = 0x00400000;

    public string PrimaryDisplayName { get; private set; } = @"\\.\DISPLAY1";
    public string PrimaryDisplayText { get; private set; } = "Основной монитор";

    public DisplayService()
    {
        PrimaryDisplayName = GetPrimaryDisplayName();
        var monitor = new DisplayDevice { cb = Marshal.SizeOf<DisplayDevice>() };
        PrimaryDisplayText = EnumDisplayDevices(PrimaryDisplayName, 0, ref monitor, 0) && !string.IsNullOrWhiteSpace(monitor.DeviceString) ? monitor.DeviceString : PrimaryDisplayName;
    }

    public List<DisplayMode> GetSupportedModes()
    {
        var result = new List<DisplayMode>();
        for (var index = 0; index < 4096; index++)
        {
            var mode = NewMode();
            if (!EnumDisplaySettings(PrimaryDisplayName, index, ref mode)) break;
            if (mode.dmPelsWidth <= 0 || mode.dmPelsHeight <= 0) continue;
            result.Add(new DisplayMode(mode.dmPelsWidth, mode.dmPelsHeight, mode.dmDisplayFrequency, mode.dmBitsPerPel, PrimaryDisplayName));
        }
        return result.DistinctBy(m => (m.Width, m.Height, m.RefreshRate, m.BitsPerPixel))
            .OrderBy(m => m.Width).ThenBy(m => m.Height).ThenBy(m => m.RefreshRate).ToList();
    }

    public DisplayMode? GetCurrentMode()
    {
        var mode = NewMode();
        if (!EnumDisplaySettings(PrimaryDisplayName, EnumCurrentSettings, ref mode)) return null;
        return new DisplayMode(mode.dmPelsWidth, mode.dmPelsHeight, mode.dmDisplayFrequency, mode.dmBitsPerPel, PrimaryDisplayName);
    }

    public bool IsSupported(DisplayMode requested) => GetSupportedModes().Any(m => Matches(m, requested));

    public void Apply(DisplayMode requested)
    {
        var supported = GetSupportedModes().FirstOrDefault(m => Matches(m, requested));
        if (supported is null) throw new InvalidOperationException($"Режим {requested.Summary} не найден среди режимов основного монитора.");
        var mode = NewMode();
        if (!EnumDisplaySettings(PrimaryDisplayName, EnumCurrentSettings, ref mode)) throw new InvalidOperationException("Не удалось прочитать текущий режим основного монитора.");
        mode.dmPelsWidth = supported.Width;
        mode.dmPelsHeight = supported.Height;
        mode.dmDisplayFrequency = supported.RefreshRate;
        mode.dmBitsPerPel = supported.BitsPerPixel;
        mode.dmFields = DmPelsWidth | DmPelsHeight | DmDisplayFrequency | DmBitsPerPel;
        mode.dmSize = (short)Marshal.SizeOf<DevMode>();

        var test = ChangeDisplaySettingsEx(PrimaryDisplayName, ref mode, IntPtr.Zero, CdsTest, IntPtr.Zero);
        if (test != DispChangeSuccessful) throw new InvalidOperationException($"Windows отклонила тест режима ({DescribeResult(test)}). Текущий режим не изменён.");
        var result = ChangeDisplaySettingsEx(PrimaryDisplayName, ref mode, IntPtr.Zero, CdsFullscreen, IntPtr.Zero);
        if (result != DispChangeSuccessful) throw new InvalidOperationException($"Не удалось переключить режим ({DescribeResult(result)}).");
    }

    public bool TryRestore(RecoveryState state)
    {
        try
        {
            var target = new DisplayMode(state.Width, state.Height, state.RefreshRate, state.BitsPerPixel, state.DisplayName);
            Apply(target);
            var current = GetCurrentMode();
            return current is not null && Matches(current, target);
        }
        catch { return false; }
    }

    public RecoveryState ToRecoveryState(DisplayMode mode) => new(PrimaryDisplayName, mode.Width, mode.Height, mode.RefreshRate, mode.BitsPerPixel);

    private static bool Matches(DisplayMode a, DisplayMode b) => a.Width == b.Width && a.Height == b.Height && a.RefreshRate == b.RefreshRate && (b.BitsPerPixel <= 0 || a.BitsPerPixel == b.BitsPerPixel);
    private static DevMode NewMode() => new() { dmSize = (short)Marshal.SizeOf<DevMode>() };
    private string GetPrimaryDisplayName()
    {
        for (uint i = 0; i < 32; i++)
        {
            var display = new DisplayDevice { cb = Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevices(null, i, ref display, 0)) break;
            if ((display.StateFlags & DisplayDevicePrimary) != 0) return display.DeviceName;
        }
        return @"\\.\DISPLAY1";
    }
    private static string DescribeResult(int code) => code switch { -1 => "ошибка API", -2 => "режим не поддерживается", -3 => "режим не поддерживается", -4 => "не удалось сохранить настройки", -5 => "доступ запрещён драйвером", -6 => "не удалось изменить режим", -7 => "режим должен быть перезагружен", -8 => "неверный параметр", -9 => "режим не поддерживается", -10 => "неизвестный результат Windows", _ => $"код {code}" };

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields;
        public short dmOrientation, dmPaperSize, dmPaperLength, dmPaperWidth, dmScale, dmCopies, dmDefaultSource, dmPrintQuality;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplaySettingsW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)] private static extern bool EnumDisplaySettings(string? deviceName, int modeNum, ref DevMode devMode);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)] private static extern bool EnumDisplayDevices(string? deviceName, uint deviceNum, ref DisplayDevice displayDevice, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsExW", SetLastError = true)]
    private static extern int ChangeDisplaySettingsEx(string? deviceName, ref DevMode devMode, IntPtr hwnd, int flags, IntPtr lParam);
}
