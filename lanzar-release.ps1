<#
Compila la aplicación entera en Release y la abre. Es la misma carpeta que se copia a los equipos.

  .\lanzar-release.ps1

Necesita el SDK de .NET 10. Para instalarlo: winget install Microsoft.DotNet.SDK.10
#>
$ErrorActionPreference = 'Stop'
$proyecto = Join-Path $PSScriptRoot 'ContadorAsesoria\ContadorAsesoria.csproj'
$ejecutable = Join-Path $PSScriptRoot 'ContadorAsesoria\bin\Release\net10.0-windows10.0.17763.0\ContadorAsesoria.exe'

$sdks = if (Get-Command dotnet -ErrorAction SilentlyContinue) { dotnet --list-sdks }
if (-not ($sdks -match '^(1\d|[2-9]\d)\.')) {
    Write-Host 'Falta el SDK de .NET 10. Instálelo con: winget install Microsoft.DotNet.SDK.10' -ForegroundColor Red
    exit 1
}

dotnet build $proyecto -c Release -v quiet -clp:ErrorsOnly --no-incremental
if ($LASTEXITCODE -ne 0) {
    Write-Host 'No se ha podido compilar. Si la aplicación está abierta, ciérrela y vuelva a intentarlo.' -ForegroundColor Red
    exit 1
}

# Si Windows bloquea la aplicación, se cierra nada más abrirse y sin dar explicaciones.
$fallo = $null
try {
    $app = Start-Process $ejecutable -PassThru
    $null = $app.Handle # sin esto, PowerShell 5.1 no conserva el código de salida
    $limite = (Get-Date).AddSeconds(30)
    while (-not $app.WaitForExit(300) -and (Get-Date) -lt $limite) {
        $app.Refresh()
        if ($app.MainWindowHandle -ne 0) { break }
    }
    if ($app.HasExited -and $app.ExitCode -ne 0) { $fallo = 'se ha cerrado nada más abrirse, con el código 0x{0:X8}' -f $app.ExitCode }
    elseif (-not $app.HasExited -and $app.MainWindowHandle -eq 0) { $fallo = 'sigue en marcha, pero no ha mostrado ninguna ventana en 30 segundos' }
}
catch {
    $fallo = $_.Exception.Message
}

if ($fallo) {
    Write-Host "Se ha compilado, pero no se ha podido abrir: $fallo" -ForegroundColor Red
    $control = Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' -ErrorAction SilentlyContinue
    if ($control.VerifiedAndReputablePolicyState -eq 1) {
        Write-Host 'Este equipo tiene activo Smart App Control, que bloquea los programas sin firmar como este. Pruébela en otro equipo.'
    }
    else {
        Write-Host 'Mire el registro de errores: %LocalAppData%\ContadorAsesoria\registro.txt'
    }
    exit 1
}
Write-Host "Abierta: $ejecutable"
