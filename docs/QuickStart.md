# UiDocGen 快速開始指南

> 10 分鐘快速上手 WPF UI 文件自動產生

## 📋 前置需求

- Windows 10 1607+ 或 Windows 11
- .NET Framework 4.6.2+ 或 .NET 6.0+/8.0+
- PowerShell 5.1+ 或 PowerShell Core 7+
- 已建構的 WPF 應用程式 (Debug 或 Release)

## 🚀 安裝

### 選項 1: 全域工具 (推薦)

```powershell
# 安裝 .NET CLI 工具
dotnet tool install --global UiDocGen.Cli

# 驗證安裝
uidocgen --version
```

### 選項 2: 獨立執行檔

1. 下載 [最新 Release](https://github.com/yourorg/UiDocGen/releases)
2. 解壓縮到任意目錄 (如 `C:\Tools\UiDocGen`)
3. 將目錄加入 PATH 或直接使用完整路徑

## 📝 第一個範例

### 1. 準備目標應用程式

確保你的 WPF 應用程式已建構：

```powershell
# 範例：建構你的 WPF App
cd C:\Projects\MyWpfApp
dotnet build -c Release

# 或使用 MSBuild
msbuild MyWpfApp.sln /t:Build /p:Configuration=Release
```

### 2. 執行文件產生（零設定）

```powershell
# 最簡單的用法 - 單一語系
uidocgen --assembly "bin\Release\MyApp.exe" --out "docs\ui"

# 執行結果
# ✓ 探索到 8 個頁面
# ✓ 渲染主圖與控制項裁圖
# ✓ 產生 Markdown 文件
# ✓ 輸出至 docs\ui\zh-TW\
```

### 3. 檢視產出結果

```powershell
# 開啟首頁
start docs\ui\zh-TW\index.md

# 或使用 Markdown 預覽工具
code docs\ui\zh-TW\index.md
```

產出結構：
```
docs/ui/
├── zh-TW/
│   ├── index.md              # 首頁 + 目錄
│   └── pages/
│       ├── main-window.md
│       ├── settings.md
│       └── ...
└── assets/
    └── images/
        └── zh-TW/
            ├── main-window/
            │   ├── hero.png
            │   └── controls/
            └── ...
```

## 🌍 多語系範例

### 啟用多語系（使用 ResourceDictionary）

```powershell
uidocgen `
  --assembly "bin\Release\MyApp.exe" `
  --out "docs\ui" `
  --lang "zh-TW,zh-CN,en-US" `
  --rd "zh-TW=pack://application:,,,/MyApp;component/Localization/zh-TW.xaml" `
  --rd "en-US=pack://application:,,,/MyApp;component/Localization/en-US.xaml"
```

產出包含三個語系的完整文件：
```
docs/ui/
├── index.md                  # 全域首頁（語言切換）
├── zh-TW/
│   ├── index.md
│   └── pages/...
├── zh-CN/
│   ├── index.md
│   └── pages/...
├── en-US/
│   ├── index.md
│   └── pages/...
└── _audit/
    ├── page-id-map.json      # PageId 對照表
    ├── missing-keys.zh-TW.csv
    ├── missing-keys.en-US.csv
    └── manifest.json
```

## ⚙️ 使用設定檔

建立 `uidocgen.config.yaml`：

```yaml
targetAssembly: "bin/Release/MyApp.exe"
languages:
  - zh-TW
  - en-US

localization:
  mode: ResourceDictionary
  resourceDictionaries:
    zh-TW:
      - "pack://application:,,,/MyApp;component/Localization/zh-TW.xaml"
    en-US:
      - "pack://application:,,,/MyApp;component/Localization/en-US.xaml"

render:
  dpi: 144
  size:
    width: 1600
    height: 900

output:
  path: "./docs/ui"
```

執行：
```powershell
uidocgen --config uidocgen.config.yaml
```

## 🎨 自訂輸出

### 篩選頁面

```powershell
# 只包含特定命名空間
uidocgen `
  --assembly "MyApp.exe" `
  --out "docs\ui" `
  --include "^MyApp\.Views\." `
  --include "^MyApp\.Pages\."

# 排除測試或實驗頁面
uidocgen `
  --assembly "MyApp.exe" `
  --out "docs\ui" `
  --exclude "Test|Experimental|Debug"
```

### 調整渲染品質

```powershell
# 高解析度 (4K)
uidocgen `
  --assembly "MyApp.exe" `
  --out "docs\ui" `
  --dpi 192 `
  --size 3840x2160

# 標準解析度 (FHD)
uidocgen `
  --assembly "MyApp.exe" `
  --out "docs\ui" `
  --dpi 96 `
  --size 1920x1080
```

## 🔧 進階：輕量標註

在目標專案加入 NuGet 套件：

```powershell
Install-Package UiDocGen.Annotations
```

在頁面程式碼加上屬性：

```csharp
using UiDocGen.Core.Annotations;

[UiDocGenTitle("系統設定")]
[UiDocGenOrder(10)]
[UiDocGenSection("設定")]
[UiDocGenDescription("系統參數與偏好設定")]
public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
    }
}
```

或在 XAML 使用附加屬性：

```xml
<Page xmlns:doc="clr-namespace:UiDocGen.Core.Annotations;assembly=UiDocGen.Core"
      doc:UiDocGen.PageTitle="系統設定"
      doc:UiDocGen.PageOrder="10">
    <!-- 內容 -->
</Page>
```

## 📊 檢視稽核報告

產出包含以下稽核報告：

### 1. PageId 對照表 (`_audit/page-id-map.json`)

```json
{
  "pages": [
    {
      "pageId": "MainWindow",
      "slug": "main-window",
      "typeFullName": "MyApp.Views.MainWindow",
      "languages": ["zh-TW", "en-US"]
    }
  ]
}
```

### 2. 缺字報告 (`_audit/missing-keys.en-US.csv`)

```csv
PageId,Key,FallbackValue,Context
MainWindow,Btn_Save_Content,儲存,Button Content
SettingsPage,Lbl_Theme_Text,主題,Label Text
```

### 3. 執行摘要 (`_audit/manifest.json`)

```json
{
  "startTime": "2025-11-03T10:30:00Z",
  "endTime": "2025-11-03T10:32:15Z",
  "totalPages": 8,
  "successPages": 8,
  "failedPages": 0,
  "languages": ["zh-TW", "en-US"],
  "errors": []
}
```

## 🐛 常見問題

### Q: 執行時顯示「找不到組件」

**解決方法**：確保使用絕對路徑或相對於當前目錄的正確路徑

```powershell
# ✓ 正確
uidocgen --assembly "C:\Projects\MyApp\bin\Release\MyApp.exe"

# ✓ 正確（相對路徑）
cd C:\Projects\MyApp
uidocgen --assembly "bin\Release\MyApp.exe"

# ✗ 錯誤
uidocgen --assembly "MyApp.exe"
```

### Q: 頁面渲染失敗或空白

**可能原因**：
1. 頁面建構子需要參數
2. 頁面依賴 IoC 容器服務

**解決方法**：建立自訂 Adapter（參閱 [Adapter 開發指南](AdapterGuide.md)）

### Q: 多語系切換後文字未改變

**可能原因**：頁面使用硬編碼文字而非 `{DynamicResource}`

**解決方法**：
1. 將硬編碼改為 `{DynamicResource Key}`
2. 檢視缺字報告找出未語系化的元素

### Q: 擷取圖片解析度不符預期

**解決方法**：調整 DPI 與尺寸參數

```powershell
# 高 DPI 顯示器
uidocgen --assembly "MyApp.exe" --dpi 144 --size 1920x1080

# 標準顯示器
uidocgen --assembly "MyApp.exe" --dpi 96 --size 1600x900
```

## 📚 下一步

- [架構說明](Architecture.md) - 了解 UiDocGen 內部運作
- [Adapter 開發指南](AdapterGuide.md) - 整合專案特定服務
- [API 參考](API.md) - 完整 API 文件
- [範例集](Examples/) - 更多使用範例

## 💡 小技巧

### 自動化 CI/CD 整合

在 `build.ps1` 或 CI pipeline 加入：

```powershell
# 建構應用程式
dotnet build -c Release

# 產生文件
uidocgen --config uidocgen.config.yaml

# 部署到文件網站
xcopy /E /Y docs\ui\* C:\WebRoot\manual\
```

### Git 忽略輸出目錄

在 `.gitignore` 加入：

```
docs/ui/
```

或版本控制產出（推薦用於客戶交付）：

```
# 僅忽略稽核報告
docs/ui/_audit/
```

---

**建立日期**：2025-11-03  
**版本**：1.0.0
