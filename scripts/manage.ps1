param(
    [ValidateSet('status', 'start', 'stop', 'once', 'restore', 'reveal', 'settings', 'build', 'install', 'uninstall')]
    [string]$Action = 'status',
    [string]$Target = ''
)

$ErrorActionPreference = 'Stop'

$BaseDir = Split-Path -Parent $PSScriptRoot
$BuildScriptPath = Join-Path $PSScriptRoot 'build.ps1'
$ExePath = Join-Path $BaseDir 'HideTrayIcons.exe'
$TargetsPath = Join-Path $BaseDir 'targets.txt'
$LogPath = Join-Path $BaseDir 'hide-tray.log'
$LegacyTaskName = 'HideTrayIcons'
$RunRegPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$RunRegName = 'HideTrayIcons'

function Stop-DaemonProcess {
    $procs = Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue
    if (-not $procs) {
        return
    }
    if (Test-Path $ExePath) {
        & $ExePath --stop | Out-Null
        for ($i = 0; $i -lt 30; $i++) {
            Start-Sleep -Milliseconds 100
            if (-not (Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue)) {
                return
            }
        }
    }
    Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
}

function Remove-LegacyTask {
    $task = Get-ScheduledTask -TaskName $LegacyTaskName -ErrorAction SilentlyContinue
    if ($task) {
        if ($task.State -eq 'Running') {
            Stop-ScheduledTask -TaskName $LegacyTaskName -ErrorAction SilentlyContinue
        }
        Unregister-ScheduledTask -TaskName $LegacyTaskName -Confirm:$false
        Write-Output "Removed legacy scheduled task '\$LegacyTaskName'."
    }
}

function Invoke-Build {
    if (-not (Test-Path $BuildScriptPath)) {
        throw "Build script not found: $BuildScriptPath"
    }
    & $BuildScriptPath -OutputPath $ExePath -StopRunning
}

function Start-DaemonProcess {
    if (-not (Test-Path $ExePath)) {
        throw "Executable not found: $ExePath"
    }
    $running = Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue
    if ($running) {
        Write-Output "HideTrayIcons.exe is already running (PID=$($running[0].Id))."
        return
    }
    Start-Process -FilePath $ExePath -ArgumentList '--autostart' -WorkingDirectory $BaseDir
    Start-Sleep -Milliseconds 400
}

function Invoke-Install {
    if (-not (Test-Path $ExePath)) {
        Invoke-Build
    }
    Stop-DaemonProcess
    Remove-LegacyTask

    $runVal = "`"$ExePath`" --autostart"
    New-ItemProperty -Path $RunRegPath -Name $RunRegName -Value $runVal -PropertyType String -Force | Out-Null
    Write-Output "Configured HKCU Run autostart: $RunRegName = $runVal"

    Start-DaemonProcess
}

switch ($Action) {
    'build' {
        Invoke-Build
    }
    'install' {
        Invoke-Install
    }
    'start' {
        Start-DaemonProcess
    }
    'stop' {
        Stop-DaemonProcess
        Write-Output "HideTrayIcons stopped."
    }
    'once' {
        if (-not (Test-Path $ExePath)) { throw "Executable not found: $ExePath" }
        & $ExePath --once | ForEach-Object { $_ }
    }
    'restore' {
        if (-not (Test-Path $ExePath)) { throw "Executable not found: $ExePath" }
        if ([string]::IsNullOrWhiteSpace($Target)) {
            & $ExePath --restore | ForEach-Object { $_ }
        }
        else {
            & $ExePath --restore $Target | ForEach-Object { $_ }
        }
    }
    'reveal' {
        if (-not (Test-Path $ExePath)) { throw "Executable not found: $ExePath" }
        & $ExePath --reveal | ForEach-Object { $_ }
    }
    'settings' {
        if (-not (Test-Path $ExePath)) { throw "Executable not found: $ExePath" }
        & $ExePath --settings | ForEach-Object { $_ }
    }
    'status' {
        Write-Output "=== Autostart (HKCU\...\Run) ==="
        $runProp = Get-ItemProperty -Path $RunRegPath -Name $RunRegName -ErrorAction SilentlyContinue
        if ($runProp) {
            Write-Output ("Enabled: {0}" -f $runProp.$RunRegName)
        }
        else {
            Write-Output "Disabled (not in HKCU\...\Run)"
        }
        $legacy = Get-ScheduledTask -TaskName $LegacyTaskName -ErrorAction SilentlyContinue
        if ($legacy) {
            Write-Output ("Legacy Task: \$LegacyTaskName still exists (State=$($legacy.State))")
        }
        else {
            Write-Output "Legacy Task: none"
        }

        Write-Output "`n=== Daemon Process ==="
        $procs = Get-Process -Name 'HideTrayIcons' -ErrorAction SilentlyContinue
        if ($procs) {
            foreach ($p in $procs) {
                $memMb = [Math]::Round($p.WorkingSet64 / 1MB, 1)
                Write-Output ("PID={0} | WorkingSet={1} MB | StartTime={2}" -f $p.Id, $memMb, $p.StartTime)
            }
        }
        else {
            Write-Output "HideTrayIcons.exe is not running."
        }

        Write-Output "`n=== Targets ($TargetsPath) ==="
        if (Test-Path $TargetsPath) {
            $rules = Get-Content $TargetsPath -Encoding UTF8 | ForEach-Object { $_.Trim() } | Where-Object { $_ -and -not $_.StartsWith('#') }
            if ($rules) {
                Write-Output ("Rules: " + ($rules -join ', '))
            }
            else {
                Write-Output "Rules: (none)"
            }
        }
        else {
            Write-Output "targets.txt not found."
        }

        if (Test-Path $ExePath) {
            Write-Output "`n=== Tray Status ==="
            & $ExePath --status | ForEach-Object { $_ }
        }

        if (Test-Path $LogPath) {
            Write-Output "`n=== Recent Log (last 10 lines) ==="
            Get-Content $LogPath -Encoding UTF8 -Tail 10 | ForEach-Object { $_ }
        }
    }
    'uninstall' {
        Stop-DaemonProcess
        if (Test-Path $ExePath) {
            & $ExePath --restore | ForEach-Object { $_ }
        }
        Remove-ItemProperty -Path $RunRegPath -Name $RunRegName -ErrorAction SilentlyContinue
        Remove-LegacyTask
        Write-Output "Removed autostart entry '$RunRegName'."
        Write-Output "Files in '$BaseDir' were kept; delete the folder manually if no longer needed."
    }
}
