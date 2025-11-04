using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using UiDocGen.Core.Abstractions;
using UiDocGen.Core.Configuration;
using UiDocGen.Core.Models;
using UiDocGen.WpfHost.Discovery;
using UiDocGen.WpfHost.Factory;
using UiDocGen.WpfHost.Localization;
using UiDocGen.WpfHost.Rendering;
using UiDocGen.WpfHost.Extraction;

namespace UiDocGen.Cli.Services
{
    /// <summary>
    /// 文件產生編排器 - 管線協調中心
    /// </summary>
    public class DocGenOrchestrator
    {
        private readonly DocGenConfig _config;
        private readonly bool _verbose;
        private readonly IDiscoveryService _discoveryService;
        private readonly IVisualRenderer _visualRenderer;
        private readonly IControlExtractor _controlExtractor;
        private IPageFactory? _pageFactory;
        private ILocalizationBridge? _localizationBridge;
        private IAppAdapter? _adapter;

        public DocGenOrchestrator(DocGenConfig config, bool verbose = false)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _verbose = verbose;

            // 建立核心服務
            _discoveryService = new PageDiscoveryService();
            _visualRenderer = new VisualRenderService();
            _controlExtractor = new ControlExtractorService();
        }

        public async Task<ExecutionSummary> GenerateAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            var summary = new ExecutionSummary();

            try
            {
                LogVerbose("開始文件產生流程...");

                // 1. 初始化 WPF 應用程式 (如果需要)
                await EnsureWpfApplicationAsync();

                // 2. 載入 Adapter (如果設定)
                await LoadAdapterAsync();

                // 3. 建立頁面工廠
                _pageFactory = new DefaultPageFactory(_adapter);

                // 4. 建立本地化橋接
                CreateLocalizationBridge();

                // 5. 探索頁面
                LogVerbose("探索頁面...");
                var runContext = CreateRunContext();
                var allPages = await _discoveryService.DiscoverPagesAsync(_config.TargetAssembly, runContext);
                var filteredPages = _discoveryService.ApplyFilters(allPages, _config.IncludePatterns, _config.ExcludePatterns);
                
                summary.TotalPages = filteredPages.Count();
                LogVerbose($"發現 {summary.TotalPages} 個頁面");

                // 6. 為每種語言產生文件
                foreach (var language in _config.Languages)
                {
                    LogVerbose($"處理語言: {language}");
                    
                    // 切換語言
                    if (_localizationBridge != null)
                    {
                        await _localizationBridge.LoadLanguageAsync(language);
                    }

                    // 處理每個頁面
                    var documentResults = new List<DocumentResult>();
                    
                    foreach (var pageInfo in filteredPages)
                    {
                        LogVerbose($"  處理頁面: {pageInfo.PageId}");
                        
                        try
                        {
                            var result = await ProcessPageAsync(pageInfo, language);
                            documentResults.Add(result);
                            if (result.Success)
                            {
                                summary.SuccessPages++;
                            }
                            else
                            {
                                summary.FailedPages++;
                            }
                        }
                        catch (Exception ex)
                        {
                            var error = $"頁面 {pageInfo.PageId} 處理失敗: {ex.Message}";
                            summary.Errors.Add(error);
                            LogVerbose($"    錯誤: {error}");
                        }
                    }

                    // 產生語言特定的輸出
                    var outputGenerator = new MarkdownOutputGenerator(_config, language);
                    await outputGenerator.GenerateAsync(documentResults, _localizationBridge);
                }

                // 7. 產生稽核報告
                var auditGenerator = new AuditReportGenerator(_config);
                await auditGenerator.GenerateAsync(summary, _localizationBridge);

                LogVerbose("文件產生完成");
            }
            catch (Exception ex)
            {
                summary.Errors.Add($"致命錯誤: {ex.Message}");
                throw;
            }
            finally
            {
                stopwatch.Stop();
                summary.EndTime = DateTime.Now;
                
                // 清理資源
                if (_visualRenderer is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            return summary;
        }

        private async Task<DocumentResult> ProcessPageAsync(PageInfo pageInfo, string language)
        {
            var result = new DocumentResult
            {
                PageInfo = pageInfo,
                Language = language,
                Controls = new List<ControlResult>()
            };

            // 建立頁面實例
            var runContext = CreateRunContext();
            var page = await _pageFactory.CreatePageAsync(pageInfo, runContext);
            if (page != null)
            {
                await _pageFactory.InitializePageAsync(page, pageInfo, runContext);
            }

            try
            {
                if (page == null)
                {
                    result.Error = "無法建立頁面實例";
                    return result;
                }

                // 等待頁面載入完成
                await _visualRenderer.WaitForQuiescenceAsync(_config.Render.QuiescenceDelay);

                // 渲染頁面
                var pageImageData = await _visualRenderer.RenderToImageAsync(
                    page, 
                    _config.Render.Size.Width, 
                    _config.Render.Size.Height,
                    _config.Render.Dpi);

                result.HeroImage = pageImageData;

                // 抽取控制項
                var controls = await _controlExtractor.ExtractControlsAsync(page, runContext);
                
                foreach (var control in controls)
                {
                    var controlResult = new ControlResult
                    {
                        Info = control
                    };

                    // 裁切控制項圖片
                    if (control.Bounds != null)
                    {
                        try
                        {
                            var controlImageData = await _controlExtractor.CropControlAsync(
                                page, 
                                control.Bounds,
                                control.CropMargin);
                            
                            controlResult.CroppedImage = controlImageData;
                        }
                        catch (Exception ex)
                        {
                            LogVerbose($"      控制項圖片產生失敗: {ex.Message}");
                        }
                    }

                    result.Controls.Add(controlResult);
                }

                // 收集缺失的本地化鍵
                if (_localizationBridge != null)
                {
                    result.MissingKeys = _localizationBridge.GetMissingKeys(language).ToList();
                }
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
            }
            finally
            {
                if (page is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            return result;
        }

        private async Task EnsureWpfApplicationAsync()
        {
            await Task.Run(() =>
            {
                if (Application.Current == null)
                {
                    // 在 STA 執行緒中建立 WPF 應用程式
                    var app = new Application();
                    app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                }
            });
        }

        private async Task LoadAdapterAsync()
        {
            if (_config.Adapter?.Type == null)
                return;

            try
            {
                LogVerbose($"載入 Adapter: {_config.Adapter.Type}");
                
                var adapterType = Type.GetType(_config.Adapter.Type);
                if (adapterType == null)
                {
                    throw new TypeLoadException($"找不到 Adapter 類型: {_config.Adapter.Type}");
                }

                _adapter = (IAppAdapter)Activator.CreateInstance(adapterType)!;
                
                // 設定 Adapter
                var runContext = CreateRunContext();
                await _adapter.ConfigureApplicationAsync(null!, runContext);
                
                LogVerbose("Adapter 載入完成");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Adapter 載入失敗: {ex.Message}", ex);
            }
        }

        private void CreateLocalizationBridge()
        {
            switch (_config.Localization.Mode)
            {
                case LocalizationMode.ResourceDictionary:
                    // Use ResourceDictionary localization with configured dictionaries
                    LogVerbose($"使用 ResourceDictionary 本地化");
                    // ResourceDictionaryBridge 將從 Application.Current.Resources.MergedDictionaries 中搜尋
                    // 無需提供路徑範本，由應用程式自己管理 ResourceDictionary
                    // 如果需要自動載入，可在此處從 config.Localization.ResourceDictionaries 獲取
                    _localizationBridge = null; // Adapter 應該設定自己的 bridge
                    break;

                case LocalizationMode.Resx:
                    if (_config.Localization.ResxBaseName != null)
                    {
                        var assembly = Assembly.LoadFrom(_config.TargetAssembly);
                        _localizationBridge = new ResxBridge(
                            _config.Localization.ResxBaseName,
                            assembly);
                        LogVerbose($"使用 Resx 本地化: {_config.Localization.ResxBaseName}");
                    }
                    break;

                case LocalizationMode.Custom:
                    // 由 Adapter 提供自訂本地化
                    LogVerbose("使用自訂本地化 (由 Adapter 提供)");
                    break;
            }
        }

        private IRunContext CreateRunContext()
        {
            return new CliRunContext(_config);
        }

        private void LogVerbose(string message)
        {
            if (_verbose)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
            }
        }
    }

    /// <summary>
    /// CLI 執行環境實作
    /// </summary>
    internal class CliRunContext : IRunContext
    {
        public string AssemblyPath { get; }
        public string CurrentLanguage { get; set; } = "zh-TW";
        public IEnumerable<string> Languages { get; }
        public int Dpi { get; }
        public int? Width { get; }
        public int? Height { get; }
        public string OutputPath { get; }
        public IAppAdapter? Adapter { get; set; }
        public IDictionary<string, string> Parameters { get; }

        public CliRunContext(DocGenConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            AssemblyPath = config.TargetAssembly;
            Languages = config.Languages;
            Dpi = config.Render.Dpi;
            Width = config.Render.Size.Width;
            Height = config.Render.Size.Height;
            OutputPath = config.Output.Path;
            Parameters = new Dictionary<string, string>();
        }

        private DocGenConfig Config { get; }
    }
}