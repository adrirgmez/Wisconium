# Removes what instalar-wisconium.ps1 added. Keeps your data (logins, passwords, apps) in AppData\Local\Wisconium.
$dest = Join-Path $env:LOCALAPPDATA 'Programs\Wisconium'
$exe  = Join-Path $dest 'Wisconium.exe'

Get-Process Wisconium -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } |
    ForEach-Object { $_.CloseMainWindow() | Out-Null; $_.WaitForExit(10000) | Out-Null }

Remove-Item 'HKCU:\Software\Classes\WisconiumHTML' -Recurse -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\Clients\StartMenuInternet\Wisconium' -Recurse -ErrorAction SilentlyContinue
Remove-ItemProperty 'HKCU:\Software\RegisteredApplications' -Name Wisconium -ErrorAction SilentlyContinue
foreach ($ext in '.pdf', '.htm', '.html') {
    Remove-ItemProperty "HKCU:\Software\Classes\$ext\OpenWithProgids" -Name WisconiumHTML -ErrorAction SilentlyContinue
}
Remove-Item (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Wisconium.lnk') -ErrorAction SilentlyContinue
Remove-Item $dest -Recurse -Force -ErrorAction SilentlyContinue

Write-Host 'Wisconium desinstalado. Elige otro navegador en Configuracion > Aplicaciones predeterminadas.'
Read-Host 'Pulsa Enter para cerrar'
