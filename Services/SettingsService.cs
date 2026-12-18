using System.Text.Json;
using ValoSwitch.Models;

namespace ValoSwitch.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public string Folder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VALOSWITCH");
    public string SettingsPath => Path.Combine(Folder, "settings.json");
    public string RecoveryPath => Path.Combine(Folder, "display-recovery.json");

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath)) return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath), JsonOptions) ?? new AppSettings();
        }
        catch (Exception ex) { AppLog.Write(Path.Combine(Folder, "logs", "app.log"), ex); }
        return new AppSettings();
    }

    public void Save(AppSettings settings) => WriteAtomic(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
    public void SaveRecovery(RecoveryState state) => WriteAtomic(RecoveryPath, JsonSerializer.Serialize(state, JsonOptions));
    public RecoveryState? ReadRecovery()
    {
        try { return File.Exists(RecoveryPath) ? JsonSerializer.Deserialize<RecoveryState>(File.ReadAllText(RecoveryPath), JsonOptions) : null; }
        catch (Exception ex) { AppLog.Write(Path.Combine(Folder, "logs", "app.log"), ex); return null; }
    }
    public void ClearRecovery() { try { if (File.Exists(RecoveryPath)) File.Delete(RecoveryPath); } catch (Exception ex) { AppLog.Write(Path.Combine(Folder, "logs", "app.log"), ex); } }

    private static void WriteAtomic(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, content);
        File.Move(temp, path, true);
    }
}
