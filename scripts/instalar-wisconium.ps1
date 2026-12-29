# Installs Wisconium for the current user and registers it with Windows as a browser (links, .pdf, .html).
# Everything goes under HKCU / the user's folders: no administrator needed. Undo with desinstalar-wisconium.ps1.
$ErrorActionPreference = 'Stop'
$src  = Join-Path $PSScriptRoot 'Wisconium'
$dest = Join-Path $env:LOCALAPPDATA 'Programs\Wisconium'
$exe  = Join-Path $dest 'Wisconium.exe'

# Close an installed copy that is running, so its files can be replaced.
Get-Process Wisconium -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } |
    ForEach-Object { $_.CloseMainWindow() | Out-Null; $_.WaitForExit(10000) | Out-Null }

New-Item -ItemType Directory -Force $dest | Out-Null

# The browser used to be called RazzbarOS: replace that installation. Your data moves the first time Wisconium opens.
$old = Join-Path $env:LOCALAPPDATA 'Programs\RazzbarOS'
Get-Process RazzbarOS, Wisconium -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$old\*" } |
    ForEach-Object { $_.CloseMainWindow() | Out-Null; if (-not $_.WaitForExit(10000)) { throw 'Cierra RazzbarOS y vuelve a ejecutar este archivo.' } }
Remove-Item 'HKCU:\Software\Classes\RazzbarOSHTML' -Recurse -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\Clients\StartMenuInternet\RazzbarOS' -Recurse -ErrorAction SilentlyContinue
Remove-ItemProperty 'HKCU:\Software\RegisteredApplications' -Name RazzbarOS -ErrorAction SilentlyContinue
foreach ($ext in '.pdf', '.htm', '.html') { Remove-ItemProperty "HKCU:\Software\Classes\$ext\OpenWithProgids" -Name RazzbarOSHTML -ErrorAction SilentlyContinue }
Remove-Item (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\RazzbarOS.lnk') -ErrorAction SilentlyContinue
if ($PSScriptRoot -notlike "$old*") { Remove-Item $old -Recurse -Force -ErrorAction SilentlyContinue }

Copy-Item (Join-Path $src '*') $dest -Recurse -Force
Write-Host "Copiado a $dest"

# Creates the key only if missing (never wipes an existing key), then sets the given values.
function Set-Values($path, $values) {
    if (-not (Test-Path $path)) { New-Item -Path $path -Force | Out-Null }
    foreach ($name in $values.Keys) { Set-ItemProperty -Path $path -Name $name -Value $values[$name] }
}

$icon = Join-Path $dest 'wisconium.ico'  # a separate .ico, so Windows never reuses an old cached icon of the exe
$cls  = 'HKCU:\Software\Classes\WisconiumHTML'
Set-Values $cls                      @{ '(default)' = 'Documento de Wisconium' }
Set-Values "$cls\DefaultIcon"        @{ '(default)' = $icon }
Set-Values "$cls\Application"        @{ ApplicationName = 'Wisconium'; ApplicationIcon = $icon }
Set-Values "$cls\shell\open\command" @{ '(default)' = "`"$exe`" `"%1`"" }

$app = 'HKCU:\Software\Clients\StartMenuInternet\Wisconium'
Set-Values $app                       @{ '(default)' = 'Wisconium' }
Set-Values "$app\DefaultIcon"         @{ '(default)' = $icon }
Set-Values "$app\shell\open\command"  @{ '(default)' = "`"$exe`"" }
Set-Values "$app\Capabilities"        @{ ApplicationName = 'Wisconium'; ApplicationDescription = 'Navegador ligero sin bloatware'; ApplicationIcon = $icon }
Set-Values "$app\Capabilities\URLAssociations"  @{ http = 'WisconiumHTML'; https = 'WisconiumHTML' }
Set-Values "$app\Capabilities\FileAssociations" @{ '.pdf' = 'WisconiumHTML'; '.htm' = 'WisconiumHTML'; '.html' = 'WisconiumHTML' }
Set-Values "$app\Capabilities\StartMenu"        @{ StartMenuInternet = 'Wisconium' }
Set-Values 'HKCU:\Software\RegisteredApplications' @{ Wisconium = 'Software\Clients\StartMenuInternet\Wisconium\Capabilities' }

# Show Wisconium in "Abrir con" for these files.
foreach ($ext in '.pdf', '.htm', '.html') { Set-Values "HKCU:\Software\Classes\$ext\OpenWithProgids" @{ WisconiumHTML = '' } }
Write-Host 'Registrado en Windows como navegador'

$lnk = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Wisconium.lnk'
$sc = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
$sc.TargetPath = $exe; $sc.WorkingDirectory = $dest; $sc.IconLocation = $icon; $sc.Save()
Write-Host 'Acceso directo creado en el menu Inicio'

Start-Process 'ms-settings:defaultapps'
Write-Host ''
Write-Host 'Listo. En la ventana de Aplicaciones predeterminadas, pulsa "Explorador web" y elige Wisconium.'
Read-Host 'Pulsa Enter para cerrar'
