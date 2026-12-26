<#
Compila la aplicación en este equipo y publica la versión en GitHub Releases.

  .\publicar.ps1 -SoloCompilar     genera publicado\ContadorAsesoria.exe y no publica nada
  .\publicar.ps1                   pasa las pruebas, compila y publica (pide confirmación)

Necesita el SDK de .NET 8 y GitHub CLI (gh) con la sesión iniciada.
Con Smart App Control activo, Windows no deja ejecutar las pruebas en local: use -OmitirPruebas
después de comprobar que han pasado en GitHub Actions.
#>
param(
    [switch]$SoloCompilar,
    [switch]$OmitirPruebas
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$proyecto = 'ContadorAsesoria\ContadorAsesoria.csproj'
$ejecutable = 'publicado\ContadorAsesoria.exe'

function Assert-Exito([string]$mensaje) {
    if ($LASTEXITCODE -ne 0) { throw $mensaje }
}

$version = ([xml](Get-Content $proyecto -Raw -Encoding UTF8)).SelectSingleNode('//Version').InnerText
$etiqueta = "v$version"

if (-not $SoloCompilar) {
    if (git status --porcelain) { throw 'Hay cambios sin guardar en git. Haga commit antes de publicar.' }
    if ((git branch --show-current) -ne 'master') { throw 'Las versiones se publican desde la rama master.' }

    git fetch --quiet --tags origin
    Assert-Exito 'No se pudo consultar GitHub.'
    if ((git rev-parse HEAD) -ne (git rev-parse origin/master)) { throw 'master no coincide con GitHub. Haga git pull o git push antes.' }
    if (git tag --list $etiqueta) { throw "La versión $version ya está publicada. Suba <Version> en $proyecto." }
}

if (-not $OmitirPruebas -and -not $SoloCompilar) {
    dotnet test ContadorAsesoria.UnitTests -c Release
    Assert-Exito 'Las pruebas no han pasado. No se publica.'
}

dotnet publish $proyecto -c Release -r win-x64 --self-contained `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publicado
Assert-Exito 'No se pudo compilar.'

$tamano = [math]::Round((Get-Item $ejecutable).Length / 1MB)
Write-Host "Generado $ejecutable, versión $version ($tamano MB)."
if ($SoloCompilar) { return }

if ((Read-Host "¿Publicar $etiqueta para todos los usuarios? (s/n)") -ne 's') {
    Write-Host 'No se ha publicado nada.'
    return
}

# Primero como borrador: así ningún equipo encuentra una versión sin el ejecutable subido.
gh release create $etiqueta $ejecutable --target master --title $etiqueta --generate-notes --draft
Assert-Exito 'No se pudo crear la versión en GitHub.'
gh release edit $etiqueta --draft=false --latest
Assert-Exito 'La versión ha quedado como borrador en GitHub; publíquela desde la web.'
Write-Host "Publicada $etiqueta."
