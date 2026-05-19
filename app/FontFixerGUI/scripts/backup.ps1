$regPath = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes"

& "$env:windir\System32\reg.exe" export "HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes" `
"$PSScriptRoot\backup.reg" /y

Write-Host "Backup saved."