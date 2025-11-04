using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UiDocGen.Core.Abstractions;
using UiDocGen.Core.Models;

namespace UiDocGen.WpfHost.Extraction
{
    /// <summary>
    /// 控制項抽取服務 - 從視覺樹抽取控制項 Metadata
    /// </summary>
    public class ControlExtractorService : IControlExtractor
    {
        public async Task<IEnumerable<ControlInfo>> ExtractControlsAsync(object page, IRunContext context)
        {
            if (!(page is FrameworkElement element))
            {
                throw new ArgumentException("page 必須為 FrameworkElement", nameof(page));
            }

            var controls = new List<ControlInfo>();

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                // 遞迴走訪視覺樹
                TraverseVisualTree(element, controls);
            });

            // 排序：Order → 視覺順序
            return controls
                .Where(c => !c.Hide)
                .OrderBy(c => c.Order)
                .ThenBy(c => c.Bounds?.Y ?? 0)
                .ThenBy(c => c.Bounds?.X ?? 0)
                .ToList();
        }

        public async Task<byte[]> CropControlAsync(object page, object control, int margin = 8)
        {
            if (!(page is FrameworkElement pageElement))
            {
                throw new ArgumentException("page 必須為 FrameworkElement", nameof(page));
            }

            if (!(control is FrameworkElement controlElement))
            {
                throw new ArgumentException("control 必須為 FrameworkElement", nameof(control));
            }

            byte[]? result = null;

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    // 取得控制項相對於頁面的位置
                    var transform = controlElement.TransformToAncestor(pageElement);
                    var position = transform.Transform(new Point(0, 0));

                    // 計算裁切區域（加入邊界）
                    var cropX = Math.Max(0, position.X - margin);
                    var cropY = Math.Max(0, position.Y - margin);
                    var cropWidth = controlElement.ActualWidth + margin * 2;
                    var cropHeight = controlElement.ActualHeight + margin * 2;

                    // 渲染控制項
                    var renderBitmap = new RenderTargetBitmap(
                        (int)cropWidth,
                        (int)cropHeight,
                        96,
                        96,
                        PixelFormats.Pbgra32);

                    // 建立視覺容器
                    var drawingVisual = new DrawingVisual();
                    using (var context = drawingVisual.RenderOpen())
                    {
                        var visualBrush = new VisualBrush(controlElement)
                        {
                            Stretch = Stretch.None,
                            AlignmentX = AlignmentX.Left,
                            AlignmentY = AlignmentY.Top
                        };

                        context.DrawRectangle(
                            visualBrush,
                            null,
                            new Rect(margin, margin, controlElement.ActualWidth, controlElement.ActualHeight));
                    }

                    renderBitmap.Render(drawingVisual);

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
                    throw new InvalidOperationException($"裁切控制項失敗: {ex.Message}", ex);
                }
            });

            return result ?? Array.Empty<byte>();
        }

        private void TraverseVisualTree(DependencyObject parent, List<ControlInfo> controls)
        {
            if (parent == null) return;

            // 檢查當前元素
            if (IsInteractiveControl(parent))
            {
                var controlInfo = ExtractControlInfo(parent);
                if (controlInfo != null)
                {
                    controls.Add(controlInfo);
                }
            }

            // 遞迴子元素
            var childCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                TraverseVisualTree(child, controls);
            }
        }

        private bool IsInteractiveControl(DependencyObject element)
        {
            return element is Button
                || element is ToggleButton
                || element is MenuItem
                || element is Hyperlink
                || element is TabItem
                || element is ListBoxItem
                || element is ComboBoxItem
                || element is ICommandSource;
        }

        private ControlInfo? ExtractControlInfo(DependencyObject element)
        {
            if (!(element is FrameworkElement fe))
            {
                return null;
            }

            var controlInfo = new ControlInfo
            {
                TypeName = element.GetType().Name,
                Name = fe.Name ?? string.Empty,
                ControlId = fe.Name ?? Guid.NewGuid().ToString("N").Substring(0, 8)
            };

            // 讀取 Content
            if (element is ContentControl cc && cc.Content is string content)
            {
                controlInfo.Content = content;
            }
            else if (element is HeaderedContentControl hcc && hcc.Header is string header)
            {
                controlInfo.Content = header;
            }

            // 讀取 ToolTip
            if (fe.ToolTip is string tooltip)
            {
                controlInfo.ToolTip = tooltip;
            }

            // 讀取 Command
            if (element is ICommandSource commandSource && commandSource.Command != null)
            {
                var command = commandSource.Command;
                controlInfo.CommandName = command.GetType().Name;

                // 如果是 RoutedUICommand，取得 Text
                if (command is RoutedUICommand routedCommand)
                {
                    controlInfo.CommandName = routedCommand.Text ?? routedCommand.Name;
                }
            }

            // 讀取 AutomationProperties
            controlInfo.AutomationId = AutomationProperties.GetAutomationId(fe);
            
            var automationName = AutomationProperties.GetName(fe);
            if (!string.IsNullOrEmpty(automationName))
            {
                controlInfo.Name = automationName;
            }

            // 計算邊界
            controlInfo.Bounds = new ControlBounds
            {
                X = 0,
                Y = 0,
                Width = fe.ActualWidth,
                Height = fe.ActualHeight
            };

            // 如果沒有有意義的內容，嘗試使用名稱
            if (string.IsNullOrEmpty(controlInfo.Content))
            {
                controlInfo.Content = controlInfo.Name;
            }

            return controlInfo;
        }
    }
}
