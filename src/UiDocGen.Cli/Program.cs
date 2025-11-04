using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UiDocGen.Cli.Services;
using UiDocGen.Core.Configuration;

namespace UiDocGen.Cli
{
    /// <summary>
    /// UiDocGen 命令列程式進入點
    /// </summary>
    class Program
    {
        /// <summary>
        /// 主程式進入點 - 需要 STAThread 支援 WPF
        /// </summary>
        [STAThread]
        static async Task<int> Main(string[] args)
        {
            // 建立根命令
            var rootCommand = CreateRootCommand();

            try
            {
                return await rootCommand.InvokeAsync(args);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"錯誤: {ex.Message}");
                Console.ResetColor();
                return 1;
            }
        }

        private static RootCommand CreateRootCommand()
        {
            var rootCommand = new RootCommand("UiDocGen - WPF UI 文件自動產生器")
            {
                CreateGenerateCommand()
            };

            return rootCommand;
        }

        private static Command CreateGenerateCommand()
        {
            var generateCommand = new Command("generate", "產生 WPF UI 操作文件");

            // 必要參數
            var assemblyOption = new Option<FileInfo>("--assembly", "目標 WPF 組件路徑")
            {
                IsRequired = true
            };
            assemblyOption.AddAlias("-a");

            var outputOption = new Option<DirectoryInfo>("--output", "輸出目錄路徑")
            {
                IsRequired = true
            };
            outputOption.AddAlias("-o");

            // 選用參數
            var configOption = new Option<FileInfo?>("--config", "設定檔路徑 (YAML/JSON)");
            configOption.AddAlias("-c");

            var languagesOption = new Option<string[]>("--languages", "語言清單 (預設: zh-TW,zh-CN,en-US)")
            {
                AllowMultipleArgumentsPerToken = true
            };
            languagesOption.AddAlias("-l");

            var adapterOption = new Option<string?>("--adapter", "Adapter 類型全名");

            var resourceDictOption = new Option<string?>("--resource-dict", "ResourceDictionary 路徑範本");
            resourceDictOption.AddAlias("--rd");

            var dpiOption = new Option<int>("--dpi", () => 96, "渲染 DPI");

            var sizeOption = new Option<string>("--size", () => "1600x900", "渲染尺寸 (寬x高)");

            var verboseOption = new Option<bool>("--verbose", "詳細輸出");
            verboseOption.AddAlias("-v");

            var forceOption = new Option<bool>("--force", "強制覆寫輸出目錄");
            forceOption.AddAlias("-f");

            // 加入選項
            generateCommand.AddOption(assemblyOption);
            generateCommand.AddOption(outputOption);
            generateCommand.AddOption(configOption);
            generateCommand.AddOption(languagesOption);
            generateCommand.AddOption(adapterOption);
            generateCommand.AddOption(resourceDictOption);
            generateCommand.AddOption(dpiOption);
            generateCommand.AddOption(sizeOption);
            generateCommand.AddOption(verboseOption);
            generateCommand.AddOption(forceOption);

            // 設定處理函式 (使用 InvocationContext 避免參數過多問題)
            generateCommand.SetHandler(async (context) =>
            {
                var assembly = context.ParseResult.GetValueForOption(assemblyOption)!;
                var output = context.ParseResult.GetValueForOption(outputOption)!;
                var config = context.ParseResult.GetValueForOption(configOption);
                var languages = context.ParseResult.GetValueForOption(languagesOption)!;
                var adapter = context.ParseResult.GetValueForOption(adapterOption);
                var resourceDict = context.ParseResult.GetValueForOption(resourceDictOption);
                var dpi = context.ParseResult.GetValueForOption(dpiOption);
                var size = context.ParseResult.GetValueForOption(sizeOption) ?? "auto";
                var verbose = context.ParseResult.GetValueForOption(verboseOption);
                var force = context.ParseResult.GetValueForOption(forceOption);
                
                await ExecuteGenerateAsync(assembly, output, config, languages, adapter, resourceDict, dpi, size, verbose, force);
            });

            return generateCommand;
        }

        private static async Task ExecuteGenerateAsync(
            FileInfo assembly,
            DirectoryInfo output,
            FileInfo? config,
            string[] languages,
            string? adapter,
            string? resourceDict,
            int dpi,
            string size,
            bool verbose,
            bool force)
        {
            // 驗證組件檔案
            if (!assembly.Exists)
            {
                throw new FileNotFoundException($"找不到組件檔案: {assembly.FullName}");
            }

            // 建立設定
            var docGenConfig = await LoadOrCreateConfigAsync(config, assembly, output, languages, adapter, resourceDict, dpi, size);

            // 驗證輸出目錄
            if (output.Exists && output.GetFileSystemInfos().Length > 0 && !force)
            {
                throw new InvalidOperationException($"輸出目錄不為空: {output.FullName}，使用 --force 強制覆寫");
            }

            // 建立文件產生器
            var orchestrator = new DocGenOrchestrator(docGenConfig, verbose);

            // 執行產生
            Console.WriteLine($"開始產生文件...");
            Console.WriteLine($"組件: {assembly.FullName}");
            Console.WriteLine($"輸出: {output.FullName}");
            Console.WriteLine($"語言: {string.Join(", ", docGenConfig.Languages)}");

            var result = await orchestrator.GenerateAsync();

            // 輸出結果
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✅ 文件產生完成!");
            Console.ResetColor();
            Console.WriteLine($"總頁面: {result.TotalPages}");
            Console.WriteLine($"成功: {result.SuccessPages}, 失敗: {result.FailedPages}");
            Console.WriteLine($"處理時間: {(result.EndTime - result.StartTime):mm\\:ss}");

            if (result.Errors.Count > 0)
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"⚠️  {result.Errors.Count} 個警告:");
                Console.ResetColor();
                foreach (var error in result.Errors)
                {
                    Console.WriteLine($"  • {error}");
                }
            }
        }

        private static async Task<DocGenConfig> LoadOrCreateConfigAsync(
            FileInfo? configFile,
            FileInfo assembly,
            DirectoryInfo output,
            string[] languages,
            string? adapter,
            string? resourceDict,
            int dpi,
            string size)
        {
            DocGenConfig config;

            if (configFile != null && configFile.Exists)
            {
                // 載入設定檔
                var configLoader = new ConfigLoader();
                config = await configLoader.LoadAsync(configFile.FullName);
                Console.WriteLine($"載入設定檔: {configFile.FullName}");
            }
            else
            {
                // 建立預設設定
                config = new DocGenConfig();
            }

            // 覆寫命令列參數
            config.TargetAssembly = assembly.FullName;
            config.Output.Path = output.FullName;

            if (languages.Length > 0)
            {
                config.Languages = languages.ToList();
            }

            if (!string.IsNullOrEmpty(adapter))
            {
                config.Adapter ??= new AdapterConfig();
                config.Adapter.Type = adapter;
            }

            if (!string.IsNullOrEmpty(resourceDict))
            {
                config.Localization.Mode = LocalizationMode.ResourceDictionary;
                // TODO: Parse resourceDict path template for language mapping
            }

            config.Render.Dpi = dpi;

            // 解析尺寸
            if (TryParseSize(size, out var width, out var height))
            {
                config.Render.Size.Width = width;
                config.Render.Size.Height = height;
            }

            return config;
        }

        private static bool TryParseSize(string size, out int width, out int height)
        {
            width = height = 0;
            
            if (string.IsNullOrEmpty(size))
                return false;

            var parts = size.Split('x', 'X');
            if (parts.Length != 2)
                return false;

            return int.TryParse(parts[0], out width) && int.TryParse(parts[1], out height);
        }
    }
}