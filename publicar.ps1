<#
Genera el instalador y publica la versión en GitHub Releases. Los equipos que ya tienen el programa
instalado la encuentran solos.

  .\publicar.ps1 -SoloCompilar     genera publicado\ContadorAsesoria-Instalador.exe y no publica nada
  .\publicar.ps1                   pasa las pruebas, lo genera y lo publica (pide confirmación)

Antes hay que subir <Version> en ContadorAsesoria.csproj. Necesita el SDK de .NET 10 y, para publicar,
GitHub CLI (gh) con la sesión iniciada. El compilador del instalador (Inno Setup) se descarga solo.
#>
param([switch]$SoloCompilar)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$proyecto = 'ContadorAsesoria\ContadorAsesoria.csproj'
$archivos = 'publicado\archivos'
$instalador = 'publicado\ContadorAsesoria-Instalador.exe'

function Assert-Exito([string]$mensaje) {
    if ($LASTEXITCODE -ne 0) { throw $mensaje }
}

$xml = [xml](Get-Content $proyecto -Raw -Encoding UTF8)
$version = $xml.SelectSingleNode('//Version').InnerText
$inno = $xml.SelectSingleNode('//PackageDownload[@Include="Tools.InnoSetup"]').Version.Trim('[', ']')
$etiqueta = "v$version"

if (-not $SoloCompilar) {
    if (git status --porcelain) { throw 'Hay cambios sin guardar en git. Haga commit antes de publicar.' }
    if ((git branch --show-current) -ne 'master') { throw 'Las versiones se publican desde la rama master.' }

    git fetch --quiet --tags origin
    Assert-Exito 'No se ha podido consultar GitHub.'
    if ((git rev-parse HEAD) -ne (git rev-parse origin/master)) { throw 'master no coincide con GitHub. Haga git pull o git push antes.' }
    if (git tag --list $etiqueta) { throw "La versión $version ya está publicada. Suba <Version> en $proyecto." }

    dotnet test ContadorAsesoria.UnitTests
    Assert-Exito 'Las pruebas no han pasado. No se publica.'
}

if (Test-Path publicado) { Remove-Item publicado -Recurse -Force }
dotnet publish $proyecto -c Release -o $archivos -v quiet -clp:ErrorsOnly
Assert-Exito 'No se ha podido compilar.'

$paquetes = (dotnet nuget locals global-packages --list) -replace '^[^:]+:\s*', ''
& (Join-Path $paquetes "tools.innosetup\$inno\tools\ISCC.exe") /Q "/DVersion=$version" "/DCarpeta=$archivos" instalador.iss
Assert-Exito 'No se ha podido generar el instalador.'

$tamano = [math]::Round((Get-Item $instalador).Length / 1MB)
Write-Host "Generado $instalador, versión $version ($tamano MB)."
if ($SoloCompilar) { return }

if ((Read-Host "¿Publicar $etiqueta para todos los usuarios? (s/n)") -ne 's') {
    Write-Host 'No se ha publicado nada.'
    return
}

# Primero como borrador: así ningún equipo encuentra una versión sin el instalador subido.
gh release create $etiqueta $instalador --target master --title $etiqueta --generate-notes --draft
Assert-Exito 'No se ha podido crear la versión en GitHub.'
gh release edit $etiqueta --draft=false --latest
Assert-Exito 'La versión ha quedado como borrador en GitHub: publíquela desde la web.'
Write-Host "Publicada $etiqueta."
