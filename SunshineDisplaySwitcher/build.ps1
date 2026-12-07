$ErrorActionPreference = "Stop"

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$outDir = Join-Path $projectDir "bin"
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir | Out-Null
}

$outExe = Join-Path $outDir "SunshineDisplaySwitcher.exe"
$manifest = Join-Path $projectDir "app.manifest"

$sources = @(
    (Join-Path $projectDir "Program.cs"),
    (Join-Path $projectDir "MainForm.cs"),
    (Join-Path $projectDir "DisplayManager.cs"),
    (Join-Path $projectDir "AudioManager.cs"),
    (Join-Path $projectDir "SunshineMonitor.cs"),
    (Join-Path $projectDir "AppSettings.cs"),
    (Join-Path $projectDir "Localization.cs"),
    (Join-Path $projectDir "IconHelper.cs")
)

& $csc `
    /nologo `
    /target:winexe `
    /platform:x64 `
    /optimize+ `
    /win32manifest:$manifest `
    /out:$outExe `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.ServiceProcess.dll `
    /reference:System.Web.Extensions.dll `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Built successfully: $outExe"
