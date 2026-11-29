$ErrorActionPreference = "Stop"

$workspaceRoot = $PSScriptRoot
$apiDirectory = Join-Path $workspaceRoot "SkillSwap.API"
$apiProject = Join-Path $apiDirectory "SkillSwap.API.csproj"
$frontendDirectory = Join-Path $workspaceRoot "SkillSwap.Frontend"
$apiUrl = "http://localhost:5138"
$frontendUrl = "http://localhost:5500"
$apiLog = Join-Path $env:TEMP "SkillSwap.API.log"
$apiErrorLog = Join-Path $env:TEMP "SkillSwap.API-error.log"
$frontendLog = Join-Path $env:TEMP "SkillSwap.Frontend.log"
$frontendErrorLog = Join-Path $env:TEMP "SkillSwap.Frontend-error.log"
$frontendIpv6Log = Join-Path $env:TEMP "SkillSwap.Frontend-ipv6.log"
$frontendIpv6ErrorLog = Join-Path $env:TEMP "SkillSwap.Frontend-ipv6-error.log"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "The .NET SDK is required. Install the .NET 10 SDK and retry."
}

$python = Get-Command python -ErrorAction SilentlyContinue
$pythonLauncher = Get-Command py -ErrorAction SilentlyContinue
if (-not $python -and -not $pythonLauncher) {
    throw "Python 3 is required to serve the frontend. Install Python and retry."
}

$processes = Get-CimInstance Win32_Process
$apiProcesses = $processes | Where-Object {
    $_.Name -in @("dotnet.exe", "SkillSwap.API.exe") -and
    $_.CommandLine -and
    ($_.CommandLine.IndexOf($apiDirectory, [StringComparison]::OrdinalIgnoreCase) -ge 0)
}
foreach ($process in $apiProcesses) {
    if (Get-Process -Id $process.ProcessId -ErrorAction SilentlyContinue) {
        Stop-Process -Id $process.ProcessId -Force
    }
}

$frontendProcesses = $processes | Where-Object {
    $_.Name -in @("python.exe", "py.exe") -and
    $_.CommandLine -and
    $_.CommandLine.Contains("http.server") -and
    $_.CommandLine -match "(?<!\d)5500(?!\d)"
}
foreach ($process in $frontendProcesses) {
    if (Get-Process -Id $process.ProcessId -ErrorAction SilentlyContinue) {
        Stop-Process -Id $process.ProcessId -Force
    }
}

$apiArguments = 'run --project "{0}" --launch-profile http' -f $apiProject
$apiProcess = Start-Process -FilePath "dotnet" -ArgumentList $apiArguments `
    -WorkingDirectory $workspaceRoot -PassThru -WindowStyle Hidden `
    -RedirectStandardOutput $apiLog -RedirectStandardError $apiErrorLog

$apiReady = $false
for ($attempt = 0; $attempt -lt 90; $attempt++) {
    if ($apiProcess.HasExited) {
        $errorText = if (Test-Path $apiErrorLog) { Get-Content $apiErrorLog -Raw } else { "" }
        throw "SkillSwap.API exited during startup. Details: $errorText"
    }
    try {
        $null = Invoke-WebRequest -UseBasicParsing "$apiUrl/api/health" -TimeoutSec 2
        $apiReady = $true
        break
    } catch {
        Start-Sleep -Seconds 1
    }
}
if (-not $apiReady) {
    throw "SkillSwap.API did not become ready at $apiUrl. Check $apiLog and $apiErrorLog."
}

if ($python) {
    $frontendFile = $python.Source
    $frontendArguments = '-m http.server 5500 --bind 0.0.0.0 --directory "{0}"' -f $frontendDirectory
} else {
    $frontendFile = $pythonLauncher.Source
    $frontendArguments = '-3 -m http.server 5500 --bind 0.0.0.0 --directory "{0}"' -f $frontendDirectory
}
$frontendProcess = Start-Process -FilePath $frontendFile -ArgumentList $frontendArguments `
    -WorkingDirectory $workspaceRoot -PassThru -WindowStyle Hidden `
    -RedirectStandardOutput $frontendLog -RedirectStandardError $frontendErrorLog
$frontendIpv6Arguments = '-m http.server 5500 --bind ::1 --directory "{0}"' -f $frontendDirectory
$frontendIpv6Process = Start-Process -FilePath $frontendFile -ArgumentList $frontendIpv6Arguments `
    -WorkingDirectory $workspaceRoot -PassThru -WindowStyle Hidden `
    -RedirectStandardOutput $frontendIpv6Log -RedirectStandardError $frontendIpv6ErrorLog

$frontendCheckUrls = @("$frontendUrl/dev-login.html", "http://127.0.0.1:5500/dev-login.html")
foreach ($checkUrl in $frontendCheckUrls) {
    $frontendReady = $false
    for ($attempt = 0; $attempt -lt 15; $attempt++) {
        if ($frontendProcess.HasExited -or $frontendIpv6Process.HasExited) {
            $errorText = @($frontendErrorLog, $frontendIpv6ErrorLog) |
                Where-Object { Test-Path $_ } |
                ForEach-Object { Get-Content $_ -Raw }
            throw "SkillSwap.Frontend server exited during startup. Details: $($errorText -join [Environment]::NewLine)"
        }
        try {
            $response = Invoke-WebRequest -UseBasicParsing $checkUrl -TimeoutSec 2
            if ($response.StatusCode -eq 200 -and $response.Content.Contains("Quick Login")) {
                $frontendReady = $true
                break
            }
        } catch {
            Start-Sleep -Seconds 1
        }
    }
    if (-not $frontendReady) {
        throw "SkillSwap.Frontend did not serve dev-login.html at $checkUrl. Check $frontendLog and $frontendErrorLog."
    }
}

Start-Process "$frontendUrl/dev-login.html"
Write-Host "SkillSwap.API is ready at $apiUrl (PID $($apiProcess.Id))."
Write-Host "SkillSwap.Frontend is ready at $frontendUrl (PID $($frontendProcess.Id)); it is also available on 127.0.0.1."
Write-Host "Logs: $apiLog, $apiErrorLog, $frontendLog, $frontendErrorLog, $frontendIpv6Log, $frontendIpv6ErrorLog"
