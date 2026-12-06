$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$libDir = Join-Path $root 'DesktopApp\lib'
$webAssets = Join-Path $root 'DesktopApp\web\assets'
$releaseDir = Join-Path $root 'Release'
$releaseWeb = Join-Path $releaseDir 'web'
$releaseAssets = Join-Path $releaseWeb 'assets'

if (-not (Test-Path $webAssets)) { throw "Missing web assets directory: $webAssets" }
New-Item -ItemType Directory -Force -Path $releaseDir, $releaseWeb, $releaseAssets | Out-Null

# 1. Copy all web files + assets to Release\web
foreach ($f in @('index.html', 'styles.css', 'story.js', 'audio.js', 'vfx.js', 'app.js')) {
    $src = Join-Path $root ("DesktopApp\web\" + $f)
    if (-not (Test-Path $src)) { throw "Missing web file: $src" }
    $dst = Join-Path $releaseWeb $f
    [IO.File]::WriteAllBytes($dst, [IO.File]::ReadAllBytes($src))
}
foreach ($af in Get-ChildItem -Path $webAssets -File) {
    $dst = Join-Path $releaseAssets $af.Name
    [IO.File]::WriteAllBytes($dst, [IO.File]::ReadAllBytes($af.FullName))
}
# 序章语音（m4a）整目录同步：漏拷的话游戏里就是静音
$webM4a = Join-Path $root 'DesktopApp\web\m4a'
$releaseM4a = Join-Path $releaseWeb 'm4a'
if (Test-Path $webM4a) {
    New-Item -ItemType Directory -Force -Path $releaseM4a | Out-Null
    foreach ($vf in Get-ChildItem -Path $webM4a -File) {
        [IO.File]::WriteAllBytes((Join-Path $releaseM4a $vf.Name), [IO.File]::ReadAllBytes($vf.FullName))
    }
}

# 2. Copy official Microsoft WebView2 redistributable DLLs into Release\
foreach ($dll in @('Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.dll')) {
    $src = Join-Path $libDir $dll
    if (-not (Test-Path $src)) { throw "Missing WebView2 DLL: $src" }
    [IO.File]::WriteAllBytes((Join-Path $releaseDir $dll), [IO.File]::ReadAllBytes($src))
}

# 3. Compile native WinForms + Embedded WebView2 Desktop Game Executable (x64 to match WebView2Loader.dll)
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "Missing .NET Framework 4.x x64 C# compiler: $csc" }
$domainFiles = Get-ChildItem -Path (Join-Path $root 'Assets\_Project\Scripts\Domain') -Recurse -Filter '*.cs' | Select-Object -ExpandProperty FullName
$hostFile = Join-Path $root 'DesktopApp\Program.cs'
$outExe = Join-Path $releaseDir 'ElementCorridorV2.exe'

$wvCore = Join-Path $libDir 'Microsoft.Web.WebView2.Core.dll'
$wvWinForms = Join-Path $libDir 'Microsoft.Web.WebView2.WinForms.dll'

# 程序图标：/win32icon 决定资源管理器里 exe 的图标，
# /resource 把同一份 ico 嵌进去，供窗口在运行时设 Form.Icon（任务栏/标题栏）
$appIcon = Join-Path $root 'DesktopApp\app.ico'
if (-not (Test-Path $appIcon)) { throw "Missing app icon: $appIcon" }

$sources = @()
$sources += $domainFiles
$sources += $hostFile

& $csc /nologo /platform:x64 /warn:4 /warnaserror /target:winexe `
    /r:System.Web.Extensions.dll `
    /r:System.Windows.Forms.dll `
    /r:System.Drawing.dll `
    "/r:$wvCore" `
    "/r:$wvWinForms" `
    "/win32icon:$appIcon" `
    "/resource:$appIcon,app.ico" `
    "/out:$outExe" $sources
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Output ("BUILD SUCCESS (Native WebView2 x64): " + $outExe)
