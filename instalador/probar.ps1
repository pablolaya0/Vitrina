# Vitrina - Copyright (C) 2026 pablolaya_
# SPDX-License-Identifier: GPL-3.0-only
# Prueba el ciclo completo con la variante "Vitrina Prueba", que no comparte nada con una Vitrina real.
# Antes: instalador\crear.ps1 -Prueba
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
$inst = Get-ChildItem "$raiz\artifacts\prueba\Vitrina-Prueba-Setup-*.exe" | Sort-Object LastWriteTime | Select-Object -Last 1
$app = "$env:LOCALAPPDATA\Programs\Vitrina Prueba"
$exe = "$app\Vitrina.exe"
$datos = "$env:APPDATA\Vitrina Prueba"
$menu = "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Vitrina Prueba.lnk"
$clave = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{0B6B1E52-7D0F-4C36-9B51-7A3C52E1D0AA}_is1'
$inicio = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$registro = "$raiz\artifacts\prueba\instalar.log"
$script:mal = 0
function Test-Paso($texto, $ok) { if ($ok) { "  bien   $texto" } else { $script:mal++; "  FALLO  $texto" } }
function Get-Abierta { Get-Process Vitrina -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } }
# No se usa -Wait: esperaria tambien a la Vitrina que el instalador vuelve a abrir
function Start-Instalar($extra) { $p = Start-Process $inst.FullName -ArgumentList (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$registro`"") + $extra) -PassThru; $null = $p.Handle; if (!$p.WaitForExit(120000)) { return -1 }; $p.ExitCode }
function Start-Desinstalar($extra) {
  Start-Process "$app\unins000.exe" -ArgumentList (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') + $extra) -Wait
  for ($i = 0; $i -lt 40 -and (Test-Path "$app\unins000.exe"); $i++) { Start-Sleep -Milliseconds 250 }
}
function Open-App { Start-Process $exe -ArgumentList '--tray'; for ($i = 0; $i -lt 40 -and !(Test-Path "$app\Datos\webview"); $i++) { Start-Sleep -Milliseconds 250 }; Start-Sleep 1 }

"Instalar"
Test-Paso 'termina sin errores' ((Start-Instalar '/SINWEBVIEW=1') -eq 0)
Test-Paso 'copia el programa' (Test-Path $exe)
Test-Paso 'incluye licencia, privacidad y avisos' ((Test-Path "$app\LICENSE.txt") -and (Test-Path "$app\PRIVACY.txt") -and (Test-Path "$app\PRIVACIDAD.txt") -and (Test-Path "$app\THIRD-PARTY-NOTICES.txt"))
Test-Paso 'crea el acceso del menu Inicio' (Test-Path $menu)
$k = Get-ItemProperty $clave -ErrorAction SilentlyContinue
Test-Paso "aparece en Aplicaciones instaladas ($($k.DisplayName) $($k.DisplayVersion))" ($k.DisplayName -eq 'Vitrina Prueba' -and $k.DisplayVersion)
$log = Get-Content $registro -Encoding UTF8
Test-Paso 'ejecuta el instalador de WebView2 cuando falta' ([bool]($log -match 'WebView2 falta=1') -and [bool]($log -match 'WebView2: c'))
($log | Select-String 'WebView2').Line | ForEach-Object { "         $_" }

"Actualizar con Vitrina abierta"
[IO.File]::WriteAllText("$app\portable.txt", '')   # datos dentro de la carpeta de prueba
Open-App
Test-Paso 'la app instalada arranca' ([bool](Get-Abierta))
Test-Paso 'actualiza sin errores' ((Start-Instalar @()) -eq 0)
Test-Paso 'cierra la version anterior' (!(Get-Abierta))
Test-Paso 'la cierra guardando la biblioteca' (Test-Path "$app\Datos\library.json")
Test-Paso 'no reinstala WebView2 si ya esta' ([bool]((Get-Content $registro) -match 'WebView2 falta=0'))

"Actualizarse desde la propia Vitrina"
Open-App
$antes = (Get-Abierta).Id
Test-Paso 'actualiza sin errores' ((Start-Instalar '/REABRIR=1') -eq 0)
for ($i = 0; $i -lt 40 -and !(Get-Abierta); $i++) { Start-Sleep -Milliseconds 250 }
Test-Paso 'la vuelve a abrir' ((Get-Abierta) -and (Get-Abierta).Id -ne $antes)

"Desinstalar conservando datos, con Vitrina abierta"
New-Item -ItemType Directory -Force $datos | Out-Null; Set-Content "$datos\library.json" '{}'
$previo = (Get-ItemProperty $inicio).Vitrina
if (!$previo) { Set-ItemProperty $inicio Vitrina "`"$exe`" --tray" }
Open-App
Start-Desinstalar @()
Test-Paso 'cierra la app' (!(Get-Abierta))
Test-Paso 'borra el programa' (!(Test-Path $exe))
Test-Paso 'borra el acceso y la entrada de Windows' (!(Test-Path $menu) -and !(Test-Path $clave))
Test-Paso 'conserva la biblioteca' (Test-Path "$datos\library.json")
if ($previo) { Test-Paso 'respeta el inicio con Windows de otra Vitrina' ((Get-ItemProperty $inicio).Vitrina -eq $previo) }
else { Test-Paso 'quita su inicio con Windows' (!(Get-ItemProperty $inicio).Vitrina); Remove-ItemProperty $inicio Vitrina -ErrorAction SilentlyContinue }

"Desinstalar borrando datos"
[void](Start-Instalar @())
Start-Desinstalar '/BORRARDATOS=1'
Test-Paso 'borra la biblioteca' (!(Test-Path $datos))
Test-Paso 'borra el programa' (!(Test-Path $exe))

# Restos propios de la prueba (portable.txt y Datos no los pone el instalador)
if ($app -like '*\Vitrina Prueba' -and (Test-Path $app)) { Remove-Item $app -Recurse -Force -ErrorAction SilentlyContinue }
if ($script:mal) { "`n$($script:mal) con FALLO"; exit 1 } else { "`nTodo bien" }
