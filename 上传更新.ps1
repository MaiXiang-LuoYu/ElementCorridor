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

New-Item -ItemType Directory -Path 'dist' -Force | Out-Null
git archive --format=zip --prefix=ElementCorridor/ --output=dist/ElementCorridor.zip HEAD
if ($LASTEXITCODE -ne 0) { throw 'Local ZIP packaging failed.' }

git push -u origin main
if ($LASTEXITCODE -ne 0) { throw 'Upload failed. Your commit and dist/ElementCorridor.zip are saved locally. Check network and GitHub login, then run again.' }
Write-Host 'Uploaded. GitHub Actions will publish the ZIP to Releases:'
Write-Host 'https://github.com/MaiXiang-LuoYu/ElementCorridor/releases'
