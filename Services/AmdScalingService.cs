using ValoSwitch.Models;

namespace ValoSwitch.Services;

public sealed class AmdScalingService
{
    // AMD's official ADLX SDK exposes GPU scaling and display scaling mode through IADLXDisplayGPUScaling and IADLXDisplayScalingMode.
    // AMD requires applications written in C# to build the official ADLX C# binding. No supported ADLX binding/runtime is shipped with this app.
    // Therefore unknown is reported unless a native reader is explicitly made available in a later build.
    public AmdScalingSnapshot Read() => new(null, null, "Драйвер AMD ADLX не подключён. Состояние неизвестно; приложение не читает настройки через недокументированные ключи реестра.");
}
