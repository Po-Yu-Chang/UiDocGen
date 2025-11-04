# UiDocGen 自動文件產生腳本
# 用於 Windows PowerShell 5.1+

param(
    [Parameter(Mandatory=$false)]
    [string]$TargetAssembly = "",
    
    [Parameter(Mandatory=$false)]
    [string]$OutputPath = ".\docs\ui",
    
    [Parameter(Mandatory=$false)]
    [string[]]$Languages = @("zh-TW", "zh-CN", "en-US"),
    
    [Parameter(Mandatory=$false)]
    [string]$ConfigFile = "",
    
    [Parameter(Mandatory=$false)]
    [switch]$BuildFirst,
    
    [Parameter(Mandatory=$false)]
    [switch]$Clean
)

$ErrorActionPreference = "Stop"

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "  UiDocGen 自動文件產生工具" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# 函式：檢查工具是否存在
function Test-CommandExists {
    param([string]$Command)
    $null = Get-Command $Command -ErrorAction SilentlyContinue
    return $?
}

# 函式：尋找 UiDocGen.Cli
function Find-UiDocGenCli {
    # 1. 檢查全域工具
    if (Test-CommandExists "uidocgen") {
        return "uidocgen"
    }
    
    # 2. 檢查本地建構
    $localCli = Join-Path $PSScriptRoot "..\src\UiDocGen.Cli\bin\Release\net6.0-windows\UiDocGen.Cli.exe"
    if (Test-Path $localCli) {
        return $localCli
    }
    
    $localCliFw = Join-Path $PSScriptRoot "..\src\UiDocGen.Cli\bin\Release\net462\UiDocGen.Cli.exe"
    if (Test-Path $localCliFw) {
        return $localCliFw
    }
    
    # 3. 檢查當前目錄
    if (Test-Path ".\UiDocGen.Cli.exe") {
        return ".\UiDocGen.Cli.exe"
    }
    
    throw "找不到 UiDocGen.Cli。請先建構專案或安裝全域工具。"
}

# 函式：建構專案
function Build-UiDocGen {
    Write-Host "正在建構 UiDocGen..." -ForegroundColor Yellow
    
    $slnPath = Join-Path $PSScriptRoot "..\UiDocGen.sln"
    if (-not (Test-Path $slnPath)) {
        throw "找不到 UiDocGen.sln"
    }
    
    # 還原 NuGet 套件
    Write-Host "  還原 NuGet 套件..." -ForegroundColor Gray
    dotnet restore $slnPath
    
    # 建構
    Write-Host "  建構 Release 設定..." -ForegroundColor Gray
    dotnet build $slnPath -c Release --no-restore
    
    Write-Host "  建構完成！" -ForegroundColor Green
    Write-Host ""
}

# 函式：清理輸出目錄
function Clear-OutputDirectory {
    param([string]$Path)
    
    if (Test-Path $Path) {
        Write-Host "清理輸出目錄: $Path" -ForegroundColor Yellow
        Remove-Item $Path -Recurse -Force
    }
}

# 主流程
try {
    # 1. 建構 (如果指定)
    if ($BuildFirst) {
        Build-UiDocGen
    }
    
    # 2. 尋找 CLI 工具
    Write-Host "尋找 UiDocGen.Cli..." -ForegroundColor Yellow
    $cliPath = Find-UiDocGenCli
    Write-Host "  使用: $cliPath" -ForegroundColor Green
    Write-Host ""
    
    # 3. 清理 (如果指定)
    if ($Clean) {
        Clear-OutputDirectory $OutputPath
    }
    
    # 4. 建立輸出目錄
    if (-not (Test-Path $OutputPath)) {
        New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
    }
    
    # 5. 執行文件產生
    Write-Host "執行文件產生..." -ForegroundColor Yellow
    Write-Host ""
    
    if ($ConfigFile -and (Test-Path $ConfigFile)) {
        # 使用設定檔
        Write-Host "使用設定檔: $ConfigFile" -ForegroundColor Cyan
        & $cliPath --config $ConfigFile
    }
    elseif ($TargetAssembly -and (Test-Path $TargetAssembly)) {
        # 使用 CLI 參數
        Write-Host "目標組件: $TargetAssembly" -ForegroundColor Cyan
        Write-Host "輸出路徑: $OutputPath" -ForegroundColor Cyan
        Write-Host "語系: $($Languages -join ', ')" -ForegroundColor Cyan
        Write-Host ""
        
        $langArg = $Languages -join ","
        & $cliPath --assembly $TargetAssembly --out $OutputPath --lang $langArg
    }
    else {
        Write-Host "錯誤: 請指定 -TargetAssembly 或 -ConfigFile" -ForegroundColor Red
        Write-Host ""
        Write-Host "範例用法:" -ForegroundColor Yellow
        Write-Host "  .\Generate-Docs.ps1 -TargetAssembly 'C:\MyApp\bin\Release\MyApp.exe'" -ForegroundColor Gray
        Write-Host "  .\Generate-Docs.ps1 -ConfigFile 'uidocgen.config.yaml'" -ForegroundColor Gray
        Write-Host "  .\Generate-Docs.ps1 -TargetAssembly 'MyApp.exe' -BuildFirst -Clean" -ForegroundColor Gray
        exit 1
    }
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "=====================================" -ForegroundColor Green
        Write-Host "  文件產生完成！" -ForegroundColor Green
        Write-Host "=====================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "輸出位置: $OutputPath" -ForegroundColor Cyan
        
        # 顯示產出結構
        if (Test-Path $OutputPath) {
            Write-Host ""
            Write-Host "產出結構:" -ForegroundColor Yellow
            Get-ChildItem $OutputPath -Directory | ForEach-Object {
                Write-Host "  $($_.Name)/" -ForegroundColor Gray
            }
        }
    }
    else {
        Write-Host ""
        Write-Host "文件產生失敗 (Exit Code: $LASTEXITCODE)" -ForegroundColor Red
        exit $LASTEXITCODE
    }
}
catch {
    Write-Host ""
    Write-Host "錯誤: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "堆疊追蹤:" -ForegroundColor Yellow
    Write-Host $_.ScriptStackTrace -ForegroundColor Gray
    exit 1
}
