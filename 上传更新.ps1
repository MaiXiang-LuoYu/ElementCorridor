param(
    [string]$Message = ("Update ElementCorridor " + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss')),
    [switch]$CheckOnly,
    [switch]$NetworkCheckOnly,
    [string]$Proxy
)
. (Join-Path $PSScriptRoot 'UploadNetwork.ps1')
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if ($CheckOnly -and $NetworkCheckOnly) { throw 'Choose either -CheckOnly or -NetworkCheckOnly.' }
if ($NetworkCheckOnly) {
    Invoke-AdaptiveUpload -ProbeOnly -ExplicitProxy $Proxy
    return
}

# Check candidate files before staging or creating a commit.
$candidates = @(git -c core.quotepath=false ls-files --cached --others --exclude-standard)
if ($LASTEXITCODE -ne 0) { throw 'Failed to list repository files.' }
foreach ($path in $candidates) {
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        if ((Get-Item -LiteralPath $path).Length -gt 100MB) {
            throw "File exceeds GitHub's 100 MiB limit: $path. Keep archives in dist and commit extracted source instead."
        }
    }
}

# Files deleted in a later commit still exist in outgoing history: check every outgoing blob.
$upstream = git rev-parse --abbrev-ref --symbolic-full-name '@{u}' 2>$null
if ($LASTEXITCODE -eq 0) {
    $objects = @(git rev-list --objects "${upstream}..HEAD")
} else {
    $objects = @(git rev-list --objects HEAD)
}
if ($LASTEXITCODE -ne 0) { throw 'Failed to inspect outgoing history.' }
if ($objects.Count -gt 0) {
    $sizes = @($objects | git cat-file '--batch-check=%(objecttype) %(objectsize) %(rest)')
    if ($LASTEXITCODE -ne 0) { throw 'Failed to inspect Git object sizes.' }
    foreach ($line in $sizes) {
        if ($line -match '^blob (\d+) (.*)$' -and [long]$Matches[1] -gt 100MB) {
            throw "Outgoing history contains a file over 100 MiB: $($Matches[2]). Remove it from unpushed commits before retrying; a later deletion commit is insufficient."
        }
    }
}
if ($CheckOnly) {
    Write-Host 'Upload preflight passed. No staging, commit or push was performed.'
    return
}

git add --all
if ($LASTEXITCODE -ne 0) { throw 'Git staging failed.' }
git diff --cached --quiet
if ($LASTEXITCODE -eq 1) {
    git commit -m $Message
    if ($LASTEXITCODE -ne 0) { throw 'Commit failed. Check your Git user.name and user.email.' }
} elseif ($LASTEXITCODE -ne 0) {
    throw 'Failed to inspect staged changes.'
}

Invoke-AdaptiveUpload -ExplicitProxy $Proxy
Write-Host 'To publish a version ZIP to Releases, run publish-release.ps1 separately.'
