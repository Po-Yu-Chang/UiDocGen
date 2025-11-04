using System;

namespace UiDocGen.Core.Annotations
{
    /// <summary>
    /// 標記頁面包含於文件產生
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class UiDocGenIncludeAttribute : Attribute
    {
    }

    /// <summary>
    /// 標記頁面或控制項排除於文件產生
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public class UiDocGenIgnoreAttribute : Attribute
    {
    }

    /// <summary>
    /// 設定頁面標題
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class UiDocGenTitleAttribute : Attribute
    {
        public string Title { get; }

        public UiDocGenTitleAttribute(string title)
        {
            Title = title;
        }
    }

    /// <summary>
    /// 設定頁面描述
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class UiDocGenDescriptionAttribute : Attribute
    {
        public string Description { get; }

        public UiDocGenDescriptionAttribute(string description)
        {
            Description = description;
        }
    }

    /// <summary>
    /// 設定排序順序
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = false)]
    public class UiDocGenOrderAttribute : Attribute
    {
        public int Order { get; }

        public UiDocGenOrderAttribute(int order)
        {
            Order = order;
        }
    }

    /// <summary>
    /// 設定群組/章節
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class UiDocGenSectionAttribute : Attribute
    {
        public string Section { get; }

        public UiDocGenSectionAttribute(string section)
        {
            Section = section;
        }
    }

    /// <summary>
    /// 設定頁面 ID (跨語系穩定識別)
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class UiDocGenPageIdAttribute : Attribute
    {
        public string PageId { get; }

        public UiDocGenPageIdAttribute(string pageId)
        {
            PageId = pageId;
        }
    }

    /// <summary>
    /// 指定樣本資料提供者
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class UiDocGenSampleDataAttribute : Attribute
    {
        public Type ProviderType { get; }

        public UiDocGenSampleDataAttribute(Type providerType)
        {
            ProviderType = providerType;
        }
    }

    /// <summary>
    /// 設定關鍵字 (用於搜尋與分類)
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class UiDocGenKeywordAttribute : Attribute
    {
        public string Keyword { get; }

        public UiDocGenKeywordAttribute(string keyword)
        {
            Keyword = keyword;
        }
    }
}
