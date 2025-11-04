# UiDocGen 發佈建構腳本
# 建構所有目標平台並打包 NuGet 套件

param(
    [Parameter(Mandatory=$false)]
    [string]$Configuration = "Release",
    
    [Parameter(Mandatory=$false)]
    [string]$OutputDir = ".\artifacts",
    
    [Parameter(Mandatory=$false)]
    [switch]$SkipTests,
    
    [Parameter(Mandatory=$false)]
    [switch]$PackNuGet
)

$ErrorActionPreference = "Stop"

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "  UiDocGen 發佈建構" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

$slnPath = Join-Path $PSScriptRoot "..\UiDocGen.sln"
$testProject = Join-Path $PSScriptRoot "..\tests\UiDocGen.Tests\UiDocGen.Tests.csproj"

try {
    # 1. 清理
    Write-Host "[1/5] 清理舊產物..." -ForegroundColor Yellow
    if (Test-Path $OutputDir) {
        Remove-Item $OutputDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
    Write-Host "  完成" -ForegroundColor Green
    Write-Host ""
    
    # 2. 還原
    Write-Host "[2/5] 還原 NuGet 套件..." -ForegroundColor Yellow
    dotnet restore $slnPath
    Write-Host "  完成" -ForegroundColor Green
    Write-Host ""
    
    # 3. 建構
    Write-Host "[3/5] 建構所有專案 ($Configuration)..." -ForegroundColor Yellow
    dotnet build $slnPath -c $Configuration --no-restore
    Write-Host "  完成" -ForegroundColor Green
    Write-Host ""
    
    # 4. 測試
    if (-not $SkipTests) {
        Write-Host "[4/5] 執行測試..." -ForegroundColor Yellow
        if (Test-Path $testProject) {
            dotnet test $testProject -c $Configuration --no-build --verbosity normal
            Write-Host "  完成" -ForegroundColor Green
        }
        else {
            Write-Host "  跳過 (找不到測試專案)" -ForegroundColor Yellow
        }
    }
    else {
        Write-Host "[4/5] 跳過測試" -ForegroundColor Yellow
    }
    Write-Host ""
    
    # 5. 打包
    if ($PackNuGet) {
        Write-Host "[5/5] 打包 NuGet 套件..." -ForegroundColor Yellow
        
        $projects = @(
            "src\UiDocGen.Core\UiDocGen.Core.csproj",
            "src\UiDocGen.WpfHost\UiDocGen.WpfHost.csproj",
            "src\UiDocGen.Cli\UiDocGen.Cli.csproj"
        )
        
        foreach ($proj in $projects) {
            $projPath = Join-Path $PSScriptRoot "..\$proj"
            if (Test-Path $projPath) {
                Write-Host "  打包 $proj..." -ForegroundColor Gray
                dotnet pack $projPath -c $Configuration --no-build -o $OutputDir
            }
        }
        
        Write-Host "  完成" -ForegroundColor Green
        Write-Host ""
        
        # 顯示產物
        Write-Host "NuGet 套件:" -ForegroundColor Cyan
        Get-ChildItem $OutputDir -Filter "*.nupkg" | ForEach-Object {
            Write-Host "  $($_.Name)" -ForegroundColor Gray
        }
    }
    else {
        Write-Host "[5/5] 跳過 NuGet 打包" -ForegroundColor Yellow
    }
    Write-Host ""
    
    # 完成
    Write-Host "=====================================" -ForegroundColor Green
    Write-Host "  建構成功！" -ForegroundColor Green
    Write-Host "=====================================" -ForegroundColor Green
    Write-Host ""
    
    if ($PackNuGet) {
        Write-Host "產物位置: $OutputDir" -ForegroundColor Cyan
    }
}
catch {
    Write-Host ""
    Write-Host "=====================================" -ForegroundColor Red
    Write-Host "  建構失敗！" -ForegroundColor Red
    Write-Host "=====================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "錯誤: $_" -ForegroundColor Red
    exit 1
}
