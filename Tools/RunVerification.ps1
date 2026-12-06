$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$binDir = Join-Path $PSScriptRoot 'bin'
if (-not (Test-Path $binDir)) { New-Item -ItemType Directory -Path $binDir | Out-Null }

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found at $csc" }

$domainFiles = Get-ChildItem -Path (Join-Path $root 'Assets\_Project\Scripts\Domain') -Recurse -Filter '*.cs' | Select-Object -ExpandProperty FullName
$testFile = Join-Path $root 'Assets\_Project\Scripts\Tests\EditMode\BattleEngineTests.cs'
$runnerFile = Join-Path $PSScriptRoot 'HeadlessVerification.cs'
$outExe = Join-Path $binDir 'ElementCorridorV2.Verify.exe'

$allSources = @()
$allSources += $domainFiles
$allSources += $testFile
$allSources += $runnerFile

& $csc /nologo /warn:4 /warnaserror /target:exe /r:System.Web.Extensions.dll "/out:$outExe" $allSources
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $outExe
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
