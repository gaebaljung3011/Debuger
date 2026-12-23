$env:APPDATA="$PSScriptRoot/.home"
$env:NUGET_PACKAGES="$PSScriptRoot/.home/packages"
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='false'
$env:DOTNET_CLI_HOME="$PSScriptRoot/.home"
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_ROOT="$PSScriptRoot/.sdk"
& "$env:DOTNET_ROOT/dotnet.exe" @args
exit $LASTEXITCODE

