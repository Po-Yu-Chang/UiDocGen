using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using UiDocGen.Core.Abstractions;

namespace UiDocGen.WpfHost.Rendering
{
    /// <summary>
    /// 視覺渲染服務 - WPF RenderTargetBitmap 實作
    /// </summary>
    public class VisualRenderService : IVisualRenderer
    {
        private Window? _hiddenWindow;

        public async Task<byte[]> RenderToImageAsync(object page, int? width, int? height, int dpi)
        {
            if (!(page is FrameworkElement element))
            {
                throw new ArgumentException("page 必須為 FrameworkElement", nameof(page));
            }

            byte[]? result = null;

            // 在 UI 執行緒執行
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    // 建立或重用隱藏視窗
                    EnsureHiddenWindow();

                    // 設定頁面尺寸
                    var renderWidth = width ?? 1600;
                    var renderHeight = height ?? 900;

                    // 將頁面放入視窗
                    if (_hiddenWindow!.Content is Frame frame)
                    {
                        frame.Content = element;
                    }
                    else
                    {
                        var newFrame = new Frame { Content = element };
                        _hiddenWindow.Content = newFrame;
                    }

                    // 強制布局
                    element.Measure(new Size(renderWidth, renderHeight));
                    element.Arrange(new Rect(0, 0, renderWidth, renderHeight));
                    element.UpdateLayout();

                    // 等待渲染完成
                    WaitForRenderComplete();

                    // 取得 DPI 縮放
                    var dpiScale = GetDpiScale(element, dpi);

                    // 計算像素尺寸
                    var pixelWidth = (int)(renderWidth * dpiScale.DpiScaleX);
                    var pixelHeight = (int)(renderHeight * dpiScale.DpiScaleY);

                    // 建立 RenderTargetBitmap
                    var renderBitmap = new RenderTargetBitmap(
                        pixelWidth,
                        pixelHeight,
                        dpi,
                        dpi,
                        PixelFormats.Pbgra32);

                    // 渲染
                    renderBitmap.Render(element);

                    // 編碼為 PNG
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                    using (var stream = new MemoryStream())
                    {
                        encoder.Save(stream);
                        result = stream.ToArray();
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"渲染頁面失敗: {ex.Message}", ex);
                }
                finally
                {
                    // 清理頁面內容
                    if (_hiddenWindow?.Content is Frame frame)
                    {
                        frame.Content = null;
                    }
                }
            }, DispatcherPriority.Render);

            return result ?? throw new InvalidOperationException("渲染結果為空");
        }

        public async Task WaitForQuiescenceAsync(int milliseconds = 500)
        {
            await Task.Run(() =>
            {
                // 等待 Dispatcher 處理完所有待處理事件
                Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                
                // 額外延遲
                System.Threading.Thread.Sleep(milliseconds);
                
                // 再次確保 Dispatcher 空閒
                Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
            });
        }

        private void EnsureHiddenWindow()
        {
            if (_hiddenWindow == null)
            {
                _hiddenWindow = new Window
                {
                    ShowInTaskbar = false,
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    Opacity = 0,
                    Left = -10000,
                    Top = -10000,
                    Width = 1600,
                    Height = 900
                };

                _hiddenWindow.Show();
                _hiddenWindow.Hide();
            }
        }

        private void WaitForRenderComplete()
        {
            // 等待兩輪 Render priority 確保布局完成
            Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
            Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
        }

        private DpiScale GetDpiScale(Visual visual, int targetDpi)
        {
            try
            {
                var source = PresentationSource.FromVisual(visual);
                if (source?.CompositionTarget != null)
                {
                    return new DpiScale(
                        source.CompositionTarget.TransformToDevice.M11,
                        source.CompositionTarget.TransformToDevice.M22);
                }
            }
            catch
            {
                // 如果無法取得，使用預設值
            }

            // 預設 DPI 縮放
            var scale = targetDpi / 96.0;
            return new DpiScale(scale, scale);
        }

        public void Dispose()
        {
            _hiddenWindow?.Close();
            _hiddenWindow = null;
        }
    }
}
