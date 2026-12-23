<#
.SYNOPSIS
    發布輕量單檔版（不含 .NET Runtime / Framework-Dependent）。

.DESCRIPTION
    建置並發布需要本機已安裝 .NET 10 Desktop Runtime 的輕量單檔版本。
    執行前會先清空目標資料夾，避免殘留舊檔、測試設定或 log 混入發布包。

.PARAMETER OutputDir
    發布輸出目錄，預設為專案根目錄下的「桌面小寵-.net工程師版(無runtime)」資料夾。

.PARAMETER Version
    發布版本號（CalVer 格式，如 2026.12.03 或 2026.12.03.1），預設自動代入當天日期。
#>

[CmdletBinding()]
param (
    [string]$OutputDir = "",
    [string]$Version = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = $PSScriptRoot
$projectPath = Join-Path $repoRoot "src\ChiikawaDesktopPet.Wpf\ChiikawaDesktopPet.Wpf.csproj"

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $repoRoot "桌面小寵-.net工程師版(無runtime)"
}

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = Get-Date -Format "yyyy.MM.dd"
}

if (-not (Test-Path $projectPath)) {
    Write-Error "找不到專案檔：$projectPath"
    exit 1
}

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "發布模式：輕量單檔版（無內含 .NET Runtime）" -ForegroundColor Cyan
Write-Host "發布版本：v$Version" -ForegroundColor White
Write-Host "輸出目錄：$OutputDir" -ForegroundColor Gray
Write-Host "==================================================" -ForegroundColor Cyan

if (Test-Path $OutputDir) {
    Write-Host "正在清理舊的輸出目錄..." -ForegroundColor Yellow
    Remove-Item -Path $OutputDir -Recurse -Force
}

dotnet publish $projectPath `
    -c Release `
    -r win-x64 `
    --self-contained false `
    -p:Version=$Version `
    -p:PublishMode=Framework-Dependent `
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
Write-Host "✔ 輕量單檔版發布完成！（v$Version）" -ForegroundColor Green
Write-Host "輸出位置：$OutputDir" -ForegroundColor White
Write-Host "資料夾總大小：$totalMb MB" -ForegroundColor White
