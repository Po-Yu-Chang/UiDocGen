using System;
using System.Collections.Generic;

namespace UiDocGen.Core.Models
{
    /// <summary>
    /// 頁面資訊模型
    /// </summary>
    public class PageInfo
    {
        /// <summary>
        /// 穩定的頁面識別碼 (用於跨語系對照)
        /// </summary>
        public string PageId { get; set; } = string.Empty;

        /// <summary>
        /// 頁面型別全名
        /// </summary>
        public string TypeFullName { get; set; } = string.Empty;

        /// <summary>
        /// 頁面型別
        /// </summary>
        public Type? Type { get; set; }

        /// <summary>
        /// 頁面標題
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 頁面描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 群組/章節
        /// </summary>
        public string? Group { get; set; }

        /// <summary>
        /// 排序順序
        /// </summary>
        public int Order { get; set; }

        /// <summary>
        /// 是否隱藏
        /// </summary>
        public bool Hide { get; set; }

        /// <summary>
        /// Slug (用於檔案名稱與 URL)
        /// </summary>
        public string Slug { get; set; } = string.Empty;

        /// <summary>
        /// XAML 檔案路徑 (如果有)
        /// </summary>
        public string? XamlPath { get; set; }

        /// <summary>
        /// 自訂  Metadata
        /// </summary>
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    /// <summary>
    /// 控制項資訊模型
    /// </summary>
    public class ControlInfo
    {
        /// <summary>
        /// 控制項識別碼
        /// </summary>
        public string ControlId { get; set; } = string.Empty;

        /// <summary>
        /// 控制項名稱
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 控制項型別
        /// </summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>
        /// 顯示內容 (Content/Text)
        /// </summary>
        public string? Content { get; set; }

        /// <summary>
        /// 工具提示
        /// </summary>
        public string? ToolTip { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 指令名稱
        /// </summary>
        public string? CommandName { get; set; }

        /// <summary>
        /// AutomationId
        /// </summary>
        public string? AutomationId { get; set; }

        /// <summary>
        /// 排序順序
        /// </summary>
        public int Order { get; set; }

        /// <summary>
        /// 是否隱藏
        /// </summary>
        public bool Hide { get; set; }

        /// <summary>
        /// 是否需要標注
        /// </summary>
        public bool ShowCallout { get; set; }

        /// <summary>
        /// 位置 (用於裁圖)
        /// </summary>
        public ControlBounds? Bounds { get; set; }

        /// <summary>
        /// 裁圖邊界
        /// </summary>
        public int CropMargin { get; set; } = 8;
    }

    /// <summary>
    /// 控制項邊界
    /// </summary>
    public class ControlBounds
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }

    /// <summary>
    /// 文件產生結果
    /// </summary>
    public class DocumentResult
    {
        /// <summary>
        /// 語系代碼
        /// </summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>
        /// 頁面資訊
        /// </summary>
        public PageInfo PageInfo { get; set; } = new();

        /// <summary>
        /// 主圖 (PNG bytes)
        /// </summary>
        public byte[]? HeroImage { get; set; }

        /// <summary>
        /// 帶標注的主圖
        /// </summary>
        public byte[]? HeroImageWithCallouts { get; set; }

        /// <summary>
        /// 控制項清單
        /// </summary>
        public List<ControlResult> Controls { get; set; } = new();

        /// <summary>
        /// 缺失的資源鍵
        /// </summary>
        public List<string> MissingKeys { get; set; } = new();

        /// <summary>
        /// 錯誤訊息
        /// </summary>
        public string? Error { get; set; }

        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success => Error == null;
    }

    /// <summary>
    /// 控制項結果
    /// </summary>
    public class ControlResult
    {
        /// <summary>
        /// 控制項資訊
        /// </summary>
        public ControlInfo Info { get; set; } = new();

        /// <summary>
        /// 裁圖 (PNG bytes)
        /// </summary>
        public byte[]? CroppedImage { get; set; }
    }

    /// <summary>
    /// 執行摘要
    /// </summary>
    public class ExecutionSummary
    {
        /// <summary>
        /// 開始時間
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// 結束時間
        /// </summary>
        public DateTime EndTime { get; set; }

        /// <summary>
        /// 總頁面數
        /// </summary>
        public int TotalPages { get; set; }

        /// <summary>
        /// 成功頁面數
        /// </summary>
        public int SuccessPages { get; set; }

        /// <summary>
        /// 失敗頁面數
        /// </summary>
        public int FailedPages { get; set; }

        /// <summary>
        /// 語系清單
        /// </summary>
        public List<string> Languages { get; set; } = new();

        /// <summary>
        /// 錯誤清單
        /// </summary>
        public List<string> Errors { get; set; } = new();
    }
}
