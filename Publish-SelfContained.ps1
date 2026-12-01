<#
.SYNOPSIS
    發布自包含獨立版（含 .NET Runtime / Self-Contained）。

.DESCRIPTION
    建置並發布內含 .NET 10 Runtime 的獨立單檔版本，目標電腦免安裝 .NET Runtime 即可執行。
    執行前會先清空目標資料夾，避免殘留舊檔、測試設定或 log 混入發布包。

.PARAMETER OutputDir
    發布輸出目錄，預設為專案根目錄下的 publish-standalone 資料夾。
#>

[CmdletBinding()]
param (
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = $PSScriptRoot
$projectPath = Join-Path $repoRoot "src\ChiikawaDesktopPet.Wpf\ChiikawaDesktopPet.Wpf.csproj"

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $repoRoot "publish-standalone"
}

if (-not (Test-Path $projectPath)) {
    Write-Error "找不到專案檔：$projectPath"
    exit 1
}

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "發布模式：自包含獨立版（內含 .NET Runtime）" -ForegroundColor Cyan
Write-Host "輸出目錄：$OutputDir" -ForegroundColor Gray
Write-Host "==================================================" -ForegroundColor Cyan

if (Test-Path $OutputDir) {
    Write-Host "正在清理舊的輸出目錄..." -ForegroundColor Yellow
    Remove-Item -Path $OutputDir -Recurse -Force
}

dotnet publish $projectPath `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $OutputDir

if ($LASTEXITCODE -ne 0) {
    Write-Error "發布失敗（ExitCode: $LASTEXITCODE）。"
    exit $LASTEXITCODE
}

$totalBytes = (Get-ChildItem -Path $OutputDir -Recurse -File | Measure-Object -Property Length -Sum).Sum
$totalMb = [Math]::Round($totalBytes / 1MB, 2)

Write-Host ""
Write-Host "✔ 自包含獨立版發布完成！" -ForegroundColor Green
Write-Host "輸出位置：$OutputDir" -ForegroundColor White
Write-Host "資料夾總大小：$totalMb MB" -ForegroundColor White
