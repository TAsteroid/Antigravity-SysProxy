param(
    [ValidateSet('', 'Antigravity', 'Gemini', 'All')]
    [string]$App = '',
    [int]$Port = 0,
    [string]$ProxyAddress = '',
    [ValidateSet('', 'System', 'Dedicated')]
    [string]$Mode = '',
    [string]$ExePath = '',
    [string]$GeminiExePath = '',
    [string]$ExtraArgs = '',
    [switch]$NoPreserveArgs,
    [switch]$SkipProxyCheck,
    [switch]$NonInteractive
)

$ErrorActionPreference = 'Stop'

function Test-TcpPort {
    param(
        [string]$HostName = '127.0.0.1',
        [int]$PortNum,
        [int]$TimeoutMs = 500
    )
    if ([string]::IsNullOrWhiteSpace($HostName) -or $PortNum -lt 1 -or $PortNum -gt 65535) { return $false }
    $probeHost = $HostName.Trim('[', ']')
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $iar = $client.BeginConnect($probeHost, $PortNum, $null, $null)
        if ($iar.AsyncWaitHandle.WaitOne($TimeoutMs, $false)) {
            $client.EndConnect($iar)
            return $true
        }
        return $false
    } catch {
        return $false
    } finally {
        $client.Close()
    }
}

function Parse-ProxyEndpoint {
    param([string]$ProxyServer)
    $result = @{ Host = ''; Port = 0; Normalized = ''; Raw = $ProxyServer }
    if ([string]::IsNullOrWhiteSpace($ProxyServer)) { return $result }

    $target = $ProxyServer.Trim()
    if ($target -match '=') {
        $chosen = ''
        foreach ($part in ($target -split ';')) {
            if ($part -match '^\s*(http|https)\s*=\s*(.+)$') {
                $chosen = $Matches[2].Trim()
                if ($Matches[1].ToLower() -eq 'http') { break }
            }
        }
        if ($chosen) { $target = $chosen }
    }
    $target = $target -replace '^(https?|socks5?)://', ''
    $target = $target.TrimEnd('/')
    if ($target -match '^(\[[^\]]+\]|[^:\s]+):(\d+)$') {
        $p = [int]$Matches[2]
        if ($p -ge 1 -and $p -le 65535) {
            $result.Host = $Matches[1]
            $result.Port = $p
            $result.Normalized = "$($Matches[1]):$p"
        }
    }
    return $result
}

function Resolve-ProxyInput {
    param([string]$RawInput)
    if ([string]::IsNullOrWhiteSpace($RawInput)) { return $null }
    $s = $RawInput.Trim() -replace '^(https?|socks5?)://', ''
    $s = $s.TrimEnd('/')
    if ($s -match '^\d+$') {
        $p = [int]$s
        if ($p -ge 1 -and $p -le 65535) {
            return @{ Host = '127.0.0.1'; Port = $p; Normalized = "127.0.0.1:$p" }
        }
        return $null
    }
    if ($s -match '^(\[[^\]]+\]|[^:\s]+):(\d+)$') {
        $p = [int]$Matches[2]
        if ($p -ge 1 -and $p -le 65535) {
            return @{ Host = $Matches[1]; Port = $p; Normalized = "$($Matches[1]):$p" }
        }
    }
    return $null
}

function Normalize-DetectedExePath {
    param(
        [string]$CandidatePath,
        [hashtable]$AppSpec
    )
    if ([string]::IsNullOrWhiteSpace($CandidatePath) -or -not (Test-Path -LiteralPath $CandidatePath -ErrorAction SilentlyContinue)) {
        return $null
    }
    $resolved = (Resolve-Path -LiteralPath $CandidatePath).Path
    if ($AppSpec.PreferParentStub) {
        $dir = Split-Path -Parent $resolved
        $dirLeaf = Split-Path -Leaf $dir
        if ($dirLeaf -match '^app-[0-9]') {
            $parentDir = Split-Path -Parent $dir
            if ($parentDir) {
                $parentStub = Join-Path $parentDir $AppSpec.ExeName
                if (Test-Path -LiteralPath $parentStub -ErrorAction SilentlyContinue) {
                    return (Resolve-Path -LiteralPath $parentStub).Path
                }
            }
        }
    }
    return $resolved
}

function Find-AppExe {
    param(
        [hashtable]$AppSpec,
        [string]$HintPath
    )

    $exeName = $AppSpec.ExeName

    if (-not [string]::IsNullOrWhiteSpace($HintPath)) {
        $p = $HintPath.Trim().Trim('"')
        if ((Test-Path -LiteralPath $p) -and ((Get-Item -LiteralPath $p).PSIsContainer)) {
            $p = Join-Path $p $exeName
        }
        $normalized = Normalize-DetectedExePath -CandidatePath $p -AppSpec $AppSpec
        if ($normalized) { return $normalized }
        throw "Provided path for $($AppSpec.DisplayName) does not exist: $HintPath"
    }

    $sh = New-Object -ComObject WScript.Shell
    $startMenuDir = if ($env:APPDATA) { Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs' } else { '' }
    $desktopDir = [Environment]::GetFolderPath('Desktop')
    $shortcutCandidates = @()
    if ($startMenuDir) {
        $shortcutCandidates += (Join-Path $startMenuDir "$($AppSpec.ShortcutName).bak")
        $shortcutCandidates += (Join-Path $startMenuDir $AppSpec.ShortcutName)
    }
    if ($desktopDir) {
        $shortcutCandidates += (Join-Path $desktopDir $AppSpec.ShortcutName)
    }
    foreach ($lnkPath in $shortcutCandidates) {
        if (Test-Path -LiteralPath $lnkPath -ErrorAction SilentlyContinue) {
            try {
                $t = $sh.CreateShortcut($lnkPath).TargetPath
                if ($t -and ($t -like "*\$exeName") -and (Test-Path -LiteralPath $t -ErrorAction SilentlyContinue)) {
                    return (Normalize-DetectedExePath -CandidatePath $t -AppSpec $AppSpec)
                }
            } catch {}
        }
    }

    try {
        $proc = Get-Process -Name $AppSpec.ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($proc -and $proc.Path -and (Test-Path -LiteralPath $proc.Path -ErrorAction SilentlyContinue)) {
            return (Normalize-DetectedExePath -CandidatePath $proc.Path -AppSpec $AppSpec)
        }
    } catch {}

    $uninstallPaths = @(
        'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*',
        'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*',
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'
    )
    foreach ($regPath in $uninstallPaths) {
        try {
            $entries = Get-ItemProperty $regPath -ErrorAction SilentlyContinue | Where-Object $AppSpec.UninstallFilter
            foreach ($e in $entries) {
                if ($e.InstallLocation) {
                    $c = Join-Path $e.InstallLocation.Trim('"') $exeName
                    if (Test-Path -LiteralPath $c -ErrorAction SilentlyContinue) {
                        return (Normalize-DetectedExePath -CandidatePath $c -AppSpec $AppSpec)
                    }
                }
                if ($e.DisplayIcon) {
                    $iconPath = ($e.DisplayIcon -split ',')[0].Trim().Trim('"')
                    if (($iconPath -like "*\$exeName") -and (Test-Path -LiteralPath $iconPath -ErrorAction SilentlyContinue)) {
                        return (Normalize-DetectedExePath -CandidatePath $iconPath -AppSpec $AppSpec)
                    }
                }
            }
        } catch {}
    }

    foreach ($c in $AppSpec.CommonPaths) {
        if ($c -and (Test-Path -LiteralPath $c -ErrorAction SilentlyContinue)) {
            return (Normalize-DetectedExePath -CandidatePath $c -AppSpec $AppSpec)
        }
    }

    $cmd = Get-Command $exeName -ErrorAction SilentlyContinue
    if ($cmd -and $cmd.Source -and (Test-Path -LiteralPath $cmd.Source -ErrorAction SilentlyContinue)) {
        return (Normalize-DetectedExePath -CandidatePath $cmd.Source -AppSpec $AppSpec)
    }

    return $null
}

function Extract-CustomLaunchArgs {
    param(
        [string]$TargetPath,
        [string]$RawArguments,
        [string]$ExeName = 'Antigravity.exe'
    )
    $leaf = if ($TargetPath) { [System.IO.Path]::GetFileName($TargetPath.Trim().Trim('"')) } else { '' }
    $argsText = if ($null -ne $RawArguments) { [string]$RawArguments } else { '' }
    if ($leaf -ieq $ExeName) {
        return $argsText.Trim()
    }
    if (($leaf -ieq 'wscript.exe' -or $leaf -ieq 'cscript.exe') -and
        $argsText -match '^\s*(?:"[^"]*launch-with-sysproxy\.vbs"|[^\s"]*launch-with-sysproxy\.vbs)\s*(.*)$') {
        return $Matches[1].Trim()
    }
    return ''
}

function Merge-LaunchArgs {
    param([string[]]$ArgChunks)
    $tokens = New-Object System.Collections.Generic.List[string]
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    $hasRemoteDebugPort = $false
    $tokenRegex = [regex]'(?:"(?:\\.|[^"\\])*"|''[^'']*''|\S)+'

    foreach ($chunk in $ArgChunks) {
        if ([string]::IsNullOrWhiteSpace($chunk)) { continue }
        $tokenMatches = $tokenRegex.Matches($chunk)
        for ($idx = 0; $idx -lt $tokenMatches.Count; $idx++) {
            $tok = $tokenMatches[$idx].Value
            if (-not $tok) { continue }
            if ($tok -match '^--remote-debugging-port(?:=|$)') {
                $normalized = $tok
                if ($tok -eq '--remote-debugging-port' -and ($idx + 1) -lt $tokenMatches.Count) {
                    $nextTok = $tokenMatches[$idx + 1].Value
                    if ($nextTok -match '^["'']?\d+["'']?$') {
                        $portVal = $nextTok.Trim('"', "'")
                        $normalized = "--remote-debugging-port=$portVal"
                        $idx++
                    }
                }
                if ($hasRemoteDebugPort) { continue }
                $hasRemoteDebugPort = $true
                if ($seen.Add($normalized)) {
                    $tokens.Add($normalized)
                }
                continue
            }
            if ($seen.Add($tok)) {
                $tokens.Add($tok)
            }
        }
    }
    return ($tokens -join ' ')
}

Write-Host '=== Antigravity / Gemini Desktop Proxy Setup ===' -ForegroundColor Cyan

$appSpecs = [ordered]@{
    Antigravity = @{
        Id                     = 'Antigravity'
        DisplayName            = 'Antigravity'
        ExeName                = 'Antigravity.exe'
        ProcessName            = 'Antigravity'
        ShortcutName           = 'Antigravity.lnk'
        ShortcutDescription    = 'Antigravity'
        VbsSubDir              = 'Antigravity'
        DefaultExeRel          = 'Programs\antigravity\Antigravity.exe'
        SyncVscodeSettings              = $true
        CheckAntigravityExtras          = $true
        PreferParentStub                = $false
        EnableGeminiNativeProxyResolver = $false
        UninstallFilter        = { $_.DisplayName -like '*Antigravity*' }
        CommonPaths            = @(
            (Join-Path $env:LOCALAPPDATA 'Programs\antigravity\Antigravity.exe'),
            (Join-Path $env:ProgramFiles 'Antigravity\Antigravity.exe'),
            (Join-Path ${env:ProgramFiles(x86)} 'Antigravity\Antigravity.exe'),
            (Join-Path $env:LOCALAPPDATA 'Antigravity\Antigravity.exe')
        )
    }
    Gemini = @{
        Id                     = 'Gemini'
        DisplayName            = 'Gemini Desktop'
        ExeName                = 'Gemini.exe'
        ProcessName            = 'Gemini'
        ShortcutName           = 'Gemini.lnk'
        ShortcutDescription    = 'Gemini'
        VbsSubDir              = 'gemini'
        DefaultExeRel          = 'Google\Gemini\Gemini.exe'
        SyncVscodeSettings              = $false
        CheckAntigravityExtras          = $false
        PreferParentStub                = $true
        EnableGeminiNativeProxyResolver = $true
        UninstallFilter        = { $_.DisplayName -eq 'Gemini' -or $_.DisplayName -like 'Gemini *' -or $_.DisplayName -like '*Google Gemini*' }
        CommonPaths            = @(
            (Join-Path $env:LOCALAPPDATA 'Google\Gemini\Gemini.exe'),
            (Join-Path $env:LOCALAPPDATA 'Programs\Gemini\Gemini.exe'),
            (Join-Path $env:ProgramFiles 'Google\Gemini\Gemini.exe'),
            (Join-Path $env:ProgramFiles 'Gemini\Gemini.exe'),
            (Join-Path ${env:ProgramFiles(x86)} 'Google\Gemini\Gemini.exe'),
            (Join-Path $env:LOCALAPPDATA 'Gemini\Gemini.exe')
        )
    }
}

# 1. Detect installed applications (Antigravity & Gemini Desktop) and select target(s)
$antigravityHint = ''
$geminiHint = $GeminiExePath
$inferredApp = $App

if (-not [string]::IsNullOrWhiteSpace($ExePath)) {
    if ($inferredApp -eq 'Gemini' -and [string]::IsNullOrWhiteSpace($geminiHint)) {
        $geminiHint = $ExePath
    } elseif ([string]::IsNullOrWhiteSpace($inferredApp) -and [string]::IsNullOrWhiteSpace($geminiHint) -and
        ($ExePath.Trim().Trim('"') -match '(?:^|[\\/])Gemini(?:\.exe)?$')) {
        $geminiHint = $ExePath
        $inferredApp = 'Gemini'
    } else {
        $antigravityHint = $ExePath
        if ([string]::IsNullOrWhiteSpace($inferredApp)) {
            $inferredApp = if (-not [string]::IsNullOrWhiteSpace($geminiHint)) { 'All' } else { 'Antigravity' }
        }
    }
} elseif ([string]::IsNullOrWhiteSpace($inferredApp) -and -not [string]::IsNullOrWhiteSpace($geminiHint)) {
    $inferredApp = 'Gemini'
}

$detectedExes = [ordered]@{}
$detectedExes['Antigravity'] = Find-AppExe -AppSpec $appSpecs['Antigravity'] -HintPath $antigravityHint
$detectedExes['Gemini'] = Find-AppExe -AppSpec $appSpecs['Gemini'] -HintPath $geminiHint

foreach ($appId in @('Antigravity', 'Gemini')) {
    $spec = $appSpecs[$appId]
    if ($detectedExes[$appId]) {
        Write-Host "[OK] $($spec.DisplayName) detected: $($detectedExes[$appId])" -ForegroundColor Green
    } else {
        Write-Host "[INFO] $($spec.DisplayName) not detected." -ForegroundColor Yellow
    }
}

$selectedAppIds = @()
if ($inferredApp -eq 'Antigravity') {
    $selectedAppIds = @('Antigravity')
} elseif ($inferredApp -eq 'Gemini') {
    $selectedAppIds = @('Gemini')
} elseif ($inferredApp -eq 'All') {
    $selectedAppIds = @('Antigravity', 'Gemini')
} elseif ($NonInteractive) {
    foreach ($appId in @('Antigravity', 'Gemini')) {
        if ($detectedExes[$appId]) { $selectedAppIds += $appId }
    }
    if ($selectedAppIds.Count -eq 0) {
        throw 'Neither Antigravity.exe nor Gemini.exe was found. Pass -ExePath or -GeminiExePath.'
    }
} else {
    $hasAg = [bool]$detectedExes['Antigravity']
    $hasGem = [bool]$detectedExes['Gemini']
    Write-Host ''
    Write-Host 'Select application(s) to configure:' -ForegroundColor Cyan
    if ($hasAg -and $hasGem) {
        Write-Host '  [1] Antigravity'
        Write-Host '  [2] Gemini Desktop'
        Write-Host '  [3] Both (Antigravity + Gemini Desktop) (default)'
        $appAns = (Read-Host 'Enter 1, 2, or 3 (Press Enter for 3)').Trim()
        switch ($appAns) {
            '1' { $selectedAppIds = @('Antigravity') }
            '2' { $selectedAppIds = @('Gemini') }
            default { $selectedAppIds = @('Antigravity', 'Gemini') }
        }
    } elseif ($hasAg) {
        Write-Host '  [1] Antigravity (default)'
        Write-Host '  [2] Gemini Desktop (enter path manually)'
        Write-Host '  [3] Both (enter Gemini Desktop path manually)'
        $appAns = (Read-Host 'Enter 1, 2, or 3 (Press Enter for 1)').Trim()
        switch ($appAns) {
            '2' { $selectedAppIds = @('Gemini') }
            '3' { $selectedAppIds = @('Antigravity', 'Gemini') }
            default { $selectedAppIds = @('Antigravity') }
        }
    } elseif ($hasGem) {
        Write-Host '  [1] Gemini Desktop (default)'
        Write-Host '  [2] Antigravity (enter path manually)'
        Write-Host '  [3] Both (enter Antigravity path manually)'
        $appAns = (Read-Host 'Enter 1, 2, or 3 (Press Enter for 1)').Trim()
        switch ($appAns) {
            '2' { $selectedAppIds = @('Antigravity') }
            '3' { $selectedAppIds = @('Antigravity', 'Gemini') }
            default { $selectedAppIds = @('Gemini') }
        }
    } else {
        Write-Host '[WARN] Neither Antigravity.exe nor Gemini.exe could be auto-detected.' -ForegroundColor Yellow
        Write-Host '  [1] Antigravity (enter path manually)'
        Write-Host '  [2] Gemini Desktop (enter path manually)'
        Write-Host '  [3] Both (enter paths manually)'
        $appAns = (Read-Host 'Enter 1, 2, or 3 (Press Enter to cancel)').Trim()
        switch ($appAns) {
            '1' { $selectedAppIds = @('Antigravity') }
            '2' { $selectedAppIds = @('Gemini') }
            '3' { $selectedAppIds = @('Antigravity', 'Gemini') }
            default { throw 'Setup cancelled: no application selected.' }
        }
    }
}

$selectedTargets = @()
foreach ($appId in $selectedAppIds) {
    $spec = $appSpecs[$appId]
    $exe = $detectedExes[$appId]
    if (-not $exe -and -not $NonInteractive) {
        Write-Host "[WARN] Could not auto-detect $($spec.ExeName)." -ForegroundColor Yellow
        $manual = Read-Host "Please paste the full path to $($spec.ExeName) (or its folder), or press Enter to cancel"
        if (-not [string]::IsNullOrWhiteSpace($manual)) {
            $exe = Find-AppExe -AppSpec $spec -HintPath $manual
        }
    }
    if (-not $exe) {
        $hintFlag = if ($appId -eq 'Gemini') { '-GeminiExePath' } else { '-ExePath' }
        throw "$($spec.ExeName) not found. Please install $($spec.DisplayName) or pass $hintFlag `"C:\path\to\$($spec.ExeName)`"."
    }
    $selectedTargets += @{
        Spec    = $spec
        ExePath = $exe
        AppDir  = (Split-Path -Parent $exe)
    }
}
$targetLabel = ($selectedTargets | ForEach-Object { $_.Spec.DisplayName }) -join ' & '
Write-Host "[INFO] Target application(s): $targetLabel" -ForegroundColor Cyan

# 2. Detect Windows system proxy & active local ports
$inetKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings'
$inetProps = Get-ItemProperty -LiteralPath $inetKey -ErrorAction SilentlyContinue
$proxyEnable = if ($null -ne $inetProps.ProxyEnable) { [int]$inetProps.ProxyEnable } else { 0 }
$proxyServer = if ($null -ne $inetProps.ProxyServer) { [string]$inetProps.ProxyServer } else { '' }
$autoConfigUrl = if ($null -ne $inetProps.AutoConfigURL) { [string]$inetProps.AutoConfigURL } else { '' }

$parsed = Parse-ProxyEndpoint -ProxyServer $proxyServer
$sysReachable = $false
if ($proxyEnable -eq 1 -and $parsed.Host -and $parsed.Port -gt 0) {
    $sysReachable = Test-TcpPort -HostName $parsed.Host -PortNum $parsed.Port
}

if ($proxyEnable -eq 1 -and $parsed.Port -gt 0) {
    if ($sysReachable) {
        Write-Host "[OK] Windows system proxy enabled: $($parsed.Normalized) (reachable)" -ForegroundColor Green
    } else {
        Write-Host "[WARN] Windows system proxy enabled: $($parsed.Normalized) (NOT reachable right now)" -ForegroundColor Yellow
    }
} elseif (-not [string]::IsNullOrWhiteSpace($autoConfigUrl)) {
    Write-Host "[WARN] PAC AutoConfigURL detected: $autoConfigUrl (manual HTTP proxy host:port is recommended)" -ForegroundColor Yellow
} else {
    Write-Host '[INFO] Windows system proxy is currently disabled (ProxyEnable = 0).' -ForegroundColor Yellow
}

$commonPorts = @(7890, 7897, 7891, 10809, 10808, 1080, 1081, 8080, 8888, 20171, 2080)
$listeningPorts = @()
foreach ($cp in $commonPorts) {
    if (Test-TcpPort -HostName '127.0.0.1' -PortNum $cp -TimeoutMs 250) {
        $listeningPorts += $cp
    }
}
if ($listeningPorts.Count -gt 0) {
    Write-Host "[INFO] Listening local proxy port(s) detected: $($listeningPorts -join ', ')" -ForegroundColor Cyan
}

# 3. Choose proxy mode & resolve endpoint
$cliEndpoint = $null
if (-not [string]::IsNullOrWhiteSpace($ProxyAddress)) {
    $cliEndpoint = Resolve-ProxyInput -RawInput $ProxyAddress
    if (-not $cliEndpoint) {
        throw "Invalid -ProxyAddress value: $ProxyAddress (expected e.g. 7890 or 192.168.1.10:7890)"
    }
} elseif ($Port -gt 0) {
    if ($Port -lt 1 -or $Port -gt 65535) { throw "Invalid -Port value: $Port" }
    $cliEndpoint = @{ Host = '127.0.0.1'; Port = $Port; Normalized = "127.0.0.1:$Port" }
}

$selectedMode = $Mode
$dedicatedProxy = ''

if ([string]::IsNullOrWhiteSpace($selectedMode)) {
    if ($cliEndpoint) {
        $selectedMode = 'System'
    } elseif ($SkipProxyCheck -or $NonInteractive) {
        $selectedMode = 'System'
    } else {
        Write-Host ''
        Write-Host "Select proxy mode for ${targetLabel}:" -ForegroundColor Cyan
        Write-Host '  [1] Follow Windows System Proxy (default; auto-tracks port changes / on-off)'
        Write-Host "  [2] Dedicated Proxy for $targetLabel Only (leave Windows system proxy untouched)"
        $modeAns = Read-Host 'Enter 1 or 2 (Press Enter for 1)'
        if ($modeAns.Trim() -eq '2') {
            $selectedMode = 'Dedicated'
        } else {
            $selectedMode = 'System'
        }
    }
}

if ($selectedMode -eq 'Dedicated') {
    if ($cliEndpoint) {
        $ep = $cliEndpoint
    } else {
        $suggested = ''
        if ($proxyEnable -eq 1 -and $parsed.Normalized) {
            $suggested = $parsed.Normalized
        } elseif ($listeningPorts.Count -gt 0) {
            $suggested = "127.0.0.1:$($listeningPorts[0])"
        }

        if ($NonInteractive) {
            if (-not $suggested) {
                throw 'Dedicated mode with -NonInteractive requires -ProxyAddress or -Port (no active proxy detected).'
            }
            $ep = Resolve-ProxyInput -RawInput $suggested
        } else {
            $ep = $null
            while (-not $ep) {
                if ($suggested) {
                    $ans = Read-Host "Enter dedicated proxy port or IP:Port for $targetLabel (Press Enter for $suggested)"
                    if ([string]::IsNullOrWhiteSpace($ans)) { $ans = $suggested }
                } else {
                    $ans = Read-Host 'Enter dedicated proxy port (e.g. 7890) or IP:Port (e.g. 192.168.1.10:7890)'
                }
                $ep = Resolve-ProxyInput -RawInput $ans
                if (-not $ep) {
                    Write-Host '[WARN] Invalid format. Use a port (e.g. 7890) or Host:Port (e.g. 192.168.1.10:7890).' -ForegroundColor Yellow
                }
            }
        }
    }
    $dedicatedProxy = $ep.Normalized
    $ok = Test-TcpPort -HostName $ep.Host -PortNum $ep.Port
    if ($ok) {
        Write-Host "[OK] Dedicated proxy for ${targetLabel}: $dedicatedProxy (reachable; Windows system proxy untouched)" -ForegroundColor Green
    } else {
        Write-Host "[WARN] Dedicated proxy set to $dedicatedProxy (not reachable right now; Windows system proxy untouched)" -ForegroundColor Yellow
    }
} else {
    # Follow Windows System Proxy
    if ($cliEndpoint) {
        Set-ItemProperty -LiteralPath $inetKey -Name 'ProxyEnable' -Value 1 -Type DWord
        Set-ItemProperty -LiteralPath $inetKey -Name 'ProxyServer' -Value $cliEndpoint.Normalized -Type String
        $ok = Test-TcpPort -HostName $cliEndpoint.Host -PortNum $cliEndpoint.Port
        Write-Host "[OK] Windows system proxy set to $($cliEndpoint.Normalized) (reachable: $ok)" -ForegroundColor Green
    } elseif (-not $SkipProxyCheck -and -not $NonInteractive) {
        if ($proxyEnable -eq 1 -and $sysReachable -and $parsed.Normalized) {
            $ans = Read-Host "Press Enter to keep $($parsed.Normalized), or enter a new port / IP:Port to update system proxy"
            if (-not [string]::IsNullOrWhiteSpace($ans)) {
                $ep = Resolve-ProxyInput -RawInput $ans
                if ($ep) {
                    Set-ItemProperty -LiteralPath $inetKey -Name 'ProxyEnable' -Value 1 -Type DWord
                    Set-ItemProperty -LiteralPath $inetKey -Name 'ProxyServer' -Value $ep.Normalized -Type String
                    $ok = Test-TcpPort -HostName $ep.Host -PortNum $ep.Port
                    Write-Host "[OK] Windows system proxy updated to $($ep.Normalized) (reachable: $ok)" -ForegroundColor Green
                } else {
                    Write-Host '[WARN] Invalid port or IP:Port ignored; keeping current system proxy.' -ForegroundColor Yellow
                }
            }
        } else {
            if ($listeningPorts.Count -gt 0) {
                $suggested = "127.0.0.1:$($listeningPorts[0])"
                $ans = Read-Host "Press Enter to enable system proxy on $suggested, enter another port / IP:Port, or type 'skip'"
                if ([string]::IsNullOrWhiteSpace($ans)) { $ans = $suggested }
            } else {
                $ans = Read-Host 'Enter port (e.g. 7890) or IP:Port (e.g. 192.168.1.10:7890) to enable system proxy, or press Enter to skip'
            }
            if (-not [string]::IsNullOrWhiteSpace($ans) -and $ans.Trim().ToLower() -notin @('skip', 'n', 'no')) {
                $ep = Resolve-ProxyInput -RawInput $ans
                if ($ep) {
                    Set-ItemProperty -LiteralPath $inetKey -Name 'ProxyEnable' -Value 1 -Type DWord
                    Set-ItemProperty -LiteralPath $inetKey -Name 'ProxyServer' -Value $ep.Normalized -Type String
                    $ok = Test-TcpPort -HostName $ep.Host -PortNum $ep.Port
                    Write-Host "[OK] Windows system proxy enabled at $($ep.Normalized) (reachable: $ok)" -ForegroundColor Green
                } else {
                    Write-Host '[WARN] Invalid port or IP:Port ignored; system proxy unchanged.' -ForegroundColor Yellow
                }
            } else {
                Write-Host '[INFO] Left Windows system proxy unchanged.'
            }
        }
    }
}

# 4. Self-contained launch-with-sysproxy.vbs template
$vbsTemplate = @'
Option Explicit

Const DEDICATED_PROXY = "__DEDICATED_PROXY__"
Const SYNC_VSCODE_SETTINGS = __SYNC_VSCODE_SETTINGS__

Dim sh, fso, env, proxyEnable, proxyServer, httpProxy, httpsProxy, socksProxy
Dim parts, part, eqPos, k, v, exePath, cmd, i, arg, dedicatedHostPort, hasProxyFlag

Set sh = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
Set env = sh.Environment("PROCESS")

Function StripScheme(rawVal)
    Dim s
    s = Trim(CStr(rawVal))
    If LCase(Left(s, 7)) = "http://" Then s = Mid(s, 8)
    If LCase(Left(s, 8)) = "https://" Then s = Mid(s, 9)
    If LCase(Left(s, 9)) = "socks5://" Then s = Mid(s, 10)
    If LCase(Left(s, 8)) = "socks://" Then s = Mid(s, 9)
    StripScheme = s
End Function

httpProxy = ""
httpsProxy = ""
socksProxy = ""
dedicatedHostPort = StripScheme(DEDICATED_PROXY)

If Len(dedicatedHostPort) > 0 Then
    httpProxy = dedicatedHostPort
    httpsProxy = dedicatedHostPort
    socksProxy = dedicatedHostPort
Else
    proxyEnable = 0
    proxyServer = ""

    On Error Resume Next
    proxyEnable = sh.RegRead("HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings\ProxyEnable")
    proxyServer = Trim(CStr(sh.RegRead("HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings\ProxyServer")))
    On Error GoTo 0

    If proxyEnable = 1 And Len(proxyServer) > 0 Then
        If InStr(proxyServer, "=") > 0 Then
            parts = Split(proxyServer, ";")
            For Each part In parts
                eqPos = InStr(part, "=")
                If eqPos > 0 Then
                    k = LCase(Trim(Left(part, eqPos - 1)))
                    v = Trim(Mid(part, eqPos + 1))
                    If k = "http" Then httpProxy = v
                    If k = "https" Then httpsProxy = v
                    If k = "socks" Or k = "socks5" Then socksProxy = v
                End If
            Next
            If httpProxy = "" And httpsProxy <> "" Then httpProxy = httpsProxy
            If httpsProxy = "" And httpProxy <> "" Then httpsProxy = httpProxy
            If socksProxy = "" Then socksProxy = httpProxy
        Else
            httpProxy = proxyServer
            httpsProxy = proxyServer
            socksProxy = proxyServer
        End If

        httpProxy = StripScheme(httpProxy)
        httpsProxy = StripScheme(httpsProxy)
        socksProxy = StripScheme(socksProxy)
    End If
End If

If Len(httpProxy) > 0 Then
    env("HTTP_PROXY") = "http://" & httpProxy
    env("http_proxy") = "http://" & httpProxy
    env("HTTPS_PROXY") = "http://" & httpsProxy
    env("https_proxy") = "http://" & httpsProxy
    env("ALL_PROXY") = "socks5://" & socksProxy
    env("NO_PROXY") = "localhost,127.0.0.1,::1"
    env("no_proxy") = "localhost,127.0.0.1,::1"
Else
    On Error Resume Next
    env.Remove("HTTP_PROXY")
    env.Remove("http_proxy")
    env.Remove("HTTPS_PROXY")
    env.Remove("https_proxy")
    env.Remove("ALL_PROXY")
    On Error GoTo 0
End If

Function SetJsonKey(jsonText, keyName, rawValue)
    Dim re, escapedKey, openBrace, prefix, suffix, nl
    escapedKey = Replace(keyName, ".", "\.")
    Set re = New RegExp
    re.Pattern = "(^|[\r\n][ \t]*|[{,][ \t]*)([""']" & escapedKey & "[""'][ \t]*:[ \t]*)(""(?:[^""\\]|\\.)*""|true|false|null|-?\d+(?:\.\d+)?)"
    re.Global = False
    re.IgnoreCase = False
    re.Multiline = True

    If re.Test(jsonText) Then
        SetJsonKey = re.Replace(jsonText, "$1$2" & rawValue)
        Exit Function
    End If

    openBrace = InStr(jsonText, "{")
    If openBrace <= 0 Then
        SetJsonKey = jsonText
        Exit Function
    End If

    prefix = Left(jsonText, openBrace)
    suffix = Mid(jsonText, openBrace + 1)

    If InStr(jsonText, vbCrLf) > 0 Then
        nl = vbCrLf
    Else
        nl = vbLf
    End If

    SetJsonKey = prefix & nl & "  """ & keyName & """: " & rawValue & "," & suffix
End Function

Sub UpdateSettingsJson(filePath, proxyUrl)
    On Error Resume Next
    Dim folderPath, stm, content, newContent, trimmed
    folderPath = fso.GetParentFolderName(filePath)
    If Not fso.FolderExists(folderPath) Then Exit Sub

    content = ""
    If fso.FileExists(filePath) Then
        Set stm = CreateObject("ADODB.Stream")
        stm.Type = 2
        stm.Charset = "utf-8"
        stm.Open
        stm.LoadFromFile filePath
        content = stm.ReadText(-1)
        stm.Close
        If Err.Number <> 0 Then
            Err.Clear
            Exit Sub
        End If
    End If

    If Len(content) > 0 Then
        If AscW(Left(content, 1)) = &HFEFF Then
            content = Mid(content, 2)
        End If
    End If

    trimmed = Trim(Replace(Replace(Replace(content, vbCr, ""), vbLf, ""), vbTab, ""))

    If Len(trimmed) = 0 Or trimmed = "{}" Then
        If Len(proxyUrl) > 0 Then
            newContent = "{" & vbCrLf & _
                "  ""http.proxy"": """ & proxyUrl & """," & vbCrLf & _
                "  ""http.proxySupport"": ""override""," & vbCrLf & _
                "  ""http.proxyStrictSSL"": false" & vbCrLf & _
                "}" & vbCrLf
        Else
            newContent = "{" & vbCrLf & _
                "  ""http.proxy"": """"," & vbCrLf & _
                "  ""http.proxySupport"": ""on""" & vbCrLf & _
                "}" & vbCrLf
        End If
    Else
        newContent = content
        If Len(proxyUrl) > 0 Then
            newContent = SetJsonKey(newContent, "http.proxy", """" & proxyUrl & """")
            newContent = SetJsonKey(newContent, "http.proxySupport", """override""")
            newContent = SetJsonKey(newContent, "http.proxyStrictSSL", "false")
        Else
            newContent = SetJsonKey(newContent, "http.proxy", """""")
            newContent = SetJsonKey(newContent, "http.proxySupport", """on""")
        End If
    End If

    If Len(newContent) > 0 Then
        Dim utf8Stm, binStm, hdr
        Set utf8Stm = CreateObject("ADODB.Stream")
        utf8Stm.Type = 2
        utf8Stm.Charset = "utf-8"
        utf8Stm.Open
        utf8Stm.WriteText newContent
        utf8Stm.Position = 0
        utf8Stm.Type = 1
        If utf8Stm.Size >= 3 Then
            hdr = utf8Stm.Read(3)
            If Not (AscB(MidB(hdr, 1, 1)) = &HEF And AscB(MidB(hdr, 2, 1)) = &HBB And AscB(MidB(hdr, 3, 1)) = &HBF) Then
                utf8Stm.Position = 0
            End If
        End If
        Set binStm = CreateObject("ADODB.Stream")
        binStm.Type = 1
        binStm.Open
        If utf8Stm.Position < utf8Stm.Size Then
            binStm.Write utf8Stm.Read(-1)
        End If
        binStm.SaveToFile filePath, 2
        binStm.Close
        utf8Stm.Close
    End If
    On Error GoTo 0
End Sub

Dim appData, proxyUrlForJson
If SYNC_VSCODE_SETTINGS Then
    appData = sh.ExpandEnvironmentStrings("%APPDATA%")
    If Len(httpProxy) > 0 Then
        proxyUrlForJson = "http://" & httpProxy
    Else
        proxyUrlForJson = ""
    End If
    UpdateSettingsJson appData & "\Antigravity\User\settings.json", proxyUrlForJson
    UpdateSettingsJson appData & "\Antigravity IDE\User\settings.json", proxyUrlForJson
End If

Function FormatCmdArg(rawArg)
    Dim s, reQuote, reTrail
    s = CStr(rawArg)
    If Len(s) = 0 Or InStr(s, " ") > 0 Or InStr(s, vbTab) > 0 Or InStr(s, """") > 0 Then
        Set reQuote = New RegExp
        reQuote.Pattern = "(\\*)" & """"
        reQuote.Global = True
        s = reQuote.Replace(s, "$1$1\""")

        Set reTrail = New RegExp
        reTrail.Pattern = "(\\*)$"
        reTrail.Global = False
        s = reTrail.Replace(s, "$1$1")

        FormatCmdArg = """" & s & """"
    Else
        FormatCmdArg = s
    End If
End Function

exePath = __EXE_EXPR__
cmd = """" & exePath & """"
hasProxyFlag = False
For i = 0 To WScript.Arguments.Count - 1
    arg = WScript.Arguments(i)
    If LCase(Left(arg, 14)) = "--proxy-server" Then hasProxyFlag = True
    cmd = cmd & " " & FormatCmdArg(arg)
Next

If Len(dedicatedHostPort) > 0 And Not hasProxyFlag Then
    cmd = cmd & " --proxy-server=""http://" & httpProxy & """ --proxy-bypass-list=""localhost;127.0.0.1;::1"""
End If

sh.CurrentDirectory = fso.GetParentFolderName(exePath)
sh.Run cmd, 1, False
'@

# 5. Generate VBS launcher(s) and backup/update Start Menu & Desktop shortcuts
$startMenuDir = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
if (-not (Test-Path -LiteralPath $startMenuDir)) {
    New-Item -ItemType Directory -Path $startMenuDir -Force | Out-Null
}
$desktopDir = [Environment]::GetFolderPath('Desktop')
$sh = New-Object -ComObject WScript.Shell
$sysDir = [Environment]::GetFolderPath('System')
$wscriptExe = if ($sysDir) { Join-Path $sysDir 'wscript.exe' } else { 'C:\Windows\System32\wscript.exe' }

$results = @()
foreach ($target in $selectedTargets) {
    $spec = $target.Spec
    $exe = $target.ExePath
    $appDir = $target.AppDir

    $defaultExe = Join-Path $env:LOCALAPPDATA $spec.DefaultExeRel
    $vbsExeExpr = if ($exe -ieq $defaultExe) {
        'sh.ExpandEnvironmentStrings("%LOCALAPPDATA%\' + $spec.DefaultExeRel + '")'
    } else {
        '"' + $exe + '"'
    }
    $syncFlag = if ($spec.SyncVscodeSettings) { 'True' } else { 'False' }

    $dstDir = Join-Path $env:APPDATA $spec.VbsSubDir
    if (-not (Test-Path -LiteralPath $dstDir)) {
        New-Item -ItemType Directory -Path $dstDir -Force | Out-Null
    }
    $vbsPath = Join-Path $dstDir 'launch-with-sysproxy.vbs'
    $vbsBody = $vbsTemplate.
        Replace('__DEDICATED_PROXY__', $dedicatedProxy).
        Replace('__SYNC_VSCODE_SETTINGS__', $syncFlag).
        Replace('__EXE_EXPR__', $vbsExeExpr)
    [System.IO.File]::WriteAllText($vbsPath, $vbsBody, [System.Text.Encoding]::ASCII)

    $startMenuLnk = Join-Path $startMenuDir $spec.ShortcutName
    $desktopLnk = Join-Path $desktopDir $spec.ShortcutName

    if ((Test-Path -LiteralPath $startMenuLnk) -and -not (Test-Path -LiteralPath "$startMenuLnk.bak")) {
        Copy-Item -LiteralPath $startMenuLnk -Destination "$startMenuLnk.bak"
    }

    $argChunks = New-Object System.Collections.Generic.List[string]
    if (-not [string]::IsNullOrWhiteSpace($ExtraArgs)) {
        $argChunks.Add($ExtraArgs)
    }
    if (-not $NoPreserveArgs) {
        foreach ($existingPath in @($startMenuLnk, $desktopLnk)) {
            if (Test-Path -LiteralPath $existingPath) {
                try {
                    $existingSc = $sh.CreateShortcut($existingPath)
                    $extracted = Extract-CustomLaunchArgs -TargetPath ([string]$existingSc.TargetPath) -RawArguments ([string]$existingSc.Arguments) -ExeName $spec.ExeName
                    if ($extracted) { $argChunks.Add($extracted) }
                } catch {}
            }
        }
        if ($spec.CheckAntigravityExtras) {
            try {
                $uriCmd = (Get-ItemProperty -LiteralPath 'HKCU:\Software\Classes\antigravity\shell\open\command' -ErrorAction SilentlyContinue).'(default)'
                if ($uriCmd -and $uriCmd -match '(?:^|\s)(--remote-debugging-port(?:=\S+|\s+\d+)?)') {
                    $argChunks.Add($Matches[1])
                }
            } catch {}
            if ($env:USERPROFILE -and (Test-Path -LiteralPath (Join-Path $env:USERPROFILE '.gemini\config\plugins\usage-monitor'))) {
                $argChunks.Add('--remote-debugging-port=0')
            }
        }
    }
    $mergedExtraArgs = Merge-LaunchArgs -ArgChunks $argChunks.ToArray()
    $finalShortcutArgs = if ($mergedExtraArgs) { "`"$vbsPath`" $mergedExtraArgs" } else { "`"$vbsPath`"" }

    foreach ($path in @($startMenuLnk, $desktopLnk)) {
        $lnk = $sh.CreateShortcut($path)
        $lnk.TargetPath = $wscriptExe
        $lnk.Arguments = $finalShortcutArgs
        $lnk.WorkingDirectory = $appDir
        $lnk.IconLocation = "$exe,0"
        $lnk.Description = $spec.ShortcutDescription
        $lnk.Save()
    }

    $enabledNativeProxyResolver = $false
    if ($spec.EnableGeminiNativeProxyResolver) {
        $geminiRegKey = 'HKCU:\Software\Google\GeminiApp'
        if (-not (Test-Path -LiteralPath $geminiRegKey)) {
            New-Item -Path $geminiRegKey -Force | Out-Null
        }
        New-ItemProperty -LiteralPath $geminiRegKey -Name 'EnableProxyResolver' -Value 1 -PropertyType DWord -Force | Out-Null
        $enabledNativeProxyResolver = $true
    }

    $results += @{
        Id                         = $spec.Id
        DisplayName                = $spec.DisplayName
        Exe                        = $exe
        VbsPath                    = $vbsPath
        ExtraArgs                  = $mergedExtraArgs
        StartMenuLnk               = $startMenuLnk
        DesktopLnk                 = $desktopLnk
        EnabledNativeProxyResolver = $enabledNativeProxyResolver
    }
}

$modeDisplay = if ($dedicatedProxy) { "Dedicated ($targetLabel Only: $dedicatedProxy)" } else { 'Follow Windows System Proxy' }
Write-Host ''
Write-Host '=== Setup Complete ===' -ForegroundColor Green
Write-Host "  Proxy Mode  : $modeDisplay"
$includedGemini = $false
foreach ($r in $results) {
    if ($r.Id -eq 'Gemini') { $includedGemini = $true }
    Write-Host ''
    Write-Host "  [$($r.DisplayName)]" -ForegroundColor Cyan
    Write-Host "    Executable  : $($r.Exe)"
    Write-Host "    Launcher VBS: $($r.VbsPath)"
    if ($r.EnabledNativeProxyResolver) {
        Write-Host '    OAuth Proxy : HKCU\Software\Google\GeminiApp\EnableProxyResolver = 1'
    }
    if ($r.ExtraArgs) {
        Write-Host "    Extra Args  : $($r.ExtraArgs)"
    }
    Write-Host "    Start Menu  : $($r.StartMenuLnk)"
    Write-Host "    Desktop     : $($r.DesktopLnk)"
}
Write-Host ''
if ($includedGemini -and $dedicatedProxy) {
    Write-Host '[NOTE] Gemini Desktop native OAuth sign-in/token refresh reads Windows system proxy (EnableProxyResolver = 1) rather than dedicated proxy flags. Ensure Windows system proxy is enabled when signing in (or use -Mode System).' -ForegroundColor Yellow
}
Write-Host "Tip: If $targetLabel is currently running, Quit it from the system tray icon, then relaunch via the shortcut." -ForegroundColor Cyan
