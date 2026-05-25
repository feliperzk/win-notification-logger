$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$packageScript = Join-Path $root "scripts\package-msix.ps1"
$installerSource = Join-Path $root "installer"
$artifactRoot = Join-Path $root "artifacts"
$installerRoot = Join-Path $artifactRoot "installer"
$installerDir = Join-Path $installerRoot "WinNotificationLogger-Setup"
$zipPath = Join-Path $installerRoot "WinNotificationLogger-Setup.zip"
$msixPath = Join-Path $artifactRoot "msix\WinNotificationLogger.msix"
$certificatePath = Join-Path $artifactRoot "cert\WinNotificationLogger.cer"

& $packageScript

if ($LASTEXITCODE -ne 0) {
    throw "package-msix.ps1 falhou com codigo $LASTEXITCODE"
}

Remove-Item -LiteralPath $installerDir, $zipPath -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $installerDir -Force | Out-Null

Copy-Item -LiteralPath $msixPath -Destination (Join-Path $installerDir "WinNotificationLogger.msix") -Force
Copy-Item -LiteralPath $certificatePath -Destination (Join-Path $installerDir "WinNotificationLogger.cer") -Force
Copy-Item -LiteralPath (Join-Path $installerSource "Install.cmd") -Destination $installerDir -Force
Copy-Item -LiteralPath (Join-Path $installerSource "Install.ps1") -Destination $installerDir -Force
Copy-Item -LiteralPath (Join-Path $installerSource "README.txt") -Destination $installerDir -Force

Compress-Archive -Path (Join-Path $installerDir "*") -DestinationPath $zipPath -Force

Write-Host "Instalador gerado: $installerDir"
Write-Host "ZIP gerado: $zipPath"
