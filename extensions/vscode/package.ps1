$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    node node_modules/typescript/bin/tsc
    if ($LASTEXITCODE) {throw 'TypeScript 빌드 실패'}
    $dest=Join-Path $PSScriptRoot '../../build/v1.1'
    New-Item -ItemType Directory -Force $dest |Out-Null
    $vsix=Join-Path $dest 'debugger-companion-1.1.0.vsix'
    $file=[IO.File]::Open($vsix,[IO.FileMode]::Create)
    $zip=[IO.Compression.ZipArchive]::new($file,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach($name in '../../LICENSE','types.xml','extension.vsixmanifest','package.json','dist/extension.js','dist/tracker.js','dist/runtime.js'){
            $entry=switch($name){'../../LICENSE'{'extension/LICENSE'} 'types.xml'{'[Content_Types].xml'} 'extension.vsixmanifest'{$name} default{"extension/$name"}}
            $w=[IO.StreamWriter]::new($zip.CreateEntry($entry).Open())
            try {$w.Write((Get-Content $name -Raw))} finally {$w.Dispose()}
        }
    } finally {$zip.Dispose();$file.Dispose()}
    Get-Item $vsix
} finally {Pop-Location}
