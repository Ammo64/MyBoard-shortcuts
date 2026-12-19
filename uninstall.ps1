# MyBoard-shortcuts uninstaller
#   irm https://raw.githubusercontent.com/Ammo64/MyBoard-shortcuts/main/uninstall.ps1 | iex

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    $local = if ($PSCommandPath) { "& '$PSCommandPath'" } else { 'irm https://raw.githubusercontent.com/Ammo64/MyBoard-shortcuts/main/uninstall.ps1 | iex' }
    Start-Process powershell -Verb RunAs -Wait -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', "$local; Start-Sleep 3"
    return
}

Get-Process MyBoardShortcuts -ErrorAction SilentlyContinue | Stop-Process -Force
'MyBoardShortcuts', 'MyBoardShortcuts-AdminCmd' | ForEach-Object {
    Unregister-ScheduledTask -TaskName $_ -Confirm:$false -ErrorAction SilentlyContinue
}
Start-Sleep 1
Remove-Item (Join-Path $env:ProgramData 'MyBoard-shortcuts') -Recurse -Force -ErrorAction SilentlyContinue
Write-Host 'MyBoard-shortcuts removed. Windows shortcuts are back to normal.' -ForegroundColor Green
