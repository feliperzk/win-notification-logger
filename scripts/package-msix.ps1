param(
    [switch]$Install,
    [switch]$Unsigned
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$configuration = "Release"
$runtime = "win-x64"
$packageName = "WinNotificationLogger"
$publisher = "CN=WinNotificationLogger"
$publishDir = Join-Path $root "artifacts\publish"
$packageDir = Join-Path $root "artifacts\msix-root"
$outputDir = Join-Path $root "artifacts\msix"
$manifestSource = Join-Path $root "Packaging\Package.appxmanifest"
$manifestTarget = Join-Path $packageDir "AppxManifest.xml"
$msixFileName = if ($Unsigned) { "$packageName.unsigned.msix" } else { "$packageName.msix" }
$msixPath = Join-Path $outputDir $msixFileName
$certDir = Join-Path $root "artifacts\cert"
$certPath = Join-Path $certDir "WinNotificationLogger.cer"
$pfxPath = Join-Path $certDir "WinNotificationLogger.pfx"
$passphraseBytes = New-Object byte[] 24
$randomNumberGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$randomNumberGenerator.GetBytes($passphraseBytes)
$randomNumberGenerator.Dispose()
$pfxPassphrase = [Convert]::ToBase64String($passphraseBytes)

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

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Get-WindowsSdkTool {
    param(
        [string]$ToolName
    )

    $windowsKitsBin = "C:\Program Files (x86)\Windows Kits\10\bin"
    $tool = Get-ChildItem -LiteralPath $windowsKitsBin -Recurse -Filter $ToolName -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match "\\x64\\$ToolName$" } |
        Sort-Object FullName -Descending |
        Select-Object -First 1

    if ($null -eq $tool) {
        throw "$ToolName nao encontrado. Instale o Windows SDK."
    }

    return $tool.FullName
}

$makeAppx = Get-WindowsSdkTool "makeappx.exe"
$signTool = Get-WindowsSdkTool "signtool.exe"

if (!(Test-Path $makeAppx)) {
    throw "makeappx.exe nao encontrado em $makeAppx"
}

if (!(Test-Path $signTool)) {
    throw "signtool.exe nao encontrado em $signTool"
}

Remove-Item -LiteralPath $publishDir, $packageDir, $outputDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $publishDir, $packageDir, $outputDir, $certDir -Force | Out-Null

dotnet restore (Join-Path $root "WinNotificationLogger.csproj") -r $runtime --ignore-failed-sources

if ($LASTEXITCODE -ne 0) {
    throw "dotnet restore falhou com codigo $LASTEXITCODE"
}

dotnet publish (Join-Path $root "WinNotificationLogger.csproj") `
    -c $configuration `
    -r $runtime `
    --no-restore `
    --self-contained false `
    -p:PublishSingleFile=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish falhou com codigo $LASTEXITCODE"
}

Copy-Item -Path (Join-Path $publishDir "*") -Destination $packageDir -Recurse -Force
Copy-Item -LiteralPath $manifestSource -Destination $manifestTarget -Force

$assetsDir = Join-Path $packageDir "Assets"
New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null

Add-Type -AssemblyName System.Drawing

function New-Logo {
    param(
        [string]$Path,
        [int]$Size
    )

    $bitmap = New-Object System.Drawing.Bitmap $Size, $Size
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear([System.Drawing.Color]::FromArgb(37, 99, 235))

    $fontSize = [Math]::Max(12, [int]($Size * 0.34))
    $font = New-Object System.Drawing.Font "Segoe UI", $fontSize, ([System.Drawing.FontStyle]::Bold)
    $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $rect = New-Object System.Drawing.RectangleF 0, 0, $Size, $Size

    $graphics.DrawString("NL", $font, $brush, $rect, $format)
    $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)

    $graphics.Dispose()
    $bitmap.Dispose()
    $font.Dispose()
    $brush.Dispose()
    $format.Dispose()
}

New-Logo -Path (Join-Path $assetsDir "StoreLogo.png") -Size 50
New-Logo -Path (Join-Path $assetsDir "Square44x44Logo.png") -Size 44
New-Logo -Path (Join-Path $assetsDir "Square150x150Logo.png") -Size 150

Invoke-Native $makeAppx @("pack", "/d", $packageDir, "/p", $msixPath, "/o")

$rsa = [System.Security.Cryptography.RSA]::Create(2048)
$request = [System.Security.Cryptography.X509Certificates.CertificateRequest]::new(
    $publisher,
    $rsa,
    [System.Security.Cryptography.HashAlgorithmName]::SHA256,
    [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)

$codeSigningOid = [System.Security.Cryptography.Oid]::new("1.3.6.1.5.5.7.3.3")
$enhancedUsages = [System.Security.Cryptography.OidCollection]::new()
$enhancedUsages.Add($codeSigningOid) | Out-Null
$request.CertificateExtensions.Add(
    [System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($enhancedUsages, $false))
$request.CertificateExtensions.Add(
    [System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false, $false, 0, $false))
$request.CertificateExtensions.Add(
    [System.Security.Cryptography.X509Certificates.X509SubjectKeyIdentifierExtension]::new($request.PublicKey, $false))

$certificate = $request.CreateSelfSigned(
    [DateTimeOffset]::Now.AddDays(-1),
    [DateTimeOffset]::Now.AddYears(5))

[System.IO.File]::WriteAllBytes($pfxPath, $certificate.Export(
    [System.Security.Cryptography.X509Certificates.X509ContentType]::Pfx,
    $pfxPassphrase))
[System.IO.File]::WriteAllBytes($certPath, $certificate.Export(
    [System.Security.Cryptography.X509Certificates.X509ContentType]::Cert))

$certificate.Dispose()
$rsa.Dispose()

if (!$Unsigned) {
    Invoke-Native "certutil.exe" @("-user", "-addstore", "TrustedPeople", $certPath)
    Invoke-Native "certutil.exe" @("-user", "-addstore", "Root", $certPath)

    if (Test-IsAdministrator) {
        Invoke-Native "certutil.exe" @("-addstore", "TrustedPeople", $certPath)
        Invoke-Native "certutil.exe" @("-addstore", "Root", $certPath)
    }

    Invoke-Native $signTool @("sign", "/fd", "SHA256", "/f", $pfxPath, "/p", $pfxPassphrase, $msixPath)
}

if ($Install) {
    if ($Unsigned) {
        Add-AppxPackage -Path $msixPath -ForceUpdateFromAnyVersion -ForceApplicationShutdown -AllowUnsigned
    }
    else {
        if (!(Test-IsAdministrator)) {
            throw "MSIX assinado gerado, mas a instalacao exige confiar o certificado no Trusted Root da maquina. Abra PowerShell como Administrador e rode: .\scripts\package-msix.ps1 -Install"
        }

        Add-AppxPackage -Path $msixPath -ForceUpdateFromAnyVersion -ForceApplicationShutdown
    }
}

Write-Host "MSIX gerado: $msixPath"
if (!$Install) {
    Write-Host "Para instalar: Add-AppxPackage -Path `"$msixPath`""
}
