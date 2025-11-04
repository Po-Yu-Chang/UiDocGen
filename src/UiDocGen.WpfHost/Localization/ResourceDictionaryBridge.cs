using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using UiDocGen.Core.Abstractions;

namespace UiDocGen.WpfHost.Localization
{
    /// <summary>
    /// ResourceDictionary 本地化橋接 - 支援 WPF ResourceDictionary 切換
    /// </summary>
    public class ResourceDictionaryBridge : ILocalizationBridge
    {
        private readonly string _resourcePathTemplate;
        private readonly Dictionary<string, HashSet<string>> _missingKeysByLang;
        private ResourceDictionary? _currentDictionary;
        private string? _currentLanguage;

        public IEnumerable<string> SupportedLanguages { get; }

        /// <summary>
        /// 建構子
        /// </summary>
        /// <param name="resourcePathTemplate">ResourceDictionary 路徑範本，例如：/Localization/Resources.{lang}.xaml</param>
        /// <param name="supportedLanguages">支援的語系清單</param>
        public ResourceDictionaryBridge(string resourcePathTemplate, IEnumerable<string>? supportedLanguages = null)
        {
            _resourcePathTemplate = resourcePathTemplate ?? throw new ArgumentNullException(nameof(resourcePathTemplate));
            _missingKeysByLang = new Dictionary<string, HashSet<string>>();
            SupportedLanguages = supportedLanguages ?? new[] { "zh-TW", "zh-CN", "en-US" };
        }

        public async Task LoadLanguageAsync(string languageCode)
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    // 產生資源路徑
                    var resourcePath = _resourcePathTemplate.Replace("{lang}", languageCode);

                    // 載入資源字典
                    var resourceDict = new ResourceDictionary
                    {
                        Source = new Uri(resourcePath, UriKind.RelativeOrAbsolute)
                    };

                    // 移除舊的語言資源
                    if (_currentDictionary != null)
                    {
                        Application.Current.Resources.MergedDictionaries.Remove(_currentDictionary);
                    }

                    // 加入新的語言資源
                    Application.Current.Resources.MergedDictionaries.Add(resourceDict);
                    _currentDictionary = resourceDict;
                    _currentLanguage = languageCode;

                    // 確保有此語言的缺失鍵追蹤
                    if (!_missingKeysByLang.ContainsKey(languageCode))
                    {
                        _missingKeysByLang[languageCode] = new HashSet<string>();
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"切換語言失敗 ({languageCode}): {ex.Message}", ex);
                }
            });
        }

        public string ResolveString(string key, string? fallback = null)
        {
            try
            {
                var resource = Application.Current.TryFindResource(key);
                if (resource == null)
                {
                    if (_currentLanguage != null)
                    {
                        if (!_missingKeysByLang.ContainsKey(_currentLanguage))
                        {
                            _missingKeysByLang[_currentLanguage] = new HashSet<string>();
                        }
                        _missingKeysByLang[_currentLanguage].Add(key);
                    }
                    return fallback ?? key;
                }

                return resource.ToString() ?? fallback ?? key;
            }
            catch
            {
                if (_currentLanguage != null)
                {
                    if (!_missingKeysByLang.ContainsKey(_currentLanguage))
                    {
                        _missingKeysByLang[_currentLanguage] = new HashSet<string>();
                    }
                    _missingKeysByLang[_currentLanguage].Add(key);
                }
                return fallback ?? key;
            }
        }

        public IEnumerable<string> GetMissingKeys(string languageCode)
        {
            return _missingKeysByLang.ContainsKey(languageCode)
                ? _missingKeysByLang[languageCode].ToList()
                : Enumerable.Empty<string>();
        }
    }
}
