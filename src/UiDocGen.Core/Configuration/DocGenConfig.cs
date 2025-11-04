using System;
using System.Collections.Generic;

namespace UiDocGen.Core.Configuration
{
    /// <summary>
    /// 文件產生設定
    /// </summary>
    public class DocGenConfig
    {
        /// <summary>
        /// 目標組件路徑
        /// </summary>
        public string TargetAssembly { get; set; } = string.Empty;

        /// <summary>
        /// 啟動 XAML (App.xaml 或特定 Window/Page)
        /// </summary>
        public string? StartupXaml { get; set; }

        /// <summary>
        /// 執行模式
        /// </summary>
        public RunMode RunMode { get; set; } = RunMode.OutOfProcess;

        /// <summary>
        /// 語系清單
        /// </summary>
        public List<string> Languages { get; set; } = new() { "zh-TW" };

        /// <summary>
        /// 語系設定
        /// </summary>
        public LocalizationConfig Localization { get; set; } = new();

        /// <summary>
        /// Adapter 設定
        /// </summary>
        public AdapterConfig? Adapter { get; set; }

        /// <summary>
        /// 包含模式 (Regex)
        /// </summary>
        public List<string> IncludePatterns { get; set; } = new();

        /// <summary>
        /// 排除模式 (Regex)
        /// </summary>
        public List<string> ExcludePatterns { get; set; } = new();

        /// <summary>
        /// 頁面種類
        /// </summary>
        public List<PageKind> PageKinds { get; set; } = new() { PageKind.Page, PageKind.Window };

        /// <summary>
        /// 渲染設定
        /// </summary>
        public RenderConfig Render { get; set; } = new();

        /// <summary>
        /// 主題設定
        /// </summary>
        public ThemeConfig? Theme { get; set; }

        /// <summary>
        /// 輸出設定
        /// </summary>
        public OutputConfig Output { get; set; } = new();

        /// <summary>
        /// 診斷設定
        /// </summary>
        public DiagnosticsConfig Diagnostics { get; set; } = new();
    }

    /// <summary>
    /// 執行模式
    /// </summary>
    public enum RunMode
    {
        /// <summary>
        /// 外部製程 (預設)
        /// </summary>
        OutOfProcess,

        /// <summary>
        /// 內部製程
        /// </summary>
        InProcess
    }

    /// <summary>
    /// 頁面種類
    /// </summary>
    public enum PageKind
    {
        Page,
        Window
    }

    /// <summary>
    /// 語系設定
    /// </summary>
    public class LocalizationConfig
    {
        /// <summary>
        /// 語系模式
        /// </summary>
        public LocalizationMode Mode { get; set; } = LocalizationMode.ResourceDictionary;

        /// <summary>
        /// ResourceDictionary URI 對照 (語系 -> URI 清單)
        /// </summary>
        public Dictionary<string, List<string>> ResourceDictionaries { get; set; } = new();

        /// <summary>
        /// Resx 基礎名稱
        /// </summary>
        public string? ResxBaseName { get; set; }

        /// <summary>
        /// 自訂語系橋接型別
        /// </summary>
        public string? CustomBridgeType { get; set; }
    }

    /// <summary>
    /// 語系模式
    /// </summary>
    public enum LocalizationMode
    {
        /// <summary>
        /// WPF ResourceDictionary (預設)
        /// </summary>
        ResourceDictionary,

        /// <summary>
        /// .NET Resx 資源
        /// </summary>
        Resx,

        /// <summary>
        /// 自訂實作
        /// </summary>
        Custom
    }

    /// <summary>
    /// Adapter 設定
    /// </summary>
    public class AdapterConfig
    {
        /// <summary>
        /// Adapter 型別 (含組件限定名)
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// 自訂引數
        /// </summary>
        public Dictionary<string, string> Args { get; set; } = new();
    }

    /// <summary>
    /// 渲染設定
    /// </summary>
    public class RenderConfig
    {
        /// <summary>
        /// DPI
        /// </summary>
        public int Dpi { get; set; } = 144;

        /// <summary>
        /// 尺寸設定
        /// </summary>
        public SizeConfig Size { get; set; } = new();

        /// <summary>
        /// 等待時間 (毫秒)
        /// </summary>
        public int QuiescenceDelay { get; set; } = 500;
    }

    /// <summary>
    /// 尺寸設定
    /// </summary>
    public class SizeConfig
    {
        /// <summary>
        /// 寬度 (null 為自動)
        /// </summary>
        public int? Width { get; set; } = 1600;

        /// <summary>
        /// 高度 (null 為自動)
        /// </summary>
        public int? Height { get; set; } = 900;
    }

    /// <summary>
    /// 主題設定
    /// </summary>
    public class ThemeConfig
    {
        /// <summary>
        /// ResourceDictionary URI 清單
        /// </summary>
        public List<string> ResourceDictionaries { get; set; } = new();
    }

    /// <summary>
    /// 輸出設定
    /// </summary>
    public class OutputConfig
    {
        /// <summary>
        /// 輸出路徑
        /// </summary>
        public string Path { get; set; } = "./docs/ui";

        /// <summary>
        /// 輸出結構
        /// </summary>
        public OutputStructure Structure { get; set; } = OutputStructure.ByLanguageFirst;

        /// <summary>
        /// 資源目錄
        /// </summary>
        public string AssetsDir { get; set; } = "assets/images";

        /// <summary>
        /// Markdown 副檔名
        /// </summary>
        public string MarkdownExtension { get; set; } = ".md";
    }

    /// <summary>
    /// 輸出結構
    /// </summary>
    public enum OutputStructure
    {
        /// <summary>
        /// 依語系優先 (預設)
        /// </summary>
        ByLanguageFirst,

        /// <summary>
        /// 依頁面優先
        /// </summary>
        ByPagesFirst
    }

    /// <summary>
    /// 診斷設定
    /// </summary>
    public class DiagnosticsConfig
    {
        /// <summary>
        /// 記錄層級
        /// </summary>
        public LogLevel LogLevel { get; set; } = LogLevel.Info;

        /// <summary>
        /// 記錄檔路徑
        /// </summary>
        public string? LogFilePath { get; set; }
    }

    /// <summary>
    /// 記錄層級
    /// </summary>
    public enum LogLevel
    {
        Trace,
        Debug,
        Info,
        Warning,
        Error
    }
}
