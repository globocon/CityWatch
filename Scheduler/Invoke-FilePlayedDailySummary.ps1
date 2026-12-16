<#
  Invoke-FilePlayedDailySummary.ps1

  Calls the daily "Sound files played" email endpoint on CityWatch.Web. Written
  for Windows Task Scheduler.

  The endpoint builds and sends the email; this script makes the call and
  reports whether it was accepted. The email covers YESTERDAY (Melbourne/Sydney
  date) and is sent even when nothing was played, as "0 plays" - so a morning
  with no email means the task did not run or failed.

  USAGE
      .\Invoke-FilePlayedDailySummary.ps1 -BaseUrl "https://test.c4i-system.com"

      # Send an earlier day again
      .\Invoke-FilePlayedDailySummary.ps1 -BaseUrl "https://test.c4i-system.com" -Date 2026-12-04

  REGISTERING THE TASK (run elevated, on the web server)

      $ps     = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
      $script = "C:\CityWatch\Scheduler\Invoke-FilePlayedDailySummary.ps1"
      $base   = "https://your-server"

      # 6am every day
      schtasks /Create /TN "CityWatch File Played Daily Summary" /SC DAILY /ST 06:00 `
        /TR "`"$ps`" -NoProfile -ExecutionPolicy Bypass -File `"$script`" -BaseUrl `"$base`"" `
        /RU SYSTEM /RL HIGHEST /F

      Keep the start time after 3am Melbourne time, when the day has also ended
      in Western Australia.

  SETTINGS - the Email section of CityWatch.Web's appsettings.json
      FilePlayedSummaryToAddress      who receives it; comma separate several
      FilePlayedSummaryIncludeVideos  true also counts strobe light videos
      TestModeRedirectTo              while set, everything goes here instead

  EXIT CODES - Task Scheduler shows these as "Last Run Result"
      0  the email was handed to the mail server
      1  the endpoint returned an error status, or could not be reached
      2  the log folder could not be created

  NOTES
    - No credentials: the endpoint is anonymous, like the log dump ones.
    - Every successful call sends an email, so running it twice sends two.
    - A failure is recorded in the SchedulerTaskErrors table.
#>

[CmdletBinding()]
param(
    # e.g. https://test.c4i-system.com - no trailing path.
    [Parameter(Mandatory = $true)]
    [string] $BaseUrl,

    # yyyy-MM-dd. Leave out for yesterday, which is what the scheduled task wants.
    [ValidatePattern('^\d{4}-\d{2}-\d{2}$')]
    [string] $Date,

    [ValidateRange(10, 3600)]
    [int] $TimeoutSeconds = 300,

    # Defaults to a Logs folder beside this script.
    [string] $LogPath,

    # Keep this many days of log files.
    [ValidateRange(1, 3650)]
    [int] $LogRetentionDays = 90
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# ----------------------------------------------------------------- logging --

if (-not $LogPath) {
    $LogPath = Join-Path $PSScriptRoot 'Logs'
}

try {
    if (-not (Test-Path $LogPath)) {
        New-Item -ItemType Directory -Path $LogPath -Force | Out-Null
    }
}
catch {
    Write-Error "Could not create the log folder '$LogPath': $($_.Exception.Message)"
    exit 2
}

$logFile = Join-Path $LogPath ("FilePlayedDailySummary-{0}.log" -f (Get-Date -Format 'yyyyMM'))

function Write-Log {
    param([string] $Message, [string] $Level = 'INFO')

    $line = "{0} [{1}] {2}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Level, $Message

    Write-Output $line
    try {
        Add-Content -Path $logFile -Value $line -Encoding utf8
    }
    catch {
        # A log that cannot be written must not fail the run it is logging.
    }
}

# ------------------------------------------------------------------- call ---

$url = "{0}/api/FilePlayedSummary/Send" -f $BaseUrl.TrimEnd('/')
if ($Date) { $url += "?date=$Date" }

Write-Log "File played summary starting. GET $url (timeout ${TimeoutSeconds}s)"

# Windows PowerShell 5.1 can still default to TLS 1.0, which modern servers refuse.
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
}
catch {
    Write-Log "Could not set TLS 1.2: $($_.Exception.Message)" 'WARN'
}

$started = Get-Date
$exitCode = 0

try {
    $response = Invoke-WebRequest -Uri $url -Method Get -TimeoutSec $TimeoutSeconds -UseBasicParsing

    $elapsed = [int]((Get-Date) - $started).TotalSeconds
    $body = if ($response.Content) { $response.Content.Trim() } else { '' }

    Write-Log "HTTP $($response.StatusCode) after ${elapsed}s. Response: $body"

    if ($response.StatusCode -ge 200 -and $response.StatusCode -lt 300) {
        Write-Log "File played summary sent."
    }
    else {
        Write-Log "File played summary returned an unexpected status." 'ERROR'
        $exitCode = 1
    }
}
catch {
    $elapsed = [int]((Get-Date) - $started).TotalSeconds

    # An HTTP error status arrives here as an exception, so dig the code out
    # when there is one - it separates "the server said no" from "no server".
    $status = ''
    try {
        if ($_.Exception.PSObject.Properties.Name -contains 'Response' -and $_.Exception.Response) {
            $status = " (HTTP $([int]$_.Exception.Response.StatusCode))"
        }
    }
    catch {
    }

    Write-Log "File played summary failed after ${elapsed}s$($status): $($_.Exception.Message)" 'ERROR'
    Write-Log "Check SchedulerTaskErrors - if the server was reached, the reason is there." 'ERROR'
    $exitCode = 1
}

# -------------------------------------------------------------- tidy logs ---

try {
    Get-ChildItem -Path $LogPath -Filter 'FilePlayedDailySummary-*.log' -ErrorAction SilentlyContinue |
        Where-Object { $_.LastWriteTime -lt (Get-Date).AddDays(-$LogRetentionDays) } |
        Remove-Item -Force -ErrorAction SilentlyContinue
}
catch {
    # Housekeeping only.
}

exit $exitCode
