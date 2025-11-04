using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;
using System.Threading.Tasks;
using UiDocGen.Core.Abstractions;

namespace UiDocGen.WpfHost.Localization
{
    /// <summary>
    /// Resx 本地化橋接 - 支援 .NET ResourceManager
    /// </summary>
    public class ResxBridge : ILocalizationBridge
    {
        private readonly ResourceManager _resourceManager;
        private readonly Dictionary<string, HashSet<string>> _missingKeysByLang;
        private CultureInfo? _currentCulture;

        public IEnumerable<string> SupportedLanguages { get; }

        /// <summary>
        /// 建構子
        /// </summary>
        /// <param name="baseName">Resx 基礎名稱，例如：MyApp.Properties.Resources</param>
        /// <param name="assembly">包含資源的組件</param>
        /// <param name="supportedLanguages">支援的語系清單</param>
        public ResxBridge(string baseName, System.Reflection.Assembly assembly, IEnumerable<string>? supportedLanguages = null)
        {
            _resourceManager = new ResourceManager(baseName, assembly);
            _missingKeysByLang = new Dictionary<string, HashSet<string>>();
            SupportedLanguages = supportedLanguages ?? new[] { "zh-TW", "zh-CN", "en-US" };
        }

        public Task LoadLanguageAsync(string languageCode)
        {
            try
            {
                // 解析語言代碼
                _currentCulture = CultureInfo.GetCultureInfo(languageCode);
                
                // 設定執行緒文化
                CultureInfo.CurrentUICulture = _currentCulture;
                CultureInfo.CurrentCulture = _currentCulture;

                // 確保有此語言的缺失鍵追蹤
                if (!_missingKeysByLang.ContainsKey(languageCode))
                {
                    _missingKeysByLang[languageCode] = new HashSet<string>();
                }

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"切換語言失敗 ({languageCode}): {ex.Message}", ex);
            }
        }

        public string ResolveString(string key, string? fallback = null)
        {
            try
            {
                var value = _resourceManager.GetString(key, _currentCulture);
                if (value == null)
                {
                    if (_currentCulture != null)
                    {
                        var langCode = _currentCulture.Name;
                        if (!_missingKeysByLang.ContainsKey(langCode))
                        {
                            _missingKeysByLang[langCode] = new HashSet<string>();
                        }
                        _missingKeysByLang[langCode].Add(key);
                    }
                    return fallback ?? key;
                }
                return value;
            }
            catch
            {
                if (_currentCulture != null)
                {
                    var langCode = _currentCulture.Name;
                    if (!_missingKeysByLang.ContainsKey(langCode))
                    {
                        _missingKeysByLang[langCode] = new HashSet<string>();
                    }
                    _missingKeysByLang[langCode].Add(key);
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
