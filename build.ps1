$ErrorActionPreference = 'Stop'

$projectPath = Join-Path $PSScriptRoot 'ValoSwitch.csproj'
$publishPath = Join-Path $PSScriptRoot 'publish'
$dotnetCommand = Get-Command dotnet -ErrorAction SilentlyContinue
$localSdk = Join-Path $env:LOCALAPPDATA 'VALOSWITCH\dotnet-sdk\dotnet.exe'

if (Test-Path $localSdk) { $dotnetPath = $localSdk }
elseif ($dotnetCommand) { $dotnetPath = $dotnetCommand.Source }
else {
    throw '.NET 8 SDK is required. Install it from https://dotnet.microsoft.com/download/dotnet/8.0 and reopen PowerShell.'
}

& $dotnetPath publish $projectPath `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeAllContentForSelfExtract=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    --output $publishPath

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Standalone app published: $(Join-Path $publishPath 'VALOSWITCH.exe')"
