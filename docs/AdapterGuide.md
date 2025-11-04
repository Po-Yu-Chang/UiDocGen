# Adapter 開發指南

> 整合 UiDocGen 與專案特定服務的完整指南

## 📋 什麼是 Adapter？

Adapter 是一個實作 `IAppAdapter` 介面的類別，用於：

- 🎯 初始化應用程式環境 (主題、資源、設定)
- 🔌 整合 IoC 容器與服務
- 📊 提供樣本資料或模擬資料
- 🌍 整合自訂語系服務
- ⚙️ 專案特定初始化邏輯

## 🎯 何時需要 Adapter？

### 不需要 Adapter（零程式碼整合）

✅ 頁面可直接建構（無參數建構子）  
✅ 頁面不依賴外部服務或 IoC  
✅ 使用標準 ResourceDictionary 語系  
✅ 靜態畫面即可滿足文件需求

### 需要 Adapter

❌ 頁面建構子需要服務注入  
❌ 頁面依賴 IoC 容器 (如 Unity, Autofac)  
❌ 需要模擬資料填充 DataContext  
❌ 使用自訂語系服務 (非 ResourceDictionary)  
❌ 需要特定主題或資源初始化

## 🏗️ Adapter 架構

### IAppAdapter 介面

```csharp
public interface IAppAdapter
{
    /// <summary>
    /// 設定應用程式環境
    /// </summary>
    Task ConfigureApplicationAsync(object app, IRunContext context);

    /// <summary>
    /// 建立服務提供者 (IoC 容器)
    /// </summary>
    IServiceProvider? CreateServiceProvider();

    /// <summary>
    /// 提供樣本資料
    /// </summary>
    object? ProvideSampleData(Type pageType, Type? dataContextType);
}
```

### IRunContext 環境資訊

```csharp
public interface IRunContext
{
    string AssemblyPath { get; }           // 目標組件路徑
    string CurrentLanguage { get; }        // 當前語系
    IEnumerable<string> Languages { get; } // 所有語系
    int Dpi { get; }                       // DPI 設定
    int? Width { get; }                    // 渲染寬度
    int? Height { get; }                   // 渲染高度
    string OutputPath { get; }             // 輸出路徑
    IDictionary<string, string> Parameters { get; } // 自訂參數
}
```

## 📝 基礎 Adapter 範例

### 1. 最簡 Adapter

```csharp
using UiDocGen.Core.Abstractions;

namespace MyApp.DocGen
{
    public class MyAppAdapter : IAppAdapter
    {
        public async Task ConfigureApplicationAsync(object app, IRunContext context)
        {
            // 載入主題資源
            var application = (Application)app;
            application.Resources.MergedDictionaries.Add(
                new ResourceDictionary { 
                    Source = new Uri("/MyApp;component/Themes/Default.xaml", UriKind.Relative) 
                });
        }

        public IServiceProvider? CreateServiceProvider()
        {
            // 不使用 IoC
            return null;
        }

        public object? ProvideSampleData(Type pageType, Type? dataContextType)
        {
            // 靜態頁面，無需樣本資料
            return null;
        }
    }
}
```

使用：

```powershell
uidocgen `
  --assembly "bin\Release\MyApp.exe" `
  --out "docs\ui" `
  --adapter "MyApp.DocGen.MyAppAdapter, MyApp"
```

### 2. IoC 整合 Adapter

```csharp
using Microsoft.Extensions.DependencyInjection;
using UiDocGen.Core.Abstractions;

namespace MyApp.DocGen
{
    public class MyAppIoCAdapter : IAppAdapter
    {
        private IServiceProvider? _serviceProvider;

        public async Task ConfigureApplicationAsync(object app, IRunContext context)
        {
            // 建立服務容器
            _serviceProvider = CreateServiceProvider();
            
            // 初始化應用程式服務
            var initService = _serviceProvider.GetService<IInitializationService>();
            if (initService != null)
            {
                await initService.InitializeAsync();
            }
        }

        public IServiceProvider? CreateServiceProvider()
        {
            var services = new ServiceCollection();
            
            // 註冊服務
            services.AddSingleton<IDataService, MockDataService>();
            services.AddSingleton<IConfigService, ConfigService>();
            services.AddTransient<MainViewModel>();
            services.AddTransient<SettingsViewModel>();
            
            return services.BuildServiceProvider();
        }

        public object? ProvideSampleData(Type pageType, Type? dataContextType)
        {
            if (_serviceProvider == null || dataContextType == null)
                return null;

            // 從 IoC 解析 ViewModel
            return _serviceProvider.GetService(dataContextType);
        }
    }
}
```

### 3. 模擬資料 Adapter

```csharp
using UiDocGen.Core.Abstractions;

namespace MyApp.DocGen
{
    public class MyAppSimulationAdapter : IAppAdapter
    {
        private readonly Dictionary<Type, object> _sampleDataCache = new();

        public async Task ConfigureApplicationAsync(object app, IRunContext context)
        {
            // 檢查是否啟用模擬
            if (context.Parameters.TryGetValue("EnableSimulation", out var enableSim) 
                && bool.Parse(enableSim))
            {
                // 啟動模擬引擎
                await MyApp.Simulation.SimulationEngine.StartAsync();
            }
        }

        public IServiceProvider? CreateServiceProvider()
        {
            return null;
        }

        public object? ProvideSampleData(Type pageType, Type? dataContextType)
        {
            if (dataContextType == null)
                return null;

            // 快取樣本資料
            if (_sampleDataCache.TryGetValue(dataContextType, out var cached))
                return cached;

            // 產生樣本資料
            var sampleData = CreateSampleData(dataContextType);
            _sampleDataCache[dataContextType] = sampleData;
            return sampleData;
        }

        private object CreateSampleData(Type type)
        {
            if (type == typeof(MainViewModel))
            {
                return new MainViewModel
                {
                    Title = "主畫面",
                    CurrentUser = "測試使用者",
                    Items = GenerateSampleItems(10)
                };
            }

            if (type == typeof(DashboardViewModel))
            {
                return new DashboardViewModel
                {
                    TotalCount = 1234,
                    SuccessRate = 98.5,
                    LastUpdate = DateTime.Now
                };
            }

            // 預設：使用反射建立空實例
            return Activator.CreateInstance(type) ?? new object();
        }

        private List<ItemModel> GenerateSampleItems(int count)
        {
            return Enumerable.Range(1, count)
                .Select(i => new ItemModel
                {
                    Id = i,
                    Name = $"項目 {i}",
                    Status = i % 3 == 0 ? "完成" : "進行中"
                })
                .ToList();
        }
    }
}
```

使用：

```powershell
uidocgen `
  --assembly "MyApp.exe" `
  --out "docs\ui" `
  --adapter "MyApp.DocGen.MyAppSimulationAdapter, MyApp" `
  --adapter-arg "EnableSimulation=true"
```

## 🎨 進階範例：Cosei Adapter

### CoseiAppAdapter 完整實作

```csharp
using System;
using System.Threading.Tasks;
using System.Windows;
using Cosei.Infrastructure;
using Cosei.Localization;
using UiDocGen.Core.Abstractions;

namespace UiDocGen.Adapter.Cosei
{
    /// <summary>
    /// Cosei 專案 Adapter - 整合模擬資料與語系服務
    /// </summary>
    public class CoseiAppAdapter : IAppAdapter
    {
        private bool _initialized;

        public async Task ConfigureApplicationAsync(object app, IRunContext context)
        {
            var application = (Application)app;

            // 1. 載入 LiquidGlass 主題
            LoadTheme(application);

            // 2. 啟用模擬模式（如果參數指定）
            if (ShouldEnableSimulation(context))
            {
                await InitializeSimulationAsync(context);
            }

            // 3. 初始化語系服務
            InitializeLanguageService(context.CurrentLanguage);

            _initialized = true;
        }

        public IServiceProvider? CreateServiceProvider()
        {
            // Cosei 使用靜態 AppServices，不使用 IoC 容器
            return null;
        }

        public object? ProvideSampleData(Type pageType, Type? dataContextType)
        {
            // 模擬模式下由 AppServices 自動填充資料
            // 無需額外提供樣本資料
            return null;
        }

        private void LoadTheme(Application app)
        {
            try
            {
                var themeUri = new Uri("/Cosei;component/Styles/LiquidGlassStyles.xaml", UriKind.Relative);
                var themeDict = new ResourceDictionary { Source = themeUri };
                app.Resources.MergedDictionaries.Add(themeDict);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"警告: 無法載入主題資源 - {ex.Message}");
            }
        }

        private bool ShouldEnableSimulation(IRunContext context)
        {
            return context.Parameters.TryGetValue("EnableSimulation", out var value) 
                   && bool.TryParse(value, out var enabled) 
                   && enabled;
        }

        private async Task InitializeSimulationAsync(IRunContext context)
        {
            try
            {
                // 初始化 AppServices（包含 PLC 模擬器）
                var initResult = await AppServices.InitializeAsync();
                
                if (!initResult.Success)
                {
                    Console.WriteLine($"警告: AppServices 初始化失敗 - {initResult.ErrorMessage}");
                    return;
                }

                // 等待模擬資料穩定
                await Task.Delay(1000);

                // 取得情境參數（選用）
                if (context.Parameters.TryGetValue("SimulationScenario", out var scenario))
                {
                    ApplyScenario(scenario);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"警告: 模擬初始化失敗 - {ex.Message}");
            }
        }

        private void InitializeLanguageService(string languageCode)
        {
            try
            {
                // 確保 LanguageService 已初始化
                LanguageService.Instance.Initialize();

                // 切換至指定語系
                if (!string.IsNullOrEmpty(languageCode))
                {
                    LanguageService.Instance.ChangeLanguage(languageCode);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"警告: 語系服務初始化失敗 - {ex.Message}");
            }
        }

        private void ApplyScenario(string scenario)
        {
            // 根據情境套用不同的模擬資料
            switch (scenario.ToLower())
            {
                case "production":
                    // 生產中情境：設備運轉、有產量
                    break;
                case "idle":
                    // 閒置情境：設備停止
                    break;
                case "alarm":
                    // 警報情境：顯示警報狀態
                    break;
            }
        }
    }
}
```

### CoseiLocalizationBridge 實作

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosei.Localization;
using UiDocGen.Core.Abstractions;

namespace UiDocGen.Adapter.Cosei
{
    /// <summary>
    /// Cosei 語系橋接 - 整合 LanguageService
    /// </summary>
    public class CoseiLocalizationBridge : ILocalizationBridge
    {
        private readonly HashSet<string> _requestedKeys = new();
        private readonly Dictionary<string, HashSet<string>> _missingKeysByLanguage = new();

        public IEnumerable<string> SupportedLanguages => new[] { "zh-TW", "zh-CN", "en-US" };

        public async Task LoadLanguageAsync(string languageCode)
        {
            await Task.Run(() =>
            {
                try
                {
                    // 使用 Cosei 的 LanguageService
                    LanguageService.Instance.ChangeLanguage(languageCode);

                    // 初始化該語系的缺字追蹤
                    if (!_missingKeysByLanguage.ContainsKey(languageCode))
                    {
                        _missingKeysByLanguage[languageCode] = new HashSet<string>();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"警告: 載入語系 {languageCode} 失敗 - {ex.Message}");
                }
            });
        }

        public string ResolveString(string key, string? fallback = null)
        {
            _requestedKeys.Add(key);

            try
            {
                // 嘗試從 Application.Resources 解析
                if (Application.Current?.TryFindResource(key) is string value)
                {
                    return value;
                }

                // 記錄缺字
                var currentLang = LanguageService.Instance.CurrentLanguage;
                if (_missingKeysByLanguage.TryGetValue(currentLang, out var missingKeys))
                {
                    missingKeys.Add(key);
                }

                return fallback ?? key;
            }
            catch
            {
                return fallback ?? key;
            }
        }

        public IEnumerable<string> GetMissingKeys(string languageCode)
        {
            return _missingKeysByLanguage.TryGetValue(languageCode, out var keys) 
                ? keys.ToList() 
                : Enumerable.Empty<string>();
        }
    }
}
```

## 🔧 Adapter 最佳實踐

### 1. 錯誤處理

```csharp
public async Task ConfigureApplicationAsync(object app, IRunContext context)
{
    try
    {
        // 關鍵初始化
        await CriticalInitAsync();
    }
    catch (Exception ex)
    {
        // 記錄錯誤但不中斷
        Console.WriteLine($"錯誤: {ex.Message}");
        // 或寫入 context.Parameters["ErrorLog"]
    }

    try
    {
        // 選用初始化
        await OptionalInitAsync();
    }
    catch
    {
        // 靜默失敗
    }
}
```

### 2. 效能最佳化

```csharp
// ✓ 好：快取樣本資料
private readonly Dictionary<Type, object> _cache = new();

public object? ProvideSampleData(Type pageType, Type? dataContextType)
{
    if (dataContextType == null) return null;
    
    if (!_cache.TryGetValue(dataContextType, out var data))
    {
        data = CreateSampleData(dataContextType);
        _cache[dataContextType] = data;
    }
    
    return data;
}

// ✗ 壞：每次重建
public object? ProvideSampleData(Type pageType, Type? dataContextType)
{
    return CreateSampleData(dataContextType); // 浪費資源
}
```

### 3. 參數驗證

```csharp
public async Task ConfigureApplicationAsync(object app, IRunContext context)
{
    // 驗證參數
    if (!context.Parameters.TryGetValue("RequiredParam", out var value))
    {
        throw new ArgumentException("缺少必要參數: RequiredParam");
    }

    // 驗證型別
    if (!(app is Application application))
    {
        throw new ArgumentException("app 必須為 System.Windows.Application");
    }

    // 繼續初始化...
}
```

### 4. 資源清理

```csharp
public class MyAppAdapter : IAppAdapter, IDisposable
{
    private IDisposable? _subscription;

    public async Task ConfigureApplicationAsync(object app, IRunContext context)
    {
        _subscription = StartBackgroundService();
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }
}
```

## 📦 打包與分發

### 專案檔設定

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <PackageId>UiDocGen.Adapter.MyApp</PackageId>
    <Version>1.0.0</Version>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\UiDocGen.Core\UiDocGen.Core.csproj" />
    <ProjectReference Include="..\..\..\MyApp\MyApp.csproj" />
  </ItemGroup>
</Project>
```

### NuGet 打包

```powershell
dotnet pack -c Release
```

## 🧪 測試 Adapter

### 單元測試範例

```csharp
[TestClass]
public class MyAppAdapterTests
{
    [TestMethod]
    public async Task ConfigureApplication_ShouldLoadTheme()
    {
        // Arrange
        var adapter = new MyAppAdapter();
        var app = new Application();
        var context = new MockRunContext();

        // Act
        await adapter.ConfigureApplicationAsync(app, context);

        // Assert
        Assert.IsTrue(app.Resources.MergedDictionaries.Count > 0);
    }

    [TestMethod]
    public void ProvideSampleData_ShouldReturnViewModel()
    {
        // Arrange
        var adapter = new MyAppAdapter();

        // Act
        var result = adapter.ProvideSampleData(
            typeof(MainPage), 
            typeof(MainViewModel));

        // Assert
        Assert.IsInstanceOfType(result, typeof(MainViewModel));
    }
}
```

---

**建立日期**：2025-11-03  
**版本**：1.0.0
