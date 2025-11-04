# UiDocGen 架構說明

> 深入了解 UiDocGen 的設計原理與核心元件

## 🏗️ 整體架構

UiDocGen 採用分層架構，核心抽象層與 WPF 實作分離，確保可測試性與可擴充性。

```
┌─────────────────────────────────────────┐
│         UiDocGen.Cli (CLI 驅動程式)        │
│   命令列解析、設定載入、管線編排、報告輸出    │
└─────────────────┬───────────────────────┘
                  │
┌─────────────────┴───────────────────────┐
│      UiDocGen.WpfHost (WPF 實作層)        │
│  頁面探索、視覺渲染、控制項抽取、語系橋接   │
└─────────────────┬───────────────────────┘
                  │
┌─────────────────┴───────────────────────┐
│       UiDocGen.Core (核心抽象層)          │
│   介面定義、資料模型、設定模型、標註屬性   │
└─────────────────────────────────────────┘

┌─────────────────────────────────────────┐
│   UiDocGen.Adapter.* (專案特化接頭)        │
│  模擬資料、IoC 整合、語系服務、自訂初始化  │
└─────────────────────────────────────────┘
```

## 📦 專案職責

### UiDocGen.Core

**目標平台**：`netstandard2.0` + `net6.0`

**職責**：
- 定義核心介面 (`IDiscoveryService`, `ILocalizationBridge`, `IPageFactory` 等)
- 資料模型 (`PageInfo`, `ControlInfo`, `DocumentResult`)
- 設定模型 (`DocGenConfig`, `LocalizationConfig` 等)
- 標註屬性 (`UiDocGenIncludeAttribute`, `UiDocGenTitleAttribute` 等)

**相依性**：無外部相依（僅 `System.ComponentModel.Annotations`）

### UiDocGen.WpfHost

**目標平台**：`net462`, `net48`, `net6.0-windows`, `net8.0-windows`

**職責**：
- **頁面探索** (`PageDiscoveryService`)：反射掃描目標組件，識別 `Page`/`Window` 型別
- **視覺渲染** (`VisualRenderService`)：隱藏視窗中布局並擷取 `RenderTargetBitmap`
- **控制項抽取** (`ControlExtractorService`)：走訪視覺樹，抽取控制項  Metadata
- **語系橋接** (`ResourceDictionaryBridge`, `ResxBridge`)：載入語系資源並切換
- **DPI 處理**：`PresentationSource.FromVisual` 取得縮放係數

**關鍵 API**：
- `System.Windows.Media.Imaging.RenderTargetBitmap`
- `System.Windows.Media.VisualTreeHelper`
- `System.Windows.Threading.Dispatcher`
- `System.Windows.ResourceDictionary`

### UiDocGen.Cli

**目標平台**：`net462`, `net6.0-windows`

**職責**：
- CLI 命令解析 (`System.CommandLine`)
- YAML/JSON 設定載入 (`YamlDotNet`)
- 文件產生管線編排 (`DocGenOrchestrator`)
- Markdown 輸出 (`MarkdownWriter`)
- 稽核報告產生 (`AuditReportGenerator`)
- PowerShell 友善輸出

**執行流程**：
```
1. 解析 CLI 參數或載入設定檔
2. 建立 RunContext
3. 載入 Adapter (如果有)
4. 初始化 WpfHost (Out-of-Process 或 In-Process)
5. 依序處理每個語系：
   a. 切換語系資源
   b. 探索頁面
   c. 對每個頁面：
      - 建立實例
      - 初始化 (注入 DataContext/樣本資料)
      - 等待 UI 穩定
      - 渲染主圖與標注版
      - 抽取控制項
      - 擷取控制項裁圖
   d. 產生該語系的 Markdown
6. 產生全域索引與稽核報告
7. 輸出執行摘要
```

### UiDocGen.Adapter.*

**目標平台**：依目標專案（如 `net48` for Cosei）

**職責**：
- 實作 `IAppAdapter` 介面
- 專案特定初始化 (IoC、模擬資料、主題)
- 語系服務整合
- 樣本資料提供

**範例**：`UiDocGen.Adapter.Cosei`
```csharp
public class CoseiAppAdapter : IAppAdapter
{
    public async Task ConfigureApplicationAsync(object app, IRunContext context)
    {
        // 啟用模擬模式
        if (context.Parameters.TryGetValue("EnableSimulation", out var enableSim) 
            && bool.Parse(enableSim))
        {
            await Cosei.Infrastructure.AppServices.InitializeAsync();
        }
        
        // 載入 LiquidGlass 主題
        var appObj = (Application)app;
        appObj.Resources.MergedDictionaries.Add(
            new ResourceDictionary { 
                Source = new Uri("/Cosei;component/Styles/LiquidGlassStyles.xaml", UriKind.Relative) 
            });
    }
    
    public IServiceProvider? CreateServiceProvider()
    {
        // Cosei 不使用 IoC，回傳 null
        return null;
    }
    
    public object? ProvideSampleData(Type pageType, Type? dataContextType)
    {
        // 模擬模式下已由 AppServices 填充，無需額外樣本資料
        return null;
    }
}
```

## 🔄 核心流程

### 1. 頁面探索流程

```
IDiscoveryService.DiscoverPagesAsync()
  ↓
載入目標組件 (Assembly.LoadFrom)
  ↓
反射掃描型別 (assembly.GetTypes())
  ↓
篩選 Page/Window 型別
  ↓
讀取標註屬性 (UiDocGenTitle, Order 等)
  ↓
讀取 XAML 附加屬性 (如有)
  ↓
套用 Include/Exclude 模式
  ↓
產生 PageInfo 清單 (含 PageId, Slug, Order)
  ↓
依 Group → Order → Slug 排序
```

### 2. 視覺渲染流程

```
IVisualRenderer.RenderToImageAsync()
  ↓
建立隱藏 Window (ShowInTaskbar=false, Opacity=0)
  ↓
設定視窗尺寸 (Width, Height)
  ↓
Page 注入 Frame.Content
  ↓
Dispatcher.Invoke: Measure/Arrange
  ↓
Page.UpdateLayout()
  ↓
等待 UI 穩定 (ApplicationIdle + 延遲)
  ↓
取得 DpiScale (PresentationSource.FromVisual)
  ↓
建立 RenderTargetBitmap(pixelWidth, pixelHeight, dpiX, dpiY)
  ↓
renderBitmap.Render(page)
  ↓
PngBitmapEncoder 編碼
  ↓
回傳 PNG byte[]
```

### 3. 控制項抽取流程

```
IControlExtractor.ExtractControlsAsync()
  ↓
VisualTreeHelper 遞迴走訪
  ↓
篩選可互動控制項 (Button, ToggleButton, MenuItem 等)
  ↓
讀取屬性：
  - Content (ContentControl.Content)
  - ToolTip
  - Command (ICommandSource.Command)
  - AutomationProperties.AutomationId/Name
  - Doc.Control.* 附加屬性
  ↓
計算 Bounds (TransformToAncestor)
  ↓
依 Doc.Control.Order → 視覺順序排序
  ↓
產生 ControlInfo 清單
```

### 4. 多語系切換流程

```
對每個語系 (zh-TW, en-US, ...)
  ↓
ILocalizationBridge.LoadLanguageAsync(lang)
  ↓
根據模式載入資源：
  - ResourceDictionary: 插入 MergedDictionaries[0]
  - Resx: 設定 ResourceManager.Culture
  - Custom: 呼叫自訂實作
  ↓
設定執行緒文化：
  - Thread.CurrentCulture = CultureInfo(lang)
  - Thread.CurrentUICulture = CultureInfo(lang)
  ↓
設定 WPF Language 屬性：
  - FrameworkElement.Language = XmlLanguage.GetLanguage(lang)
  ↓
Dispatcher 處理待處理事件
  ↓
繼續渲染流程
```

## 🧩 擴充點

### 1. 自訂頁面探索

實作 `IDiscoveryService`：

```csharp
public class CustomDiscoveryService : IDiscoveryService
{
    public async Task<IEnumerable<PageInfo>> DiscoverPagesAsync(
        string assemblyPath, IRunContext context)
    {
        // 自訂探索邏輯
        // 例如：從設定檔讀取頁面清單、解析專案檔等
    }
}
```

### 2. 自訂語系橋接

實作 `ILocalizationBridge`：

```csharp
public class CustomLocalizationBridge : ILocalizationBridge
{
    public async Task LoadLanguageAsync(string languageCode)
    {
        // 從資料庫/API 載入翻譯
    }
    
    public string ResolveString(string key, string? fallback = null)
    {
        // 自訂字串解析邏輯
    }
}
```

### 3. 自訂輸出格式

實作 `IOutputPipeline`：

```csharp
public class HtmlOutputPipeline : IOutputPipeline
{
    public async Task GenerateAsync(
        IEnumerable<DocumentResult> results, 
        string outputPath, 
        IRunContext context)
    {
        // 產生 HTML + CSS 靜態網站
    }
}
```

## 🎯 設計原則

### 1. 關注點分離

- **Core**：純粹抽象，不依賴 WPF
- **WpfHost**：WPF 特定實作
- **Cli**：命令列與輸出
- **Adapter**：專案特化

### 2. 依賴反轉

所有核心邏輯依賴抽象介面 (`IDiscoveryService` 等)，而非具體實作。

### 3. 可測試性

- 介面驅動設計
- Adapter 模式隔離外部相依
- 可注入 Mock 實作

### 4. 多目標相容

- Core 支援 netstandard2.0（廣泛相容）
- WpfHost 多目標涵蓋 .NET Framework 與 .NET

### 5. 零侵入預設

預設行為不需修改目標應用程式，標註屬性為選配。

## 📊 效能考量

### 渲染最佳化

- 使用隱藏視窗避免視覺閃爍
- `Dispatcher.BeginInvoke` 批次處理 UI 更新
- 固定尺寸減少版面配置計算

### 記憶體管理

- 每頁渲染後釋放 Page 實例
- 圖片編碼後立即寫入檔案
- 避免保留大型 Visual Tree 參考

### 並行處理

- 預設單執行緒序列化（STA 限制）
- 可選多製程平行處理不同語系

## 🔒 安全性

### Assembly 載入隔離

- Out-of-Process 模式避免污染呼叫端
- 使用 `AppDomain` 隔離（.NET Framework）
- 使用 `AssemblyLoadContext`（.NET Core+）

### 權限最小化

- 只需檔案讀取與寫入權限
- 不需系統管理員權限

---

**建立日期**：2025-11-03  
**版本**：1.0.0
