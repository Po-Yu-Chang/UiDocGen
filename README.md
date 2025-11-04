# UiDocGen - 通用 WPF UI 文件產生器

> 自動化 WPF 應用程式 UI 操作手冊產生工具，支援多語系、零程式碼整合、Markdown 輸出

[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.6.2%2B-blue)](https://dotnet.microsoft.com/download/dotnet-framework)
[![.NET](https://img.shields.io/badge/.NET-6.0%2B-purple)](https://dotnet.microsoft.com/download/dotnet)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

## ✨ 核心功能

- 🎯 **零程式碼整合**：透過反射自動掃描 WPF Page/Window，無需修改現有程式碼
- 🌍 **多語系支援**：同步產出 zh-TW、zh-CN、en-US 等多語言文件
- 📸 **自動截圖**：WPF 視覺樹渲染擷取主圖與控制項裁圖
- 📚 **Markdown 導航**：完整 TOC、錨點、前後頁、跨語言切換連結
- 🔌 **可擴展架構**：透過 Adapter 整合專案特定的模擬資料、IoC、語系服務
- 🚀 **多目標支援**：.NET Framework 4.6.2+ 與 .NET 6.0+/8.0+ WPF

## 📦 專案結構

```
UiDocGen/
├── src/
│   ├── UiDocGen.Core/              # 核心抽象層 (netstandard2.0+net6.0)
│   │   ├── Abstractions/           # 介面定義
│   │   ├── Models/                 # 資料模型
│   │   └── Configuration/          # 設定模型
│   ├── UiDocGen.WpfHost/           # WPF 渲染引擎 (multi-target)
│   │   ├── Discovery/              # 頁面探索
│   │   ├── Rendering/              # 視覺渲染與擷取
│   │   ├── Extraction/             # 控制項  Metadata 抽取
│   │   └── Localization/           # 語系橋接
│   ├── UiDocGen.Cli/               # 命令列工具 (net462+net6.0-windows)
│   │   ├── Commands/               # CLI 指令
│   │   └── Pipeline/               # 文件產生管線
│   └── UiDocGen.Adapter.Cosei/     # Cosei 專案接頭 (net48)
│       ├── CoseiAppAdapter.cs      # AppServices/模擬整合
│       └── CoseiLocalizationBridge.cs # LanguageService 橋接
├── samples/
│   └── UiDocGen.SampleApp/         # 通用 WPF 範例
├── tests/
│   └── UiDocGen.Tests/             # 單元與整合測試
├── docs/                           # 文件
│   ├── QuickStart.md               # 快速開始
│   ├── Architecture.md             # 架構說明
│   ├── API.md                      # API 文件
│   ├── AdapterGuide.md             # Adapter 開發指南
│   └── Examples/                   # 使用範例
└── scripts/
    ├── Generate-Docs.ps1           # PowerShell 自動化腳本
    └── Build-Release.ps1           # 發佈建構腳本
```

## 🚀 快速開始

### 1. 安裝

#### 透過 NuGet (推薦)
```powershell
# 安裝 CLI 工具
dotnet tool install --global UiDocGen.Cli

# 或使用獨立執行檔 (無需安裝 .NET SDK)
# 下載 Release 頁面的 UiDocGen.Cli-win-x64.zip 並解壓縮
```

#### 從原始碼建構
```powershell
git clone https://github.com/yourorg/UiDocGen.git
cd UiDocGen
dotnet restore
dotnet build -c Release
```

### 2. 基本使用

#### 零程式碼模式（適用任何 WPF App）
```powershell
# 針對已建構的 WPF 應用程式產生文件
UiDocGen.Cli.exe `
  --assembly "C:\MyApp\bin\Release\MyApp.exe" `
  --out "C:\Docs\ui" `
  --lang "zh-TW,en-US"
```

#### 啟用多語系資源
```powershell
UiDocGen.Cli.exe `
  --assembly "MyApp.exe" `
  --out ".\docs\ui" `
  --lang "zh-TW,zh-CN,en-US" `
  --rd "zh-TW=pack://application:,,,/MyApp;component/Resources/Strings.zh-TW.xaml" `
  --rd "en-US=pack://application:,,,/MyApp;component/Resources/Strings.en-US.xaml" `
  --dpi 144 `
  --size 1600x900
```

#### 使用自訂 Adapter（如 Cosei）
```powershell
UiDocGen.Cli.exe `
  --assembly "..\Cosei\bin\Release\Cosei.exe" `
  --out ".\docs\ui" `
  --lang "zh-TW,zh-CN,en-US" `
  --adapter "UiDocGen.Adapter.Cosei.CoseiAppAdapter, UiDocGen.Adapter.Cosei" `
  --adapter-arg "EnableSimulation=true" `
  --adapter-arg "SimulationScenario=Production"
```

### 3. 輸出結果

```
docs/ui/
├── index.md                        # 全域首頁（語言切換入口）
├── zh-TW/
│   ├── index.md                    # 繁中首頁 + TOC
│   └── pages/
│       ├── main-menu.md            # 各頁面文件
│       ├── monitor.md
│       └── ...
├── en-US/
│   ├── index.md
│   └── pages/
│       └── ...
├── assets/
│   └── images/
│       ├── zh-TW/
│       │   ├── main-menu/
│       │   │   ├── hero.png        # 主圖
│       │   │   └── controls/       # 控制項裁圖
│       │   └── ...
│       └── en-US/
│           └── ...
└── _audit/
    ├── page-id-map.json            # PageId 對照表
    ├── missing-keys.zh-TW.csv      # 缺字稽核
    ├── missing-keys.en-US.csv
    └── manifest.json               # 執行摘要
```

## 📖 進階使用

### 輕量標註模式

在目標 WPF 專案中加入 NuGet 參考：
```powershell
Install-Package UiDocGen.Annotations
```

在頁面或控制項加上屬性：
```csharp
using UiDocGen.Annotations;

[UiDocGenTitle("主選單")]
[UiDocGenOrder(1)]
[UiDocGenSection("核心功能")]
public partial class MainMenuPage : Page
{
    public MainMenuPage()
    {
        InitializeComponent();
    }
}
```

或在 XAML 使用附加屬性：
```xml
<Page xmlns:doc="clr-namespace:UiDocGen.Annotations;assembly=UiDocGen.Annotations"
      doc:UiDocGen.PageTitle="主選單"
      doc:UiDocGen.PageOrder="1"
      doc:UiDocGen.Section="核心功能">
    
    <Button doc:UiDocGen.ControlDescription="啟動系統初始化流程"
            doc:UiDocGen.ControlOrder="1"
            Content="系統初始化" />
</Page>
```

### 自訂 Adapter 開發

建立自訂 Adapter 以整合專案特定服務：

```csharp
using UiDocGen.Core.Abstractions;

public class MyAppAdapter : IAppAdapter
{
    public void ConfigureApplication(Application app, IRunContext context)
    {
        // 載入主題資源
        app.Resources.MergedDictionaries.Add(
            new ResourceDictionary { 
                Source = new Uri("/MyApp;component/Themes/Default.xaml", UriKind.Relative) 
            });
    }

    public IServiceProvider CreateServiceProvider()
    {
        // 設定 IoC 容器
        var services = new ServiceCollection();
        services.AddSingleton<IMyService, MyService>();
        return services.BuildServiceProvider();
    }

    public object ProvideSampleData(Type pageType, Type dataContextType)
    {
        // 提供樣本資料
        if (dataContextType == typeof(MainViewModel))
            return new MainViewModel { /* 測試資料 */ };
        
        return null;
    }
}
```

詳細說明請參閱 [Adapter 開發指南](docs/AdapterGuide.md)。

## 🛠️ 設定檔範例

建立 `uidocgen.config.yaml`：

```yaml
targetAssembly: "bin/Release/MyApp.exe"
runMode: OutOfProcess

languages:
  - zh-TW
  - zh-CN
  - en-US

localization:
  mode: ResourceDictionary
  resourceDictionaries:
    zh-TW:
      - "pack://application:,,,/MyApp;component/Resources/Strings.zh-TW.xaml"
    en-US:
      - "pack://application:,,,/MyApp;component/Resources/Strings.en-US.xaml"

includePatterns:
  - "^MyApp\\.Pages\\."
  - "^MyApp\\.Views\\."

excludePatterns:
  - "Experimental"
  - "Test"

render:
  dpi: 144
  size:
    width: 1600
    height: 900

output:
  path: "./docs/ui"
  structure: ByLanguageFirst
  assetsDir: "assets/images"

diagnostics:
  logLevel: Info
```

執行：
```powershell
UiDocGen.Cli.exe --config uidocgen.config.yaml
```

## 📚 文件

- [快速開始](docs/QuickStart.md)
- [架構說明](docs/Architecture.md)
- [API 參考](docs/API.md)
- [Adapter 開發指南](docs/AdapterGuide.md)
- [常見問題](docs/FAQ.md)
- [範例集](docs/Examples/)

## 🎯 適用場景

- ✅ 企業級 WPF 應用程式操作手冊自動化
- ✅ 多語系產品文件同步維護
- ✅ CI/CD 整合，每次發佈自動更新文件
- ✅ 內部工具快速產出使用說明
- ✅ 客戶交付物件（機台操作手冊、系統指南）

## 🔧 系統需求

- **開發環境**：Visual Studio 2019+ 或 VS Code + C# Extension
- **執行時環境**：
  - .NET Framework 4.6.2+ (Windows 7 SP1+)
  - 或 .NET 6.0+/8.0+ (Windows 10 1607+)
- **PowerShell**：Windows PowerShell 5.1+ 或 PowerShell Core 7+

## 🤝 貢獻

歡迎提交 Issue 或 Pull Request！

## 📄 授權

本專案採用 [MIT License](LICENSE)。

## 🙏 致謝

- Cosei 專案團隊提供實際應用場景與需求回饋
- WPF 社群的開源工具與最佳實踐

---

**維護團隊**：MES 開發團隊  
**建立日期**：2025-11-03  
**版本**：1.0.0
