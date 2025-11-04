# UiDocGen 專案說明

本專案為**通用 WPF UI 文件自動產生工具**，可從任何 WPF 應用程式自動擷取頁面截圖、抽取控制項  Metadata，並產生多語系 Markdown 操作手冊。

## 📂 專案結構

```
UiDocGen/
├── src/                          # 原始碼
│   ├── UiDocGen.Core/            # 核心抽象層 (介面、模型、設定)
│   ├── UiDocGen.WpfHost/         # WPF 實作 (渲染、探索、抽取)
│   ├── UiDocGen.Cli/             # 命令列工具
│   └── UiDocGen.Adapter.Cosei/   # Cosei 專案接頭 (示範)
├── samples/                      # 範例專案
│   └── UiDocGen.SampleApp/       # 通用 WPF 範例
├── tests/                        # 測試
│   └── UiDocGen.Tests/           # 單元與整合測試
├── docs/                         # 文件
│   ├── QuickStart.md             # 快速開始
│   ├── Architecture.md           # 架構說明
│   ├── AdapterGuide.md           # Adapter 開發指南
│   └── API.md                    # API 參考
├── scripts/                      # 自動化腳本
│   ├── Generate-Docs.ps1         # 文件產生腳本
│   └── Build-Release.ps1         # 發佈建構腳本
├── UiDocGen.sln                  # Visual Studio 方案檔
└── README.md                     # 專案說明
```

## 🚀 快速開始

### 1. 建構專案

```powershell
# 還原套件與建構
dotnet restore
dotnet build -c Release

# 或使用腳本
.\scripts\Build-Release.ps1 -Configuration Release
```

### 2. 執行範例

#### 範例 1：通用 WPF App (零設定)

```powershell
# 假設已建構 SampleApp
.\src\UiDocGen.Cli\bin\Release\net6.0-windows\UiDocGen.Cli.exe `
  --assembly ".\samples\UiDocGen.SampleApp\bin\Release\net6.0-windows\UiDocGen.SampleApp.exe" `
  --out ".\output\sample"
```

#### 範例 2：Cosei 專案 (使用 Adapter)

```powershell
.\src\UiDocGen.Cli\bin\Release\net462\UiDocGen.Cli.exe `
  --assembly "..\..\Cosei\bin\Release\Cosei.exe" `
  --out ".\output\cosei" `
  --lang "zh-TW,zh-CN,en-US" `
  --adapter "UiDocGen.Adapter.Cosei.CoseiAppAdapter, UiDocGen.Adapter.Cosei" `
  --adapter-arg "EnableSimulation=true"
```

#### 範例 3：使用自動化腳本

```powershell
.\scripts\Generate-Docs.ps1 `
  -TargetAssembly "..\..\Cosei\bin\Release\Cosei.exe" `
  -OutputPath ".\output\cosei" `
  -Languages @("zh-TW", "en-US") `
  -BuildFirst
```

## 📚 文件

- **[快速開始](docs/QuickStart.md)** - 10 分鐘上手指南
- **[架構說明](docs/Architecture.md)** - 設計原理與核心元件
- **[Adapter 開發指南](docs/AdapterGuide.md)** - 整合專案特定服務
- **[API 參考](docs/API.md)** - 完整 API 文件

## 🎯 核心功能

### ✅ 已實作

- ✅ 核心抽象層 (`IDiscoveryService`, `ILocalizationBridge`, `IPageFactory` 等)
- ✅ 資料模型 (`PageInfo`, `ControlInfo`, `DocumentResult`)
- ✅ 設定模型 (`DocGenConfig`, `LocalizationConfig`)
- ✅ 標註屬性 (`UiDocGenInclude`, `UiDocGenTitle` 等)
- ✅ 專案結構與 Solution
- ✅ 完整文件 (README, QuickStart, Architecture, AdapterGuide)
- ✅ PowerShell 自動化腳本

### 🚧 待實作 (核心元件)

- ⏳ **UiDocGen.WpfHost**
  - `PageDiscoveryService` - 反射探索頁面
  - `VisualRenderService` - WPF 視覺渲染
  - `ControlExtractorService` - 控制項抽取
  - `ResourceDictionaryBridge` - 語系橋接
  
- ⏳ **UiDocGen.Cli**
  - `Program.cs` - CLI 入口
  - `DocGenOrchestrator` - 管線編排
  - `MarkdownWriter` - Markdown 產出
  - `AuditReportGenerator` - 稽核報告
  
- ⏳ **UiDocGen.Adapter.Cosei**
  - `CoseiAppAdapter` - Cosei 整合
  - `CoseiLocalizationBridge` - LanguageService 橋接

### 🔮 未來功能

- 📊 控制項互動錄製 (GIF/Video)
- 🎨 自訂 Markdown 模板
- 🌐 靜態網站產生器 (HTML/CSS)
- 📱 回應式設計文件
- 🔍 全文搜尋索引

## 🛠️ 開發指南

### 先決條件

- Visual Studio 2022 或 VS Code + C# Extension
- .NET SDK 6.0+ 與 .NET Framework 4.6.2+ Developer Pack
- Windows 10 1607+ 或 Windows 11

### 建構與測試

```powershell
# 還原
dotnet restore

# 建構
dotnet build -c Debug

# 測試
dotnet test

# 發佈建構 (含 NuGet 打包)
.\scripts\Build-Release.ps1 -PackNuGet
```

### 貢獻流程

1. Fork 專案
2. 建立功能分支 (`git checkout -b feature/AmazingFeature`)
3. 提交變更 (`git commit -m 'Add some AmazingFeature'`)
4. 推送至分支 (`git push origin feature/AmazingFeature`)
5. 開啟 Pull Request

## 📄 授權

本專案採用 MIT License。詳見 [LICENSE](LICENSE) 檔案。

## 🙏 致謝

- **Cosei 專案團隊** - 提供實際應用場景與需求回饋
- **WPF 社群** - 開源工具與最佳實踐參考

## 📧 聯絡資訊

- **維護團隊**: MES 開發團隊
- **建立日期**: 2025-11-03
- **版本**: 1.0.0

---

**下一步**: 參閱 [快速開始](docs/QuickStart.md) 了解如何使用 UiDocGen。
