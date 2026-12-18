namespace ValoSwitch.Services;

public static class AppLog
{
    public static void Write(string path, Exception ex)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {ex}\r\n\r\n"); } catch { }
    }
    public static void Info(string path, string message)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {message}\r\n"); } catch { }
    }
}
