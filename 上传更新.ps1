param(
    [string]$Message = ("Update ElementCorridor " + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

git add --all
if ($LASTEXITCODE -ne 0) { throw 'Git staging failed.' }
git diff --cached --quiet
if ($LASTEXITCODE -eq 1) {
    git commit -m $Message
    if ($LASTEXITCODE -ne 0) { throw 'Commit failed. Check your Git user.name and user.email.' }
} elseif ($LASTEXITCODE -ne 0) {
    throw 'Failed to inspect staged changes.'
}

git push -u origin main
if ($LASTEXITCODE -ne 0) { throw 'Upload failed. Your commit is saved locally. Check network and GitHub login, then run again.' }
Write-Host 'Repository updates uploaded successfully.'
Write-Host 'To publish a version ZIP to Releases, run publish-release.ps1 separately.'
