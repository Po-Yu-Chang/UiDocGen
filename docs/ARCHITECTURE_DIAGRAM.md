# UiDocGen 專案架構圖

## 整體架構

```
┌─────────────────────────────────────────────────────────────┐
│                    UiDocGen 生態系統                          │
└─────────────────────────────────────────────────────────────┘

┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│  使用者/DevOps   │────▶│  UiDocGen.Cli   │────▶│  輸出文件        │
│                 │     │  (命令列工具)    │     │  (Markdown+PNG) │
└─────────────────┘     └────────┬────────┘     └─────────────────┘
                                 │
                    ┌────────────┴────────────┐
                    │                         │
            ┌───────▼────────┐       ┌───────▼────────┐
            │ UiDocGen.Core  │       │UiDocGen.WpfHost│
            │  (核心抽象)    │◀──────│  (WPF 實作)    │
            └────────────────┘       └────────┬───────┘
                                              │
                                   ┌──────────┴──────────┐
                                   │                     │
                          ┌────────▼────────┐   ┌───────▼────────┐
                          │   目標 WPF App   │   │ Adapter (選配) │
                          │   (Cosei/其他)  │◀──│ 模擬/IoC/語系  │
                          └─────────────────┘   └────────────────┘
```

## 專案相依關係

```
UiDocGen.Cli (Executable)
  ├─▶ UiDocGen.Core (Library)
  ├─▶ UiDocGen.WpfHost (Library)
  │     └─▶ UiDocGen.Core
  └─▶ [選配] UiDocGen.Adapter.* (Library)
        ├─▶ UiDocGen.Core
        ├─▶ UiDocGen.WpfHost
        └─▶ 目標應用程式 (如 Cosei)

目標 WPF 應用程式
  └─▶ [選配] UiDocGen.Annotations (僅標註，輕量)
```

## 資料流

```
1. 探索階段
   ┌────────────┐
   │ 目標組件    │
   └──────┬─────┘
          │ Assembly.LoadFrom()
          ▼
   ┌────────────────┐
   │ PageDiscovery  │ ──▶ 反射掃描型別
   │                │ ──▶ 讀取標註/附加屬性
   │                │ ──▶ 套用篩選規則
   └──────┬─────────┘
          │
          ▼
   [ List<PageInfo> ]

2. 渲染階段 (每個語系)
   ┌─────────────────┐
   │ LoadLanguage    │ ──▶ 切換 ResourceDictionary
   │                 │ ──▶ 設定 Culture
   └────────┬────────┘
            │
            ▼
   ┌─────────────────┐
   │ CreatePage      │ ──▶ Activator.CreateInstance
   │                 │ ──▶ 或透過 Adapter/IoC
   └────────┬────────┘
            │
            ▼
   ┌─────────────────┐
   │ InitializePage  │ ──▶ 注入 DataContext
   │                 │ ──▶ 套用樣本資料
   └────────┬────────┘
            │
            ▼
   ┌─────────────────┐
   │ VisualRender    │ ──▶ 隱藏視窗布局
   │                 │ ──▶ RenderTargetBitmap
   │                 │ ──▶ PNG 編碼
   └────────┬────────┘
            │
            ▼
   ┌─────────────────┐
   │ ControlExtract  │ ──▶ VisualTreeHelper 走訪
   │                 │ ──▶ 抽取 Metadata
   │                 │ ──▶ 擷取裁圖
   └────────┬────────┘
            │
            ▼
   [ DocumentResult ]

3. 輸出階段
   ┌──────────────────┐
   │ 收集所有語系結果  │
   └────────┬─────────┘
            │
   ┌────────▼────────────┐
   │ MarkdownWriter      │ ──▶ 產生 index.md
   │                     │ ──▶ 產生 pages/*.md
   │                     │ ──▶ 儲存圖片
   │                     │ ──▶ 建立 TOC/導覽
   └────────┬────────────┘
            │
   ┌────────▼────────────┐
   │ AuditReportGen      │ ──▶ page-id-map.json
   │                     │ ──▶ missing-keys.*.csv
   │                     │ ──▶ manifest.json
   └────────┬────────────┘
            │
            ▼
   ┌──────────────────┐
   │  docs/ui/        │
   │    ├─ zh-TW/     │
   │    ├─ en-US/     │
   │    └─ _audit/    │
   └──────────────────┘
```

## 輸出結構

```
docs/ui/
│
├─ index.md                     # 全域首頁（語言切換）
│
├─ zh-TW/                       # 繁體中文
│  ├─ index.md                  #   首頁 + TOC
│  └─ pages/                    #   頁面文件
│     ├─ main-menu.md           #     含：標題、描述、主圖
│     ├─ monitor.md             #          控制項表、導覽
│     └─ ...                    #          上/下頁連結
│
├─ zh-CN/                       # 簡體中文（同上結構）
│  └─ ...
│
├─ en-US/                       # 英文（同上結構）
│  └─ ...
│
├─ assets/                      # 資源檔
│  └─ images/
│     ├─ zh-TW/
│     │  ├─ main-menu/
│     │  │  ├─ hero.png         #     主圖
│     │  │  ├─ hero-callouts.png#     標注版
│     │  │  └─ controls/        #     控制項裁圖
│     │  │     ├─ btn-start.png
│     │  │     └─ ...
│     │  └─ ...
│     ├─ zh-CN/
│     └─ en-US/
│
└─ _audit/                      # 稽核報告
   ├─ page-id-map.json          #   PageId 對照表
   ├─ missing-keys.zh-TW.csv    #   繁中缺字報告
   ├─ missing-keys.zh-CN.csv    #   簡中缺字報告
   ├─ missing-keys.en-US.csv    #   英文缺字報告
   └─ manifest.json             #   執行摘要
```

## Adapter 擴充點

```
                    ┌──────────────────┐
                    │   IAppAdapter    │
                    └────────┬─────────┘
                             │ 實作
              ┌──────────────┼──────────────┐
              │              │              │
     ┌────────▼────────┐    │    ┌────────▼────────┐
     │ CoseiAppAdapter │    │    │ MyAppAdapter    │
     │                 │    │    │                 │
     │ - 啟用模擬      │    │    │ - 載入 IoC      │
     │ - 載入主題      │    │    │ - 樣本資料      │
     │ - LanguageService│   │    │ - 自訂初始化    │
     └─────────────────┘    │    └─────────────────┘
                            │
                  ┌─────────▼─────────┐
                  │  更多 Adapter...  │
                  │  (使用者自訂)     │
                  └───────────────────┘

Adapter 職責：
  1. ConfigureApplicationAsync()  ──▶ 設定 App 環境
  2. CreateServiceProvider()      ──▶ 建立 IoC 容器
  3. ProvideSampleData()          ──▶ 提供樣本資料
```

## 多目標平台支援

```
UiDocGen.Core
  ├─ netstandard2.0    (廣泛相容)
  └─ net6.0            (新功能)

UiDocGen.WpfHost
  ├─ net462            (.NET Framework 4.6.2)
  ├─ net48             (.NET Framework 4.8)
  ├─ net6.0-windows    (.NET 6 WPF)
  └─ net8.0-windows    (.NET 8 WPF)

UiDocGen.Cli
  ├─ net462            (Windows 傳統環境)
  └─ net6.0-windows    (現代 .NET)

UiDocGen.Adapter.Cosei
  └─ net48             (配合 Cosei 目標框架)
```

## 執行模式

```
┌─────────────────────────────────────────────────┐
│              Out-of-Process (預設)               │
├─────────────────────────────────────────────────┤
│                                                 │
│  UiDocGen.Cli.exe                               │
│    └─▶ 啟動獨立 WPF Application                 │
│         └─▶ 載入目標組件                        │
│              └─▶ 渲染頁面                       │
│                   └─▶ 擷取圖片                  │
│                                                 │
│  優點：隔離、安全、不污染呼叫端                  │
│  缺點：啟動成本、資源解析可能需調整              │
└─────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────┐
│              In-Process (進階)                   │
├─────────────────────────────────────────────────┤
│                                                 │
│  目標 App (如 Cosei.exe)                         │
│    └─▶ 參數 --gen-docs                         │
│         └─▶ UiDocGen.WpfHost (參考)            │
│              └─▶ 使用當前 Application           │
│                   └─▶ 渲染頁面                  │
│                        └─▶ 擷取圖片             │
│                                                 │
│  優點：資源解析一致、主題/樣式完整              │
│  缺點：需修改目標 App、耦合度較高               │
└─────────────────────────────────────────────────┘
```

---

**建立日期**：2025-11-03  
**版本**：1.0.0
