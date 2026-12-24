# Installs the application, starts it, and removes it again. Only meant for a computer that is thrown away afterwards,
# like the ones of GitHub.
param([Parameter(Mandatory)] [string] $Setup)
$ErrorActionPreference = 'Stop'

$program = "$env:LOCALAPPDATA\Programs\LocalCashbook"

function Invoke-Silently([string] $Path) {
    $process = Start-Process $Path -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru -Wait
    if ($process.ExitCode -ne 0) {
        throw "$Path stopped with code $($process.ExitCode)."
    }
}

Write-Output 'Installing, and once more, which is what an update does.'
Invoke-Silently $Setup
Invoke-Silently $Setup

Write-Output 'Starting.'
$app = Start-Process "$program\LocalCashbook.exe" -PassThru
for ($i = 0; $i -lt 60 -and $app.MainWindowTitle -ne 'LocalCashbook'; $i++) {
    Start-Sleep -Milliseconds 500
    $app.Refresh()
}

if ($app.MainWindowTitle -ne 'LocalCashbook') {
    throw 'There was no window within thirty seconds.'
}

[void] $app.CloseMainWindow()
if (-not $app.WaitForExit(15000)) {
    throw 'The application did not close.'
}

Write-Output 'Removing.'
Invoke-Silently "$program\unins000.exe"
if (Test-Path "$program\LocalCashbook.exe") {
    throw 'The application is still there.'
}

if (-not (Test-Path "$env:LOCALAPPDATA\LocalCashbook\app.lock")) {
    throw 'The folder with the ledger is gone, but that one belongs to the owner.'
}
