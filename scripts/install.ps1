<#
.SYNOPSIS
  Compila e instala o BimFlow no Revit.

.EXAMPLE
  .\scripts\install.ps1                  # Revit 2026
  .\scripts\install.ps1 -RevitVersion 2025
#>
param(
    [ValidateSet("2025", "2026")]
    [string]$RevitVersion = "2026"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

$addinsDir = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$RevitVersion"
$targetDir = Join-Path $addinsDir "BimFlow"
$mcpDir = Join-Path $env:LOCALAPPDATA "BimFlow\mcp"

if (Get-Process -Name "Revit" -ErrorAction SilentlyContinue) {
    Write-Warning "Feche o Revit antes de instalar (a DLL fica travada enquanto ele está aberto)."
    exit 1
}

Write-Host "Compilando add-in para o Revit $RevitVersion..." -ForegroundColor Cyan
dotnet build "$root\src\BimFlow.Revit" -c Release -p:RevitVersion=$RevitVersion -o "$root\artifacts\addin"

Write-Host "Publicando servidor MCP..." -ForegroundColor Cyan
dotnet publish "$root\src\BimFlow.Mcp" -c Release -r win-x64 --self-contained false -o $mcpDir

New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
Copy-Item "$root\artifacts\addin\*" $targetDir -Recurse -Force

# Manifesto com o caminho absoluto da DLL.
$manifest = Get-Content "$root\src\BimFlow.Revit\BimFlow.addin" -Raw
$manifest = $manifest -replace "<Assembly>.*</Assembly>", "<Assembly>$targetDir\BimFlow.Revit.dll</Assembly>"
Set-Content -Path (Join-Path $addinsDir "BimFlow.addin") -Value $manifest -Encoding UTF8
Remove-Item (Join-Path $targetDir "BimFlow.addin") -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "Instalado!" -ForegroundColor Green
Write-Host "  Add-in:       $targetDir"
Write-Host "  Servidor MCP: $mcpDir\BimFlow.Mcp.exe"
Write-Host ""
Write-Host "Para usar com o Claude Desktop, adicione em claude_desktop_config.json:"
Write-Host @"
{
  "mcpServers": {
    "bimflow": { "command": "$($mcpDir -replace '\\', '\\')\\BimFlow.Mcp.exe" }
  }
}
"@
