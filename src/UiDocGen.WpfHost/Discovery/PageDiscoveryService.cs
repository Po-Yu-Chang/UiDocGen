using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UiDocGen.Core.Abstractions;
using UiDocGen.Core.Annotations;
using UiDocGen.Core.Models;

namespace UiDocGen.WpfHost.Discovery
{
    /// <summary>
    /// 頁面探索服務 - 透過反射掃描目標組件
    /// </summary>
    public class PageDiscoveryService : IDiscoveryService
    {
        public async Task<IEnumerable<PageInfo>> DiscoverPagesAsync(string assemblyPath, IRunContext context)
        {
            return await Task.Run(() =>
            {
                var pages = new List<PageInfo>();

                try
                {
                    // 載入目標組件
                    var assembly = Assembly.LoadFrom(assemblyPath);

                    // 掃描所有型別
                    var types = assembly.GetTypes()
                        .Where(t => t.IsClass && !t.IsAbstract);

                    // 篩選 Page/Window 型別
                    var pageTypes = types.Where(t => IsPageOrWindow(t, context));

                    foreach (var type in pageTypes)
                    {
                        var pageInfo = CreatePageInfo(type);
                        if (pageInfo != null)
                        {
                            pages.Add(pageInfo);
                        }
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"探索頁面失敗: {ex.Message}", ex);
                }

                // 排序：Group → Order → Slug
                return pages
                    .OrderBy(p => p.Group ?? string.Empty)
                    .ThenBy(p => p.Order)
                    .ThenBy(p => p.Slug)
                    .ToList();
            });
        }

        public IEnumerable<PageInfo> ApplyFilters(
            IEnumerable<PageInfo> pages,
            IEnumerable<string> includePatterns,
            IEnumerable<string> excludePatterns)
        {
            var result = pages;

            // 套用包含模式
            if (includePatterns != null && includePatterns.Any())
            {
                result = result.Where(page =>
                    includePatterns.Any(pattern =>
                        Regex.IsMatch(page.TypeFullName, pattern, RegexOptions.IgnoreCase)));
            }

            // 套用排除模式
            if (excludePatterns != null && excludePatterns.Any())
            {
                result = result.Where(page =>
                    !excludePatterns.Any(pattern =>
                        Regex.IsMatch(page.TypeFullName, pattern, RegexOptions.IgnoreCase)));
            }

            // 移除標記為隱藏的頁面
            result = result.Where(p => !p.Hide);

            return result.ToList();
        }

        private bool IsPageOrWindow(Type type, IRunContext context)
        {
            // 檢查是否標記 UiDocGenInclude
            if (type.GetCustomAttribute<UiDocGenIncludeAttribute>() != null)
            {
                return true;
            }

            // 檢查是否為 Page 或 Window
            var baseTypeNames = GetBaseTypeNames(type);
            
            // WPF Page
            if (baseTypeNames.Contains("System.Windows.Controls.Page"))
            {
                return true;
            }

            // WPF Window
            if (baseTypeNames.Contains("System.Windows.Window"))
            {
                return true;
            }

            return false;
        }

        private IEnumerable<string> GetBaseTypeNames(Type type)
        {
            var names = new List<string>();
            var current = type;

            while (current != null && current != typeof(object))
            {
                names.Add(current.FullName ?? current.Name);
                current = current.BaseType;
            }

            return names;
        }

        private PageInfo? CreatePageInfo(Type type)
        {
            // 檢查是否標記為忽略
            if (type.GetCustomAttribute<UiDocGenIgnoreAttribute>() != null)
            {
                return null;
            }

            var pageInfo = new PageInfo
            {
                Type = type,
                TypeFullName = type.FullName ?? type.Name
            };

            // 讀取標註屬性
            ReadAttributes(type, pageInfo);

            // 產生 PageId (如果未設定)
            if (string.IsNullOrEmpty(pageInfo.PageId))
            {
                pageInfo.PageId = GeneratePageId(type);
            }

            // 產生 Slug
            pageInfo.Slug = GenerateSlug(pageInfo.PageId);

            // 設定預設標題
            if (string.IsNullOrEmpty(pageInfo.Title))
            {
                pageInfo.Title = type.Name.Replace("Page", "").Replace("Window", "");
            }

            return pageInfo;
        }

        private void ReadAttributes(Type type, PageInfo pageInfo)
        {
            // UiDocGenPageId
            var pageIdAttr = type.GetCustomAttribute<UiDocGenPageIdAttribute>();
            if (pageIdAttr != null)
            {
                pageInfo.PageId = pageIdAttr.PageId;
            }

            // UiDocGenTitle
            var titleAttr = type.GetCustomAttribute<UiDocGenTitleAttribute>();
            if (titleAttr != null)
            {
                pageInfo.Title = titleAttr.Title;
            }

            // UiDocGenDescription
            var descAttr = type.GetCustomAttribute<UiDocGenDescriptionAttribute>();
            if (descAttr != null)
            {
                pageInfo.Description = descAttr.Description;
            }

            // UiDocGenOrder
            var orderAttr = type.GetCustomAttribute<UiDocGenOrderAttribute>();
            if (orderAttr != null)
            {
                pageInfo.Order = orderAttr.Order;
            }

            // UiDocGenSection
            var sectionAttr = type.GetCustomAttribute<UiDocGenSectionAttribute>();
            if (sectionAttr != null)
            {
                pageInfo.Group = sectionAttr.Section;
            }

            // UiDocGenKeyword
            var keywordAttrs = type.GetCustomAttributes<UiDocGenKeywordAttribute>();
            if (keywordAttrs.Any())
            {
                pageInfo.Metadata["Keywords"] = string.Join(", ", keywordAttrs.Select(k => k.Keyword));
            }
        }

        private string GeneratePageId(Type type)
        {
            // 移除常見後綴並轉為 PascalCase
            var name = type.Name
                .Replace("Page", "")
                .Replace("Window", "")
                .Replace("View", "");

            return string.IsNullOrEmpty(name) ? type.Name : name;
        }

        private string GenerateSlug(string pageId)
        {
            // PascalCase → kebab-case
            var slug = Regex.Replace(pageId, "([a-z])([A-Z])", "$1-$2");
            return slug.ToLowerInvariant();
        }
    }
}
