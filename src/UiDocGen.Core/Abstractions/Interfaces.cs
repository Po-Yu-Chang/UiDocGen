using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UiDocGen.Core.Models;

namespace UiDocGen.Core.Abstractions
{
    /// <summary>
    /// 頁面探索服務介面 - 負責從目標組件中探索可文件化的 UI 實體
    /// </summary>
    public interface IDiscoveryService
    {
        /// <summary>
        /// 探索目標組件中的頁面與視窗
        /// </summary>
        /// <param name="assemblyPath">目標組件路徑</param>
        /// <param name="context">執行環境</param>
        /// <returns>探索到的頁面資訊清單</returns>
        Task<IEnumerable<PageInfo>> DiscoverPagesAsync(string assemblyPath, IRunContext context);

        /// <summary>
        /// 套用篩選條件
        /// </summary>
        /// <param name="pages">頁面清單</param>
        /// <param name="includePatterns">包含模式 (Regex)</param>
        /// <param name="excludePatterns">排除模式 (Regex)</param>
        /// <returns>篩選後的頁面清單</returns>
        IEnumerable<PageInfo> ApplyFilters(
            IEnumerable<PageInfo> pages,
            IEnumerable<string> includePatterns,
            IEnumerable<string> excludePatterns);
    }

    /// <summary>
    /// 語系橋接介面 - 處理多語系資源載入與切換
    /// </summary>
    public interface ILocalizationBridge
    {
        /// <summary>
        /// 支援的語系清單
        /// </summary>
        IEnumerable<string> SupportedLanguages { get; }

        /// <summary>
        /// 載入指定語系
        /// </summary>
        /// <param name="languageCode">語系代碼 (如 zh-TW, en-US)</param>
        Task LoadLanguageAsync(string languageCode);

        /// <summary>
        /// 解析資源字串
        /// </summary>
        /// <param name="key">資源鍵</param>
        /// <param name="fallback">後備值</param>
        /// <returns>解析後的字串</returns>
        string ResolveString(string key, string? fallback = null);

        /// <summary>
        /// 取得缺失的資源鍵清單
        /// </summary>
        /// <param name="languageCode">語系代碼</param>
        /// <returns>缺失鍵清單</returns>
        IEnumerable<string> GetMissingKeys(string languageCode);
    }

    /// <summary>
    /// 頁面工廠介面 - 負責建立與初始化頁面實例
    /// </summary>
    public interface IPageFactory
    {
        /// <summary>
        /// 建立頁面實例
        /// </summary>
        /// <param name="pageInfo">頁面資訊</param>
        /// <param name="context">執行環境</param>
        /// <returns>頁面實例</returns>
        Task<object> CreatePageAsync(PageInfo pageInfo, IRunContext context);

        /// <summary>
        /// 初始化頁面 (注入 DataContext、樣本資料等)
        /// </summary>
        /// <param name="page">頁面實例</param>
        /// <param name="pageInfo">頁面資訊</param>
        /// <param name="context">執行環境</param>
        Task InitializePageAsync(object page, PageInfo pageInfo, IRunContext context);
    }

    /// <summary>
    /// 視覺渲染器介面 - 負責 WPF 視覺樹渲染與擷取
    /// </summary>
    public interface IVisualRenderer
    {
        /// <summary>
        /// 渲染頁面為圖片
        /// </summary>
        /// <param name="page">頁面實例</param>
        /// <param name="width">寬度 (null 為自動)</param>
        /// <param name="height">高度 (null 為自動)</param>
        /// <param name="dpi">DPI 設定</param>
        /// <returns>圖片位元組陣列 (PNG)</returns>
        Task<byte[]> RenderToImageAsync(object page, int? width, int? height, int dpi);

        /// <summary>
        /// 等待 UI 穩定 (動畫、版面配置完成)
        /// </summary>
        /// <param name="milliseconds">等待毫秒數</param>
        Task WaitForQuiescenceAsync(int milliseconds = 500);
    }

    /// <summary>
    /// 控制項抽取器介面 - 從視覺樹抽取控制項  Metadata
    /// </summary>
    public interface IControlExtractor
    {
        /// <summary>
        /// 抽取頁面中的控制項資訊
        /// </summary>
        /// <param name="page">頁面實例</param>
        /// <param name="context">執行環境</param>
        /// <returns>控制項資訊清單</returns>
        Task<IEnumerable<ControlInfo>> ExtractControlsAsync(object page, IRunContext context);

        /// <summary>
        /// 擷取控制項裁圖
        /// </summary>
        /// <param name="page">頁面實例</param>
        /// <param name="control">控制項實例</param>
        /// <param name="margin">邊界 (px)</param>
        /// <returns>裁圖位元組陣列 (PNG)</returns>
        Task<byte[]> CropControlAsync(object page, object control, int margin = 8);
    }

    /// <summary>
    /// 輸出管線介面 - 產生 Markdown 與圖片
    /// </summary>
    public interface IOutputPipeline
    {
        /// <summary>
        /// 產生文件輸出
        /// </summary>
        /// <param name="results">文件產生結果</param>
        /// <param name="outputPath">輸出路徑</param>
        /// <param name="context">執行環境</param>
        Task GenerateAsync(IEnumerable<DocumentResult> results, string outputPath, IRunContext context);

        /// <summary>
        /// 產生全域索引
        /// </summary>
        /// <param name="languages">語系清單</param>
        /// <param name="outputPath">輸出路徑</param>
        Task GenerateGlobalIndexAsync(IEnumerable<string> languages, string outputPath);

        /// <summary>
        /// 產生稽核報告 (缺字、PageId 對照等)
        /// </summary>
        /// <param name="results">文件產生結果</param>
        /// <param name="outputPath">輸出路徑</param>
        Task GenerateAuditReportsAsync(IEnumerable<DocumentResult> results, string outputPath);
    }

    /// <summary>
    /// 應用程式 Adapter 介面 - 專案特定整合
    /// </summary>
    public interface IAppAdapter
    {
        /// <summary>
        /// 設定應用程式環境
        /// </summary>
        /// <param name="app">WPF Application 實例</param>
        /// <param name="context">執行環境</param>
        Task ConfigureApplicationAsync(object app, IRunContext context);

        /// <summary>
        /// 建立服務提供者 (IoC 容器)
        /// </summary>
        /// <returns>服務提供者</returns>
        IServiceProvider? CreateServiceProvider();

        /// <summary>
        /// 提供樣本資料
        /// </summary>
        /// <param name="pageType">頁面型別</param>
        /// <param name="dataContextType">DataContext 型別</param>
        /// <returns>樣本資料實例</returns>
        object? ProvideSampleData(Type pageType, Type? dataContextType);
    }

    /// <summary>
    /// 執行環境介面
    /// </summary>
    public interface IRunContext
    {
        /// <summary>
        /// 目標組件路徑
        /// </summary>
        string AssemblyPath { get; }

        /// <summary>
        /// 當前語系
        /// </summary>
        string CurrentLanguage { get; }

        /// <summary>
        /// 所有語系清單
        /// </summary>
        IEnumerable<string> Languages { get; }

        /// <summary>
        /// DPI 設定
        /// </summary>
        int Dpi { get; }

        /// <summary>
        /// 渲染寬度
        /// </summary>
        int? Width { get; }

        /// <summary>
        /// 渲染高度
        /// </summary>
        int? Height { get; }

        /// <summary>
        /// 輸出路徑
        /// </summary>
        string OutputPath { get; }

        /// <summary>
        /// Adapter 實例
        /// </summary>
        IAppAdapter? Adapter { get; }

        /// <summary>
        /// 自訂參數
        /// </summary>
        IDictionary<string, string> Parameters { get; }
    }
}
