# Run after publishing the x64 app and building the VSIX.
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $base='build/v1.1'
    $version='1.1.0'
    $runtime='10.0.16'
    $archive="build/Debugger-$version-win-x64.zip"
    $stage="$base/stage-$([Guid]::NewGuid().ToString('N'))"
    $app="$base/win-x64"
    if ((Get-Item "$app/Debugger.exe").VersionInfo.ProductVersion -ne $version){throw 'App version mismatch'}
    $vsix="$base/debugger-companion-$version.vsix"
    New-Item -ItemType Directory "$stage/licenses" | Out-Null
    Copy-Item $app "$stage/win-x64" -Recurse -Exclude '*.pdb'
    Copy-Item LICENSE,$vsix,docs/USER_GUIDE.md,docs/RELEASE.md $stage
    Copy-Item docs/USER_GUIDE.md "$stage/시작하기.txt"
    $pkgs=".home/packages"
    $core="$pkgs/microsoft.netcore.app.runtime.win-x64/$runtime"
    $desktop="$pkgs/microsoft.windowsdesktop.app.runtime.win-x64/$runtime"
    Copy-Item "$core/LICENSE.TXT" "$stage/licenses/NETCore.txt"
    Copy-Item "$core/THIRD-PARTY-NOTICES.TXT" "$stage/licenses/"
    Copy-Item "$desktop/LICENSE" "$stage/licenses/WindowsDesktop.txt"
    $temp="$stage.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path $stage).Path, [IO.Path]::GetFullPath($temp))
    Move-Item -LiteralPath $temp -Destination $archive -Force
    $hash=(Get-FileHash $archive).Hash
    "$hash  $([IO.Path]::GetFileName($archive))" | Set-Content "$archive.sha256" -Encoding ascii
    Get-Item $archive | Select-Object FullName,Length
    $hash
} finally {Pop-Location}
