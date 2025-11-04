using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UiDocGen.Core.Abstractions;
using UiDocGen.Core.Configuration;
using UiDocGen.Core.Models;

namespace UiDocGen.Cli.Services
{
    /// <summary>
    /// 稽核報告產生器 - 產生缺失鍵、頁面對應等報告
    /// </summary>
    public class AuditReportGenerator
    {
        private readonly DocGenConfig _config;

        public AuditReportGenerator(DocGenConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public async Task GenerateAsync(ExecutionSummary summary, ILocalizationBridge? localizationBridge)
        {
            var auditDir = Path.Combine(_config.Output.Path, "_audit");
            Directory.CreateDirectory(auditDir);

            // 產生執行摘要
            await GenerateExecutionSummaryAsync(auditDir, summary);

            // 產生缺失鍵報告
            if (localizationBridge != null)
            {
                await GenerateMissingKeysReportAsync(auditDir, localizationBridge);
            }

            // 產生頁面對應清單
            await GeneratePageMappingAsync(auditDir);

            // 產生文件資訊清單
            await GenerateManifestAsync(auditDir, summary);
        }

        private Task GenerateExecutionSummaryAsync(string auditDir, ExecutionSummary summary)
        {
            var report = new
            {
                GeneratedAt = DateTime.Now,
                TotalPages = summary.TotalPages,
                SuccessPages = summary.SuccessPages,
                FailedPages = summary.FailedPages,
                ElapsedTime = (summary.EndTime - summary.StartTime).ToString(@"mm\:ss"),
                Languages = _config.Languages,
                Errors = summary.Errors,
                Configuration = new
                {
                    AssemblyPath = _config.TargetAssembly,
                    OutputPath = _config.Output.Path,
                    LocalizationMode = _config.Localization.Mode.ToString(),
                    RenderSettings = new
                    {
                        Width = _config.Render.Size.Width,
                        Height = _config.Render.Size.Height,
                        _config.Render.Dpi
                    }
                }
            };

            var json = JsonConvert.SerializeObject(report, Formatting.Indented);

            var summaryPath = Path.Combine(auditDir, "execution-summary.json");
            File.WriteAllText(summaryPath, json, Encoding.UTF8);

            return Task.CompletedTask;
        }

        private Task GenerateMissingKeysReportAsync(string auditDir, ILocalizationBridge localizationBridge)
        {
            foreach (var language in _config.Languages)
            {
                var missingKeys = localizationBridge.GetMissingKeys(language).ToList();
                
                if (missingKeys.Any())
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"# 缺失本地化鍵報告 - {language}");
                    sb.AppendLine();
                    sb.AppendLine($"產生時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    sb.AppendLine($"總計: {missingKeys.Count} 個缺失鍵");
                    sb.AppendLine();
                    sb.AppendLine("## 缺失鍵清單");
                    sb.AppendLine();

                    foreach (var key in missingKeys.OrderBy(k => k))
                    {
                        sb.AppendLine($"- `{key}`");
                    }

                    var reportPath = Path.Combine(auditDir, $"missing-keys.{language}.md");
                    File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);

                    // 同時產生 CSV 格式
                    var csvContent = "Key,Language,Type\n" + 
                        string.Join("\n", missingKeys.Select(k => $"\"{k}\",\"{language}\",\"Missing\""));
                    
                    var csvPath = Path.Combine(auditDir, $"missing-keys.{language}.csv");
                    File.WriteAllText(csvPath, csvContent, Encoding.UTF8);
                }
            }

            return Task.CompletedTask;
        }

        private Task GeneratePageMappingAsync(string auditDir)
        {
            // 這個方法需要存取頁面探索結果，現在先產生基本格式
            var sb = new StringBuilder();
            sb.AppendLine("# 頁面對應清單");
            sb.AppendLine();
            sb.AppendLine($"產生時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("| PageId | Slug | TypeName | Assembly |");
            sb.AppendLine("|--------|------|----------|----------|");
            
            // TODO: 實際的頁面對應需要從探索結果取得
            sb.AppendLine("| - | - | - | - |");
            sb.AppendLine();
            sb.AppendLine("> 注意: 頁面對應清單需要在實際執行時產生");

            var mappingPath = Path.Combine(auditDir, "page-id-map.md");
            File.WriteAllText(mappingPath, sb.ToString(), Encoding.UTF8);

            // JSON 格式
            var mappingJson = new
            {
                GeneratedAt = DateTime.Now,
                Pages = Array.Empty<object>(), // TODO: 填入實際頁面資料
                Note = "頁面對應清單需要在實際執行時產生"
            };

            var jsonContent = JsonConvert.SerializeObject(mappingJson, Formatting.Indented);

            var jsonPath = Path.Combine(auditDir, "page-id-map.json");
            File.WriteAllText(jsonPath, jsonContent, Encoding.UTF8);

            return Task.CompletedTask;
        }

        private Task GenerateManifestAsync(string auditDir, ExecutionSummary summary)
        {
            var manifest = new
            {
                SchemaVersion = "1.0",
                GeneratedAt = DateTime.Now,
                Generator = new
                {
                    Name = "UiDocGen",
                    Version = "1.0.0"
                },
                Source = new
                {
                    AssemblyPath = _config.TargetAssembly,
                    AssemblyName = Path.GetFileName(_config.TargetAssembly)
                },
                Output = new
                {
                    Languages = _config.Languages,
                    TotalPages = summary.TotalPages,
                    SuccessPages = summary.SuccessPages,
                    FailedPages = summary.FailedPages,
                    HasErrors = summary.Errors.Any(),
                    ErrorCount = summary.Errors.Count
                },
                Structure = new
                {
                    IndexFiles = _config.Languages.Select(lang => $"{lang}/index.md").ToArray(),
                    PageDirectory = _config.Languages.Select(lang => $"{lang}/pages/").ToArray(),
                    ImageDirectory = _config.Languages.Select(lang => $"{lang}/images/").ToArray(),
                    AuditDirectory = "_audit/"
                },
                Files = new
                {
                    ExecutionSummary = "_audit/execution-summary.json",
                    PageMapping = "_audit/page-id-map.json",
                    MissingKeysReports = _config.Languages.Select(lang => $"_audit/missing-keys.{lang}.md").ToArray()
                }
            };

            var json = JsonConvert.SerializeObject(manifest, Formatting.Indented);

            var manifestPath = Path.Combine(auditDir, "manifest.json");
            File.WriteAllText(manifestPath, json, Encoding.UTF8);

            return Task.CompletedTask;
        }
    }
}