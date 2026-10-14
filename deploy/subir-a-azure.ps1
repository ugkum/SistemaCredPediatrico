# Sube deploy.zip a Azure App Service (más confiable que el portal).
# Uso:
#   .\deploy\subir-a-azure.ps1 -AppName SistemaCredPediatrico -User $user -Password $pass
#
# Obtener User/Password:
#   App Service > Implementación > Centro de implementación > Credenciales de implementación local

param(
    [Parameter(Mandatory = $true)]
    [string]$User,
    [Parameter(Mandatory = $true)]
    [string]$Password,
    [string]$ScmHost = "sistemacredpediatrico-cccmaefyddenbzf3.scm.centralus-01.azurewebsites.net",
    [string]$AppUrl = "https://sistemacredpediatrico-cccmaefyddenbzf3.centralus-01.azurewebsites.net",
    [string]$ZipPath = ""
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

if (-not $ZipPath) {
    $ZipPath = Join-Path $Root "publish\deploy.zip"
}
if (-not (Test-Path $ZipPath)) {
    Write-Host "No existe $ZipPath — ejecute primero: .\deploy\publish-azure.ps1 -Zip" -ForegroundColor Red
    exit 1
}

$zipMb = [math]::Round((Get-Item $ZipPath).Length / 1MB, 1)
Write-Host "Subiendo $ZipPath ($zipMb MB)..." -ForegroundColor Cyan

$uri = "https://$ScmHost/api/zipdeploy?isAsync=true"
$pair = "${User}:${Password}"
$bytes = [System.Text.Encoding]::ASCII.GetBytes($pair)
$base64 = [System.Convert]::ToBase64String($bytes)
$headers = @{ Authorization = "Basic $base64" }

try {
    $resp = Invoke-RestMethod -Uri $uri -Method POST -InFile $ZipPath `
        -ContentType "application/zip" -Headers $headers -TimeoutSec 600
    Write-Host "OK — despliegue iniciado." -ForegroundColor Green
    if ($resp.id) { Write-Host "Job id: $($resp.id)" }
    Write-Host ""
    Write-Host "Espere 1-2 min y abra: $AppUrl" -ForegroundColor Cyan
    Write-Host "ZipDeployUI: https://$ScmHost/ZipDeployUI" -ForegroundColor Cyan
}
catch {
    Write-Host "ERROR al subir:" -ForegroundColor Red
    Write-Host $_.Exception.Message
    Write-Host ""
    Write-Host "Alternativa manual:" -ForegroundColor Yellow
    Write-Host "  https://$ScmHost/ZipDeployUI"
    exit 1
}
