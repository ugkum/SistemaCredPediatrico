# Publica Sistema CRED Pediátrico para Azure App Service o IIS.
# Uso: .\deploy\publish-azure.ps1
#      .\deploy\publish-azure.ps1 -Zip   # además genera deploy.zip

param(
    [switch]$Zip,
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$Project = Join-Path $Root "src\SistemaCredPediatrico\SistemaCredPediatrico.csproj"

if (-not $OutputDir) {
    $OutputDir = Join-Path $Root "publish\azure"
}

Write-Host "==> Publicando Release en: $OutputDir" -ForegroundColor Cyan

if (Test-Path $OutputDir) {
    Remove-Item -Recurse -Force $OutputDir
}

dotnet publish $Project -c Release -o $OutputDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$PluginProject = Join-Path $Root "src\SistemaCredPediatrico.QuestPdf\SistemaCredPediatrico.QuestPdf.csproj"
Write-Host "==> Publicando plugin QuestPDF (carga diferida en Azure Linux)..." -ForegroundColor Cyan
dotnet publish $PluginProject -c Release -o $OutputDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Nunca subir secretos locales al servidor
$localConfigs = @(
    "appsettings.Development.local.json",
    "appsettings.Production.local.json"
)
foreach ($file in $localConfigs) {
    $path = Join-Path $OutputDir $file
    if (Test-Path $path) {
        Remove-Item -Force $path
        Write-Host "    Eliminado del paquete: $file" -ForegroundColor Yellow
    }
}

# Copiar plantilla de producción si existe en deploy/
$prodLocalExample = Join-Path $Root "deploy\appsettings.Production.local.json.example"
$prodLocalTarget = Join-Path $Root "src\SistemaCredPediatrico\appsettings.Production.local.json"
if ((Test-Path $prodLocalTarget) -and -not (Test-Path (Join-Path $OutputDir "appsettings.Production.local.json"))) {
    Copy-Item $prodLocalTarget (Join-Path $OutputDir "appsettings.Production.local.json")
    Write-Host "    Incluido appsettings.Production.local.json (desde src)" -ForegroundColor Green
}

Write-Host "==> Publish OK" -ForegroundColor Green
Write-Host "    Archivos: $OutputDir"

if ($Zip) {
    $zipPath = Join-Path $Root "publish\deploy.zip"
    if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
    Copy-Item (Join-Path $Root "deploy\startup.sh") (Join-Path $OutputDir "startup.sh") -Force -ErrorAction SilentlyContinue
    Copy-Item (Join-Path $Root "deploy\.deployment") (Join-Path $OutputDir ".deployment") -Force -ErrorAction SilentlyContinue
    Compress-Archive -Path (Join-Path $OutputDir "*") -DestinationPath $zipPath -CompressionLevel Optimal
    Write-Host "==> ZIP listo para App Service: $zipPath" -ForegroundColor Green
    Write-Host "    Linux: configurar comando inicio -> dotnet SistemaCredPediatrico.dll"
    Write-Host "    Subir en: https://TU-APP.scm.azurewebsites.net/ZipDeployUI"
    Write-Host "    O usar: .\deploy\subir-a-azure.ps1 -AppName TU-APP -User ... -Password ..."
}

Write-Host ""
Write-Host "Siguiente paso: ver deploy\DEPLOY-AZURE.md" -ForegroundColor Cyan
