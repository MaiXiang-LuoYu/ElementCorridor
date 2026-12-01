# Connection settings are selected per invocation, never written to global Git config.
function Invoke-UploadGit {
    param([string[]]$GitArguments)
    $previousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $lines = @(& git @GitArguments 2>&1)
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previousPreference
    }
    [pscustomobject]@{ ExitCode = $exitCode; Lines = @($lines | ForEach-Object { "$_" }) }
}

function Get-UploadSystemProxy {
    param([uri]$RemoteUri)
    # Windows PowerShell 5.1: resolves manual settings, PAC and automatic discovery.
    $systemProxy = [System.Net.WebRequest]::GetSystemWebProxy()
    if (-not $systemProxy.IsBypassed($RemoteUri)) {
        $address = $systemProxy.GetProxy($RemoteUri)
        if ($address -and $address.AbsoluteUri -ne $RemoteUri.AbsoluteUri) {
            $address.AbsoluteUri
        }
    }
}

function Add-UploadRoute {
    param($Routes, [string]$Label, [string]$Proxy)
    $value = $Proxy.Trim()
    if ($value) {
        if ($value -notmatch '^[a-z][a-z0-9+.-]*://') { $value = 'http://' + $value }
        $parsed = $null
        if (-not [uri]::TryCreate($value, [UriKind]::Absolute, [ref]$parsed) -or
            $parsed.Scheme -notin @('http', 'https', 'socks4', 'socks4a', 'socks5', 'socks5h') -or
            -not $parsed.Host) { return }
    }
    if (@($Routes | Where-Object { $_.Proxy -ceq $value }).Count -eq 0) {
        $Routes.Add([pscustomobject]@{ Label = $Label; Proxy = $value })
    }
}

function Get-UploadRoutes {
    param([string]$RemoteUrl, [string]$ExplicitProxy)
    $routes = New-Object 'System.Collections.Generic.List[object]'
    $uri = $null
    if (-not [uri]::TryCreate($RemoteUrl, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -notin @('http', 'https')) {
        $routes.Add([pscustomobject]@{ Label = 'Existing Git transport (SSH or other)'; Proxy = $null })
        return $routes.ToArray()
    }
    if ($ExplicitProxy) { Add-UploadRoute $routes 'Explicit proxy' $ExplicitProxy }
    try {
        foreach ($proxy in @(Get-UploadSystemProxy $uri)) {
            Add-UploadRoute $routes 'Current Windows proxy / PAC' $proxy
        }
    } catch {
        Write-Host 'Windows automatic proxy lookup unavailable; trying other routes.'
    }
    foreach ($name in @('HTTPS_PROXY', 'HTTP_PROXY', 'ALL_PROXY')) {
        $value = [Environment]::GetEnvironmentVariable($name)
        if ($value) { Add-UploadRoute $routes "Environment $name" $value }
    }
    $configured = Invoke-UploadGit -GitArguments @('config', '--get-urlmatch', 'http.proxy', $RemoteUrl)
    if ($configured.ExitCode -eq 0 -and $configured.Lines.Count -gt 0) {
        Add-UploadRoute $routes 'Existing Git proxy' $configured.Lines[0]
    }
    $remoteProxy = Invoke-UploadGit -GitArguments @('config', '--get', 'remote.origin.proxy')
    if ($remoteProxy.ExitCode -eq 0 -and $remoteProxy.Lines.Count -gt 0) {
        Add-UploadRoute $routes 'Existing origin proxy' $remoteProxy.Lines[0]
    }
    Add-UploadRoute $routes 'Direct connection / VPN tunnel' ''
    # Some accelerators keep listening while their Windows proxy toggle is off.
    # Treat the saved address only as a last-resort candidate, not a fixed setting.
    try {
        $settings = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings' -ErrorAction Stop
        $saved = [string]$settings.ProxyServer
        if ($saved -match '=') {
            foreach ($entry in ($saved -split ';')) {
                if ($entry -match '^\s*(https|http|socks)\s*=\s*(.+?)\s*$') {
                    $address = $Matches[2]
                    if ($Matches[1] -eq 'socks' -and $address -notmatch '://') { $address = 'socks5h://' + $address }
                    Add-UploadRoute $routes 'Saved Windows proxy (fallback)' $address
                }
            }
        } elseif ($saved) {
            Add-UploadRoute $routes 'Saved Windows proxy (fallback)' $saved
        }
    } catch { }
    $routes.ToArray()
}

function Invoke-UploadRoute {
    param($Route, [string]$RemoteUrl, [string[]]$GitArguments)
    $options = @('-c', 'http.lowSpeedLimit=1', '-c', 'http.lowSpeedTime=15')
    $oldNoProxy = [Environment]::GetEnvironmentVariable('NO_PROXY')
    $oldPrompt = [Environment]::GetEnvironmentVariable('GIT_TERMINAL_PROMPT')
    $oldGcmInteractive = [Environment]::GetEnvironmentVariable('GCM_INTERACTIVE')
    try {
        if ($null -ne $Route.Proxy) {
            # Exact URL and per-remote overrides beat stale machine-specific settings.
            $options += @('-c', "http.proxy=$($Route.Proxy)", '-c', "http.$RemoteUrl.proxy=$($Route.Proxy)",
                '-c', "remote.origin.proxy=$($Route.Proxy)", '-c', 'http.sslVerify=true',
                '-c', "http.$RemoteUrl.sslVerify=true")
            $env:NO_PROXY = if ($Route.Proxy) { '' } else { '*' }
        }
        if ($GitArguments[0] -eq 'ls-remote') {
            # Connection probes must not open repeated credential prompts.
            $env:GIT_TERMINAL_PROMPT = '0'
            $env:GCM_INTERACTIVE = 'Never'
        }
        Invoke-UploadGit -GitArguments ($options + $GitArguments)
    } finally {
        [Environment]::SetEnvironmentVariable('NO_PROXY', $oldNoProxy)
        [Environment]::SetEnvironmentVariable('GIT_TERMINAL_PROMPT', $oldPrompt)
        [Environment]::SetEnvironmentVariable('GCM_INTERACTIVE', $oldGcmInteractive)
    }
}

function Test-UploadTransportFailure {
    param([string]$Text)
    $Text -match '(?i)Failed to connect|Could not connect|Could not resolve|timed out|Connection.*(reset|closed|refused)|Recv failure|Send failure|remote end hung up|unexpected disconnect|Empty reply|SSL|TLS|schannel|certificate|HTTP (407|502|503|504)|CONNECT tunnel failed'
}

function Invoke-AdaptiveUpload {
    param([switch]$ProbeOnly, [string]$ExplicitProxy)
    $remote = Invoke-UploadGit -GitArguments @('remote', 'get-url', '--push', 'origin')
    if ($remote.ExitCode -ne 0 -or $remote.Lines.Count -ne 1) { throw 'Cannot read origin push URL.' }
    $remoteUrl = $remote.Lines[0]
    $routes = @(Get-UploadRoutes -RemoteUrl $remoteUrl -ExplicitProxy $ExplicitProxy)
    if ($ExplicitProxy -and -not @($routes | Where-Object { $_.Label -eq 'Explicit proxy' }).Count) {
        throw 'Invalid -Proxy value. Use an HTTP, HTTPS or SOCKS proxy URL.'
    }
    foreach ($route in $routes) {
        Write-Host "Testing: $($route.Label)"
        $probe = Invoke-UploadRoute $route $remoteUrl @('ls-remote', '--heads', $remoteUrl)
        $probeText = $probe.Lines -join "`n"
        if ($probe.ExitCode -ne 0 -and (Test-UploadTransportFailure $probeText)) {
            Write-Host 'Connection check interrupted; retrying once...'
            Start-Sleep -Seconds 1
            $probe = Invoke-UploadRoute $route $remoteUrl @('ls-remote', '--heads', $remoteUrl)
            $probeText = $probe.Lines -join "`n"
        }
        if ($probe.ExitCode -ne 0) {
            # Auth failure still proves the transport reached the server. A real push
            # may now invoke the credential helper normally. Probes remain read-only.
            $authFailure = $probeText -match '(?i)Authentication failed|could not read Username|terminal prompts disabled|Repository not found|HTTP 40[13]|Authentication cancelled'
            if (-not $authFailure) {
                Write-Host 'Connection check failed; trying the next route.'
                continue
            }
            if ($ProbeOnly) { throw 'Server reached, but repository access needs sign-in or permissions.' }
        }
        if ($ProbeOnly) {
            Write-Host "Network check passed: $($route.Label). No files staged, committed or pushed."
            return
        }
        for ($attempt = 1; $attempt -le 2; $attempt++) {
            Write-Host "Uploading using $($route.Label), attempt $attempt of 2..."
            $result = Invoke-UploadRoute $route $remoteUrl @('push', '-u', 'origin', 'main')
            $result.Lines | ForEach-Object { Write-Host $_ }
            if ($result.ExitCode -eq 0) {
                Write-Host 'Repository updates uploaded successfully.'
                return
            }
            if (-not (Test-UploadTransportFailure ($result.Lines -join "`n"))) {
                throw 'Upload stopped. Your commit is saved locally. Resolve the authentication, permissions, remote rejection or branch conflict shown above; changing proxies will not fix it.'
            }
            if ($attempt -lt 2) { Start-Sleep -Seconds 2 }
        }
        Write-Host 'Connection interrupted; trying the next route.'
    }
    throw 'No usable connection to origin. Your files and commits are safe locally. Check internet access and your accelerator; for tools without a Windows proxy setting, pass -Proxy http://127.0.0.1:PORT. Certificate verification remains enabled.'
}
