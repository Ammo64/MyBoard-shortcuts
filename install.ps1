# MyBoard-shortcuts installer
#   Win+Z       close the active window
#   Win+X       minimize the active window
#   Win+Q       open CMD as administrator (no UAC prompt)
#   Win+Delete  shut down the PC
#   Win+B       open the default browser
#   Win+C       open Claude (if installed)
#
# One-line install (PowerShell):
#   irm https://raw.githubusercontent.com/Ammo64/MyBoard-shortcuts/main/install.ps1 | iex

$ErrorActionPreference = 'Stop'
$Repo     = 'https://raw.githubusercontent.com/Ammo64/MyBoard-shortcuts/main'
$Dir      = Join-Path $env:ProgramData 'MyBoard-shortcuts'
$Exe      = Join-Path $Dir 'MyBoardShortcuts.exe'
$Src      = Join-Path $Dir 'MyBoardShortcuts.cs'
$TaskRun  = 'MyBoardShortcuts'
$TaskCmd  = 'MyBoardShortcuts-AdminCmd'

# The user the shortcuts are for (kept across the elevation step).
if (-not $env:MBS_USER) { $env:MBS_USER = [Security.Principal.WindowsIdentity]::GetCurrent().Name }
$User = $env:MBS_USER

# Needs admin once, to create the scheduled tasks. Re-launch elevated if needed.
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host 'Asking for administrator rights (needed once to install)...'
    $local = if ($PSCommandPath) { "& '$PSCommandPath'" } else { "irm $Repo/install.ps1 | iex" }
    Start-Process powershell -Verb RunAs -Wait -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass',
        '-Command', "`$env:MBS_USER='$User'; $local; Start-Sleep 3"
    return
}

Write-Host "Installing MyBoard-shortcuts for $User ..."
New-Item -ItemType Directory -Force $Dir | Out-Null

# Get the source: from next to this script if run from a clone, otherwise from GitHub.
$here = if ($PSCommandPath) { Join-Path (Split-Path $PSCommandPath) 'MyBoardShortcuts.cs' }
if ($here -and (Test-Path $here)) { Copy-Item $here $Src -Force }
else { Invoke-WebRequest "$Repo/MyBoardShortcuts.cs" -UseBasicParsing -OutFile $Src }

# Stop a running copy so the exe can be replaced.
Get-Process MyBoardShortcuts -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep 1

# Compile with the C# compiler that ships with Windows (.NET Framework 4).
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw '.NET Framework 4 compiler (csc.exe) not found.' }
& $csc /nologo /target:winexe /optimize+ "/out:$Exe" $Src
if ($LASTEXITCODE -ne 0) { throw 'Compile failed.' }

$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
    -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances Parallel

# Task 1: start the shortcut program at every sign-in (normal rights).
Register-ScheduledTask -TaskName $TaskRun -Force -Settings $settings `
    -Action (New-ScheduledTaskAction -Execute $Exe) `
    -Trigger (New-ScheduledTaskTrigger -AtLogOn -User $User) `
    -Principal (New-ScheduledTaskPrincipal -UserId $User -LogonType Interactive -RunLevel Limited) | Out-Null

# Task 2: admin CMD, run by Win+Q (highest rights, so no UAC prompt).
Register-ScheduledTask -TaskName $TaskCmd -Force -Settings $settings `
    -Action (New-ScheduledTaskAction -Execute "$env:WINDIR\System32\cmd.exe" -WorkingDirectory '%USERPROFILE%') `
    -Principal (New-ScheduledTaskPrincipal -UserId $User -LogonType Interactive -RunLevel Highest) | Out-Null

Start-ScheduledTask -TaskName $TaskRun
Write-Host ''
Write-Host 'Done! Shortcuts are active now and after every restart:' -ForegroundColor Green
Write-Host '  Win+Z       close window'
Write-Host '  Win+X       minimize window'
Write-Host '  Win+Q       admin CMD'
Write-Host '  Win+Delete  shut down'
Write-Host '  Win+B       default browser'
Write-Host '  Win+C       Claude (if installed)'
