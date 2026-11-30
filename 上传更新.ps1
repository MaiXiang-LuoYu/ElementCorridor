param(
    [string]$Message = ("Update ElementCorridor " + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss')),
    [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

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

# Retry temporary connection failures only; preserve authentication and rejection errors.
$maxAttempts = 3
for ($attempt = 1; $attempt -le $maxAttempts; $attempt++) {
    Write-Host "Upload attempt $attempt of $maxAttempts..."
    $previousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $pushOutput = @(git push -u origin main 2>&1)
        $pushExitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previousPreference
    }
    $pushOutput | ForEach-Object { Write-Host "$_" }
    if ($pushExitCode -eq 0) { break }
    $networkFailure = ($pushOutput -join "`n") -match '(?i)Failed to connect|Could not connect to server|Could not resolve host|Could not resolve proxy|Connection timed out|Operation timed out|Connection reset|Recv failure|Send failure|remote end hung up unexpectedly|HTTP (502|503|504)'
    if (-not $networkFailure) {
        throw 'Upload failed. Your commit is saved locally. Check the authentication, certificate or remote rejection error above; automatic retries were stopped.'
    }
    if ($attempt -eq $maxAttempts) {
        throw 'Cannot reach GitHub after 3 attempts. Your commit is saved locally. Check your network or proxy, then run this script again.'
    }
    Write-Host 'Temporary connection failure. Retrying shortly...'
    Start-Sleep -Seconds (2 * $attempt)
}
Write-Host 'Repository updates uploaded successfully.'
Write-Host 'To publish a version ZIP to Releases, run publish-release.ps1 separately.'
