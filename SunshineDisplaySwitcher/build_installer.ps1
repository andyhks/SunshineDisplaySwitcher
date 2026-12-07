$ErrorActionPreference = "Stop"

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$appExe = Join-Path $projectDir "bin\SunshineDisplaySwitcher.exe"
if (-not (Test-Path $appExe)) {
    & (Join-Path $projectDir "build.ps1")
}

$readmePath = Join-Path $projectDir "README.md"
$distDir = Join-Path $projectDir "dist"
if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir | Out-Null
}

$setupExe = Join-Path $distDir "SunshineDisplaySwitcher-Setup.exe"
$manifest = Join-Path $projectDir "Installer\setup.manifest"
$sources = @(
    (Join-Path $projectDir "Installer\SetupProgram.cs"),
    (Join-Path $projectDir "Installer\SetupForm.cs"),
    (Join-Path $projectDir "Installer\SetupCore.cs")
)

$resArgs = @(
    "/resource:$appExe,SunshineDisplaySwitcher.exe"
)
if (Test-Path $readmePath) {
    $resArgs += "/resource:$readmePath,README.md"
}

& $csc `
    /nologo `
    /target:winexe `
    /platform:x64 `
    /optimize+ `
    /win32manifest:$manifest `
    /out:$setupExe `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    $resArgs `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Installer compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Installer built successfully: $setupExe"
