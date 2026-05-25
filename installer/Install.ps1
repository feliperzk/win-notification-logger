$ErrorActionPreference = "Stop"

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Invoke-Native {
    param(
        [string]$FilePath,
        [string[]]$Arguments
    )

    & $FilePath @Arguments

    if ($LASTEXITCODE -ne 0) {
        throw "Comando falhou com codigo ${LASTEXITCODE}: $FilePath $($Arguments -join ' ')"
    }
}

if (!(Test-IsAdministrator)) {
    throw "Execute este instalador como Administrador. Use Install.cmd para abrir o prompt UAC automaticamente."
}

$root = $PSScriptRoot
$certificatePath = Join-Path $root "WinNotificationLogger.cer"
$packagePath = Join-Path $root "WinNotificationLogger.msix"

if (!(Test-Path $certificatePath)) {
    throw "Certificado nao encontrado: $certificatePath"
}

if (!(Test-Path $packagePath)) {
    throw "Pacote MSIX nao encontrado: $packagePath"
}

Write-Host "Instalando certificado local..."
Invoke-Native "certutil.exe" @("-addstore", "TrustedPeople", $certificatePath)
Invoke-Native "certutil.exe" @("-addstore", "Root", $certificatePath)

Write-Host "Instalando Win Notification Logger..."
Add-AppxPackage -Path $packagePath -ForceUpdateFromAnyVersion -ForceApplicationShutdown

Write-Host ""
Write-Host "Instalacao concluida."
Write-Host "Abra pelo menu Iniciar: Win Notification Logger"
