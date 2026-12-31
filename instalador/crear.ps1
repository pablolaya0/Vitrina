# Vitrina - Copyright (C) 2026 los autores de Vitrina
# SPDX-License-Identifier: GPL-3.0-only
# Genera el instalador de Vitrina en dist\. Con -Prueba crea la variante aislada en artifacts\.
param([switch]$Prueba, [switch]$SinCompilar)
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
$dotnet = "$env:USERPROFILE\.dotnet\dotnet.exe"
if (!(Test-Path $dotnet)) { $dotnet = 'dotnet' }
$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" | Where-Object { Test-Path $_ } | Select-Object -First 1
if (!$iscc) { throw 'Falta Inno Setup 6: https://jrsoftware.org/isdl.php' }

# Instalador de WebView2: se descarga una vez y siempre se comprueba la firma de Microsoft
$wv = "$PSScriptRoot\descargas\webview2\MicrosoftEdgeWebview2Setup.exe"
if (!(Test-Path $wv)) {
  New-Item -ItemType Directory -Force (Split-Path $wv) | Out-Null
  [Net.ServicePointManager]::SecurityProtocol = 'Tls12'
  (New-Object Net.WebClient).DownloadFile('https://go.microsoft.com/fwlink/p/?LinkId=2124703', $wv)
}
$firma = Get-AuthenticodeSignature $wv
if ($firma.Status -ne 'Valid' -or $firma.SignerCertificate.Subject -notlike '*O=Microsoft Corporation*') { throw 'El instalador de WebView2 no tiene una firma valida de Microsoft.' }

$sal = "$raiz\artifacts\publicar"
if (!$SinCompilar) {
  & $dotnet publish "$raiz\Vitrina.csproj" -c Release --self-contained -v q -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o $sal
  if ($LASTEXITCODE) { throw 'No compila.' }
}
$destino = if ($Prueba) { "$raiz\artifacts\prueba" } else { "$raiz\dist" }
$extra = @(); if ($Prueba) { $extra = @('/DPrueba') }
& $iscc /Qp "/DExe=$sal\Vitrina.exe" "/DSalida=$destino" @extra "$PSScriptRoot\vitrina.iss"
if ($LASTEXITCODE) { throw 'Inno Setup ha fallado.' }
Get-ChildItem $destino -Filter *Instalador*.exe | ForEach-Object { '{0} ({1:N1} MB)' -f $_.FullName, ($_.Length / 1MB) }
