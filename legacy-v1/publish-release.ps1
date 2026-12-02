[CmdletBinding()]
param(
    [string]$ZipPath,
    [string]$Tag,
    [string]$Title,
    [string]$Notes = 'Packaged Windows build.',
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Keep this script ASCII-compatible with Windows PowerShell 5.1.
$remote = git remote get-url origin
if ($LASTEXITCODE -ne 0) { throw 'Cannot read the origin remote.' }
if ($remote -notmatch '^(?:https://github\.com/|git@github\.com:)([^/]+)/([^/]+?)(?:\.git)?$') {
    throw 'Origin must point to a github.com repository.'
}
$repo = $Matches[1] + '/' + $Matches[2]

if (-not $ZipPath) {
    $candidates = @(Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.zip' |
        Sort-Object LastWriteTimeUtc -Descending)
    if ($candidates.Count -eq 0) { throw 'No ZIP found beside this script. Copy a version ZIP here or use -ZipPath.' }
    if ($candidates.Count -gt 1 -and $candidates[0].LastWriteTimeUtc -eq $candidates[1].LastWriteTimeUtc) {
        throw 'Multiple ZIPs have the same newest timestamp. Select one with -ZipPath.'
    }
    $ZipPath = $candidates[0].FullName
}
$file = Get-Item -LiteralPath $ZipPath
if ($file.PSIsContainer -or $file.Extension -ine '.zip' -or $file.Length -eq 0) {
    throw 'Select a non-empty .zip file.'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($file.FullName)
try {
    if ($archive.Entries.Count -eq 0) { throw 'The ZIP is empty.' }
} finally { $archive.Dispose() }

if (-not $Tag) {
    $version = 'release'
    if ($file.BaseName -match '(?i)v?\d+(?:\.\d+)+') { $version = $Matches[0] }
    $Tag = $version + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + ([guid]::NewGuid().ToString('N').Substring(0,6))
}
if ($Tag -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]*$') { throw 'Tag may contain letters, digits, dots, underscores and hyphens.' }
if (-not $Title) { $Title = $file.BaseName }
Write-Host ('Repository: ' + $repo)
Write-Host ('ZIP: ' + $file.FullName)
Write-Host ('Bytes: ' + $file.Length)
Write-Host ('New tag: ' + $Tag)
Write-Host ('Title: ' + $Title)
if ($DryRun) { Write-Host 'Dry run OK. No authentication or remote changes performed.'; return }

# Reuse the repository proxy and the existing Git Credential Manager login.
$proxy = git config --get http.proxy
$httpOptions = @{}
if ($proxy) { $httpOptions.Proxy = $proxy.Trim() }
$token = $env:GH_TOKEN
if (-not $token) { $token = $env:GITHUB_TOKEN }
if (-not $token) {
    Write-Host 'Reading GitHub credentials. Complete browser login if prompted.'
    $credentialLines = "protocol=https`nhost=github.com`n`n" | git credential fill
    if ($LASTEXITCODE -ne 0) { throw 'GitHub login failed. Sign in using Git Credential Manager or set GH_TOKEN.' }
    foreach ($line in $credentialLines) {
        if ($line.StartsWith('password=')) { $token = $line.Substring(9) }
    }
    $credentialLines = $null
}
if (-not $token) { throw 'No GitHub token available. Set GH_TOKEN or sign in through Git Credential Manager.' }
$headers = @{
    Authorization = 'Bearer ' + $token
    Accept = 'application/vnd.github+json'
    'X-GitHub-Api-Version' = '2022-11-28'
    'User-Agent' = 'ElementCorridor-Release-Script'
}
$api = 'https://api.github.com/repos/' + $repo
$release = $null
try {
    # GitHub returns 422 for an existing tag; never replace an existing release.
    $body = @{
        tag_name = $Tag
        name = $Title
        body = $Notes
        draft = $true
        prerelease = $false
    } | ConvertTo-Json
    $release = Invoke-RestMethod @httpOptions -Uri ($api + '/releases') -Method Post -Headers $headers `
        -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 60
    $uploadUrl = ($release.upload_url -replace '\{.*\}$','') + '?name=' + [Uri]::EscapeDataString($file.Name)
    Write-Host 'Uploading ZIP. Large files may take several minutes...'
    $asset = Invoke-RestMethod @httpOptions -Uri $uploadUrl -Method Post -Headers $headers `
        -ContentType 'application/zip' -InFile $file.FullName -TimeoutSec 1800
    if ($asset.state -ne 'uploaded' -or [long]$asset.size -ne $file.Length) {
        throw 'Uploaded asset verification failed. The release remains a draft.'
    }
    $published = Invoke-RestMethod @httpOptions -Uri ($api + '/releases/' + $release.id) -Method Patch `
        -Headers $headers -ContentType 'application/json' -Body '{"draft":false}' -TimeoutSec 60
    Write-Host 'Release published successfully:'
    Write-Host $published.html_url
} catch {
    if ($release) {
        Write-Warning ('A draft may remain at https://github.com/' + $repo + '/releases . You can finish or delete it there.')
    }
    throw
} finally {
    $token = $null
    $headers = $null
}
