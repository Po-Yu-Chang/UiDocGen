using System;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using UiDocGen.Core.Abstractions;
using UiDocGen.Core.Models;

namespace UiDocGen.WpfHost.Factory
{
    /// <summary>
    /// 預設頁面工廠 - 使用 Activator.CreateInstance
    /// </summary>
    public class DefaultPageFactory : IPageFactory
    {
        private readonly IAppAdapter? _adapter;

        public DefaultPageFactory(IAppAdapter? adapter = null)
        {
            _adapter = adapter;
        }

        public async Task<object> CreatePageAsync(PageInfo pageInfo, IRunContext context)
        {
            return await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    // 嘗試從 Adapter 建立（支援 IoC）
                    if (_adapter != null)
                    {
                        var serviceProvider = _adapter.CreateServiceProvider();
                        if (serviceProvider != null)
                        {
                            // 嘗試從 DI 容器解析
                            var instance = serviceProvider.GetService(pageInfo.Type);
                            if (instance != null)
                            {
                                return instance;
                            }
                        }
                    }

                    // 預設：使用無參數建構子
                    var page = Activator.CreateInstance(pageInfo.Type);
                    if (page == null)
                    {
                        throw new InvalidOperationException($"無法建立頁面實例: {pageInfo.TypeFullName}");
                    }

                    // 如果有 Adapter，嘗試注入範例資料
                    if (_adapter != null && page is FrameworkElement element)
                    {
                        // 嘗試取得 DataContext 類型
                        Type? dataContextType = null;
                        var dataContextAttr = pageInfo.Type.GetCustomAttribute<UiDocGen.Core.Annotations.UiDocGenSampleDataAttribute>();
                        if (dataContextAttr != null)
                        {
                            dataContextType = dataContextAttr.ProviderType;
                        }

                        var sampleData = _adapter.ProvideSampleData(pageInfo.Type, dataContextType);
                        if (sampleData != null)
                        {
                            element.DataContext = sampleData;
                        }
                    }

                    return page;
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"建立頁面失敗 ({pageInfo.TypeFullName}): {ex.Message}", ex);
                }
            });
        }

        public Task InitializePageAsync(object page, PageInfo pageInfo, IRunContext context)
        {
            // 預設實作：CreatePageAsync 已處理初始化
            return Task.CompletedTask;
        }

        public Task DestroyPageAsync(object page)
        {
            return Application.Current.Dispatcher.InvokeAsync(() =>
            {
                // 清理 DataContext
                if (page is FrameworkElement element)
                {
                    element.DataContext = null;
                }

                // 如果實作 IDisposable，呼叫 Dispose
                if (page is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }).Task;
        }
    }
}
