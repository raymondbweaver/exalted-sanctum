param([switch]$Hidden, [int]$Set = -1)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$platformPort = 8090
$platformArgs = @()

if ($Set -lt 0) {
    $service = Get-CimInstance Win32_Service -Filter "Name = 'ExaltedSanctum'" -ErrorAction SilentlyContinue
    if ($service -and $service.State -ne 'Stopped' -and $service.PathName -like "*$here\*") { Write-Host "The ExaltedSanctum service runs this folder ($($service.State)). Use Start-Service / Stop-Service ExaltedSanctum, or install-service.ps1 -Uninstall to go back to the console windows."; exit 1 }
    $running = @(Get-Process wServer, server -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$here\*" })
    if ($running.Count) { Write-Host "Servers already running ($(($running | ForEach-Object { $_.Name + ' ' + $_.Id }) -join ', ')). Run stop.ps1 first."; exit 1 }
}
else {
    if ($Set -gt 99) { throw "The sets are 0 to 99, not $Set" }
    $gamePort = 2050 + $Set; $apiPort = if ($Set) { 8200 + $Set } else { 8080 }; $platformPort = if ($Set) { 8300 + $Set } else { 8090 }
    $busy = @(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Where-Object { $_.LocalPort -in $gamePort, $apiPort, $platformPort } |
        ForEach-Object LocalPort | Sort-Object -Unique)
    if ($busy.Count) { Write-Host "Set $Set is in use: port $($busy -join ', ') already listening. Stop that set first or pick another."; exit 1 }
    function Set-CfgValues([string]$file, [hashtable]$values) {
        $lines = [Collections.Generic.List[string]]([IO.File]::ReadAllLines($file))
        foreach ($key in $values.Keys) {
            $i = -1
            for ($j = 0; $j -lt $lines.Count; $j++) { if ($lines[$j].StartsWith("${key}:")) { $i = $j; break } }
            if ($i -ge 0) { $lines[$i] = "${key}:$($values[$key])" } else { $lines.Add("${key}:$($values[$key])") }
        }
        [IO.File]::WriteAllLines($file, $lines)
    }
    $marker = Join-Path $here '.set-ports'
    if ($Set -gt 0 -and -not (Test-Path -LiteralPath $marker)) {
        Set-CfgValues (Join-Path $here 'server.cfg') @{ port = $apiPort; svr0Port = $gamePort }
        Set-CfgValues (Join-Path $here 'wServer.cfg') @{ port = $gamePort }
        Set-Content -LiteralPath $marker -Value "set $Set"
    }
    if ($Set -gt 0) {
        $wcfg = Join-Path $here 'wServer.cfg'
        $lines = [IO.File]::ReadAllLines($wcfg)
        if ($lines -match '^restartMinutes:') { [IO.File]::WriteAllLines($wcfg, @($lines | Where-Object { $_ -notmatch '^restartMinutes:' })) }
    }
    if ($Set -gt 0 -and -not (Select-String -LiteralPath (Join-Path $here 'wServer.cfg') -Pattern '^realms:' -Quiet)) {
        Set-CfgValues (Join-Path $here 'wServer.cfg') @{ realms = 1 }
    }
    if ($Set -gt 0) {
        $pem = Join-Path $here 'dev-cert.pem'; $key = Join-Path $here 'dev-cert.key'
        if (-not (Test-Path -LiteralPath $pem) -or -not (Test-Path -LiteralPath $key)) {
            $rsa = New-Object System.Security.Cryptography.RSACng 2048
            $request = New-Object System.Security.Cryptography.X509Certificates.CertificateRequest 'CN=localhost', $rsa, ([System.Security.Cryptography.HashAlgorithmName]::SHA256), ([System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
            $san = New-Object System.Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder
            $san.AddDnsName('localhost'); $san.AddIpAddress([ipaddress]::Loopback)
            $request.CertificateExtensions.Add($san.Build())
            $request.CertificateExtensions.Add((New-Object System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension $false, $false, 0, $false))
            $serverAuth = New-Object System.Security.Cryptography.OidCollection; [void]$serverAuth.Add((New-Object System.Security.Cryptography.Oid '1.3.6.1.5.5.7.3.1'))
            $request.CertificateExtensions.Add((New-Object System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension $serverAuth, $false))
            $cert = $request.CreateSelfSigned([DateTimeOffset]::UtcNow.AddDays(-1), [DateTimeOffset]::UtcNow.AddYears(2))
            [IO.File]::WriteAllText($pem, "-----BEGIN CERTIFICATE-----`n" + [Convert]::ToBase64String($cert.RawData, 'InsertLineBreaks') + "`n-----END CERTIFICATE-----`n")
            $pkcs8 = $rsa.Key.Export([System.Security.Cryptography.CngKeyBlobFormat]::Pkcs8PrivateBlob)
            [IO.File]::WriteAllText($key, "-----BEGIN PRIVATE KEY-----`n" + [Convert]::ToBase64String($pkcs8, 'InsertLineBreaks') + "`n-----END PRIVATE KEY-----`n")
            $cert.Dispose(); $rsa.Dispose()
            Write-Host "Set ${Set}: made the self-signed dev-cert.pem and dev-cert.key"
        }
        if (-not (Select-String -LiteralPath (Join-Path $here 'wServer.cfg') -Pattern '^tls:' -Quiet)) {
            Set-CfgValues (Join-Path $here 'wServer.cfg') @{ tls = 'true'; certificate = 'dev-cert.pem'; certificateKey = 'dev-cert.key'; requireTls = 'false' }
            Set-CfgValues (Join-Path $here 'server.cfg') @{ httpsPort = 8400 + $Set; certificate = 'dev-cert.pem'; certificateKey = 'dev-cert.key'; requireHttps = 'false' }
        }
    }
    if ($Set -gt 0) { $platformArgs = '--urls', "http://127.0.0.1:$platformPort", "--Mail:ActionUrl=http://127.0.0.1:$platformPort/account-action.html" }
    Write-Host "Set ${Set}: world $gamePort, account $apiPort, platform $platformPort, from $here"
}

$assembly = Join-Path $here 'platform\Platform.Api.dll'
if (-not (Test-Path -LiteralPath $assembly)) { throw "No platform in $here\platform. Run scripts\build-server.ps1 on the development PC." }
$ready = $false
try { $ready = (Invoke-RestMethod "http://127.0.0.1:$platformPort/health/ready" -TimeoutSec 2).status -eq 'ready' } catch { }
if ($ready) { Write-Host 'Platform already running.' }
else {
    $platform = Join-Path $here 'platform'
    & dotnet $assembly --contentRoot $platform --migrate @platformArgs
    if ($LASTEXITCODE -ne 0) { throw 'Platform migration failed.' }
    $logs = Join-Path $here 'logs'
    New-Item -ItemType Directory -Path $logs -Force | Out-Null
    $command = (@('dotnet', "`"$assembly`"", '--contentRoot', "`"$platform`"") + $platformArgs) -join ' '
    $process = Start-Process cmd.exe -ArgumentList '/c', "`"$command > `"$logs\platform.log`" 2> `"$logs\platform-error.log`"`"" -WorkingDirectory $platform -WindowStyle Hidden -PassThru
    $ready = $false
    for ($attempt = 0; $attempt -lt 40 -and -not $ready; $attempt++) {
        if ($process.HasExited) { throw "Platform exited; see $logs\platform-error.log." }
        try { $ready = (Invoke-RestMethod "http://127.0.0.1:$platformPort/health/ready" -TimeoutSec 2).status -eq 'ready' } catch { }
        if (-not $ready) { Start-Sleep -Milliseconds 250 }
    }
    if (-not $ready) { throw "Platform did not become ready; see $logs\platform-error.log." }
    $match = Select-String -LiteralPath (Join-Path $here 'server.cfg') -Pattern '^platformHost:\s*(\S+)' | Select-Object -First 1
    $lan = if ($match) { $match.Matches[0].Groups[1].Value }
    Write-Host ("Platform ready on 127.0.0.1:$platformPort" + $(if ($lan) { " and ${lan}:$platformPort" }) + '.')
}

foreach ($exe in 'server.exe', 'wServer.exe') {
    Start-Process cmd.exe -ArgumentList '/k', ("`"$here\run-server.cmd`" $exe" + $(if ($Hidden) { ' log' })) -WindowStyle $(if ($Hidden) { 'Hidden' } else { 'Normal' })
    Start-Sleep 5
}
# Last modified by raymond at 12:52 AM EST December 6th, 2026
