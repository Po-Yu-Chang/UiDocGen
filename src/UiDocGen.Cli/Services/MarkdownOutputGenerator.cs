using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UiDocGen.Core.Abstractions;
using UiDocGen.Core.Configuration;
using UiDocGen.Core.Models;

namespace UiDocGen.Cli.Services
{
    /// <summary>
    /// Markdown 輸出產生器 - 產生導覽式 Markdown 文件
    /// </summary>
    public class MarkdownOutputGenerator
    {
        private readonly DocGenConfig _config;
        private readonly string _language;
        private readonly string _languageOutputDir;

        public MarkdownOutputGenerator(DocGenConfig config, string language)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _language = language ?? throw new ArgumentNullException(nameof(language));
            _languageOutputDir = Path.Combine(_config.Output.Path, language);
        }

        public Task GenerateAsync(IEnumerable<DocumentResult> results, ILocalizationBridge? localizationBridge)
        {
            var resultsList = results.ToList();

            // 確保輸出目錄存在
            Directory.CreateDirectory(_languageOutputDir);
            Directory.CreateDirectory(Path.Combine(_languageOutputDir, "pages"));
            Directory.CreateDirectory(Path.Combine(_languageOutputDir, "assets", "images"));
            Directory.CreateDirectory(Path.Combine(_languageOutputDir, "assets", "images", "controls"));

            // 產生主頁面 (index.md)
            GenerateIndexPage(resultsList);

            // 產生個別頁面
            foreach (var result in resultsList)
            {
                GeneratePageDocument(result, resultsList);
            }

            return Task.CompletedTask;
        }

        private void GenerateIndexPage(List<DocumentResult> results)
        {
            var sb = new StringBuilder();

            // 標題
            sb.AppendLine($"# UI 文件 - {_language}");
            sb.AppendLine();

            // 語言切換
            if (_config.Languages.Count > 1)
            {
                sb.AppendLine("## 語言 / Languages");
                sb.AppendLine();
                foreach (var lang in _config.Languages)
                {
                    if (lang == _language)
                    {
                        sb.AppendLine($"- **{lang}** (目前)");
                    }
                    else
                    {
                        sb.AppendLine($"- [{lang}](../{lang}/index.md)");
                    }
                }
                sb.AppendLine();
            }

            // 目錄
            sb.AppendLine("## 目錄");
            sb.AppendLine();

            // 按群組分組
            var groupedResults = results
                .Where(r => r.Success)
                .GroupBy(r => r.PageInfo.Group ?? "其他")
                .OrderBy(g => g.Key);

            foreach (var group in groupedResults)
            {
                sb.AppendLine($"### {group.Key}");
                sb.AppendLine();

                foreach (var result in group.OrderBy(r => r.PageInfo.Order))
                {
                    sb.AppendLine($"- [{result.PageInfo.Title}](pages/{result.PageInfo.Slug}.md)");
                }
                sb.AppendLine();
            }

            // 統計資訊
            sb.AppendLine("## 統計");
            sb.AppendLine();
            sb.AppendLine($"- 總頁面數: {results.Count(r => r.Success)}");
            sb.AppendLine($"- 總控制項數: {results.Where(r => r.Success).Sum(r => r.Controls.Count)}");
            sb.AppendLine();

            // 儲存
            var indexPath = Path.Combine(_languageOutputDir, "index.md");
            File.WriteAllText(indexPath, sb.ToString(), Encoding.UTF8);
        }

        private void GeneratePageDocument(DocumentResult result, List<DocumentResult> allResults)
        {
            if (!result.Success)
            {
                return; // 跳過失敗的頁面
            }

            var sb = new StringBuilder();

            // 導覽列
            sb.AppendLine(GenerateNavigationBar(result, allResults));
            sb.AppendLine();

            // 標題與描述
            sb.AppendLine($"# {result.PageInfo.Title}");
            if (!string.IsNullOrWhiteSpace(result.PageInfo.Description))
            {
                sb.AppendLine();
                sb.AppendLine(result.PageInfo.Description);
            }
            sb.AppendLine();

            // 主圖
            if (result.HeroImage != null)
            {
                var imagePath = Path.Combine(_languageOutputDir, "assets", "images", $"{result.PageInfo.Slug}.png");
                File.WriteAllBytes(imagePath, result.HeroImage);
                
                sb.AppendLine($"![{result.PageInfo.Title}](../assets/images/{result.PageInfo.Slug}.png)");
                sb.AppendLine();
            }

            // 控制項列表
            if (result.Controls.Any())
            {
                sb.AppendLine("## 控制項");
                sb.AppendLine();
                sb.AppendLine("| # | 名稱 | 類型 | 內容 | 說明 |");
                sb.AppendLine("|---|------|------|------|------|");

                int index = 1;
                foreach (var control in result.Controls.OrderBy(c => c.Info.Order))
                {
                    var name = control.Info.Name ?? "";
                    var type = control.Info.TypeName ?? "";
                    var content = control.Info.Content ?? "";
                    var description = control.Info.Description ?? control.Info.ToolTip ?? "";

                    // 儲存控制項圖片
                    if (control.CroppedImage != null)
                    {
                        var controlImagePath = Path.Combine(_languageOutputDir, "assets", "images", "controls", 
                            $"{result.PageInfo.Slug}_{control.Info.ControlId}.png");
                        File.WriteAllBytes(controlImagePath, control.CroppedImage);
                    }

                    sb.AppendLine($"| {index} | {EscapeMarkdown(name)} | {EscapeMarkdown(type)} | {EscapeMarkdown(content)} | {EscapeMarkdown(description)} |");
                    index++;
                }
                sb.AppendLine();
            }

            // 缺失鍵警告
            if (result.MissingKeys.Any())
            {
                sb.AppendLine("---");
                sb.AppendLine();
                sb.AppendLine($"⚠️ **警告**: 此頁面有 {result.MissingKeys.Count} 個缺失的本地化鍵");
                sb.AppendLine();
            }

            // 底部導覽
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine(GenerateNavigationBar(result, allResults));

            // 儲存
            var pagePath = Path.Combine(_languageOutputDir, "pages", $"{result.PageInfo.Slug}.md");
            File.WriteAllText(pagePath, sb.ToString(), Encoding.UTF8);
        }

        private string GenerateNavigationBar(DocumentResult current, List<DocumentResult> allResults)
        {
            var successResults = allResults.Where(r => r.Success && r.Language == _language)
                .OrderBy(r => r.PageInfo.Order)
                .ToList();

            var currentIndex = successResults.FindIndex(r => r.PageInfo.PageId == current.PageInfo.PageId);
            if (currentIndex == -1)
            {
                return "[🏠 首頁](../index.md)";
            }

            var nav = new StringBuilder();

            // 上一頁
            if (currentIndex > 0)
            {
                var prev = successResults[currentIndex - 1];
                nav.Append($"[← {prev.PageInfo.Title}]({prev.PageInfo.Slug}.md)");
            }
            else
            {
                nav.Append("[← 首頁](../index.md)");
            }

            nav.Append(" | ");

            // 首頁
            nav.Append("[🏠 首頁](../index.md)");

            nav.Append(" | ");

            // 下一頁
            if (currentIndex < successResults.Count - 1)
            {
                var next = successResults[currentIndex + 1];
                nav.Append($"[{next.PageInfo.Title} →]({next.PageInfo.Slug}.md)");
            }
            else
            {
                nav.Append("[首頁 →](../index.md)");
            }

            return nav.ToString();
        }

        private string EscapeMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }

            return text.Replace("|", "\\|")
                       .Replace("\n", " ")
                       .Replace("\r", "");
        }
    }
}
