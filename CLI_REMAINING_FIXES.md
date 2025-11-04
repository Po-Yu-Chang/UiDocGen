# CLI 剩餘編譯錯誤修正清單

## 當前狀態
- ✅ UiDocGen.Core: 完全編譯成功 (netstandard2.0 + net6.0)
- ✅ UiDocGen.WpfHost: 完全編譯成功 (net462 + net48 + net6.0-windows + net8.0-windows)
- ⚠️ UiDocGen.Cli: 剩餘約 30 個錯誤 (僅影響 net462 目標)

## 已成功修正的問題 ✅
1. `ConfigLoader.cs`: 
   - File.ReadAllTextAsync → File.ReadAllText
   - JsonSerializerSettings.PropertyNamingPolicy 移除

2. `AuditReportGenerator.cs`:
   - config.Localization.Languages → config.Languages
   - config.AssemblyPath → config.TargetAssembly
   - config.Render.Width/Height → config.Render.Size.Width/Height
   - File.WriteAllTextAsync → File.WriteAllText
   - summary.TotalControls → summary.SuccessPages/FailedPages
   - summary.ElapsedTime → (summary.EndTime - summary.StartTime)

3. `DocGenOrchestrator.cs` (部分):
   - _pageFactory 改為可空類型 IPageFactory?
   - DiscoverPagesAsync 加上 context 參數
   - WaitForQuiescenceAsync 參數修正
   - RenderToImageAsync 參數順序修正

4. `Program.cs`:
   - config.AssemblyPath → config.TargetAssembly
   - config.Localization.Languages → config.Languages
   - config.Render.Width/Height → config.Render.Size.Width/Height
   - summary.TotalControls → success/failed pages
   - summary.ElapsedTime → calculated from EndTime-StartTime

## 剩餘需修正的問題 ❌

### 1. DocGenOrchestrator.cs (3 個錯誤)
```csharp
// 錯誤: 重複宣告 runContext
// 第 184 行
var runContext = CreateRunContext(); // 已在第 71 行宣告
// 修正: 移除重複宣告，重用已有變數

// 錯誤: ConfigureApplicationAsync 缺少 context 參數
// 第 268 行
await _adapter.ConfigureApplicationAsync(runContext);
// 修正: 加上第一個參數 (application object 或 null)

// 錯誤: ResourceDictionaryBridge 建構函式缺少 resourcePathTemplate
// 第 285 行
_localizationBridge = new ResourceDictionaryBridge();
// 修正: 
// Option A: 從 config.Localization.ResourceDictionaries 取得路徑範本
// Option B: ResourceDictionaryBridge 可能不需要參數（檢查實作）
```

### 2. Program.cs (2 個錯誤)
```csharp
// 錯誤: SetHandler 不支援 11 個參數
// 第 102 行
generateCommand.SetHandler(async (assembly, output, config, ...) => {...}, 
    assemblyOption, outputOption, configOption, ...); // 11 個參數
// 修正: System.CommandLine beta 版限制最多 8-10 個參數
// 解決方案:
//   - 合併某些參數 (如 width/height 合併為 size)
//   - 或使用 InvocationContext 手動解析

// 錯誤: string[].ToList() 缺少 using System.Linq
// 第 212 行
config.Languages = languages.ToList();
// 修正: 加上 using System.Linq; 或使用 new List<string>(languages)
```

### 3. MarkdownOutputGenerator.cs (約 20 個錯誤)

**結構性問題**: 這個檔案使用了完全不同的 DocumentResult 結構假設

```csharp
// 錯誤存取 (約 12 處):
result.PageId          → result.PageInfo.PageId
result.PageImagePath   → 需要自行處理圖片儲存
control.Content        → control.Info.Content
control.TypeName       → control.Info.TypeName
control.Description    → control.Info.Description
control.ControlId      → control.Info.ControlId
control.ImagePath      → 需要自行處理圖片儲存

// 配置錯誤:
_config.Localization.Languages → _config.Languages

// File API 錯誤 (2 處):
File.WriteAllTextAsync → File.WriteAllText

// 建議修正方式:
// 1. 重寫 GenerateIndexPageAsync 使用 result.PageInfo.*
// 2. 重寫 GeneratePageDocumentAsync:
//    - 儲存 result.HeroImage 到檔案
//    - 儲存 control.CroppedImage 到檔案
//    - 使用 result.PageInfo.* 和 control.Info.* 存取屬性
// 3. 移除 GetPageTitle/GetPageGroup 等輔助方法，直接從 PageInfo 取得
```

### 4. AuditReportGenerator.cs (1 個錯誤)
```csharp
// 警告: async 方法沒有 await
// 第 149 行
private async Task GeneratePageMappingAsync(...)
{
    // ... 同步程式碼 ...
    return Task.CompletedTask; // ← 這樣會警告
}
// 修正: 移除 async，改為 private Task GeneratePageMappingAsync(...)
```

## 建議修正順序

### Phase 1: 簡單修正 (10 分鐘)
1. DocGenOrchestrator.cs: 移除重複 runContext 宣告
2. DocGenOrchestrator.cs: ConfigureApplicationAsync 加參數
3. Program.cs: 加 using System.Linq
4. AuditReportGenerator.cs: 移除多餘 async

### Phase 2: ResourceDictionaryBridge 修正 (5 分鐘)
5. 檢查 ResourceDictionaryBridge 建構函式實際需求
6. 修正 CreateLocalizationBridge 方法

### Phase 3: MarkdownOutputGenerator 重構 (30-45 分鐘)
7. 重寫 GenerateIndexPageAsync
8. 重寫 GeneratePageDocumentAsync
9. 實作圖片儲存邏輯
10. 修正所有屬性存取

### Phase 4: SetHandler 參數問題 (15 分鐘)
11. Option A: 合併參數 (size 取代 width/height)
12. Option B: 使用較舊的 SetHandler 簽名
13. Option C: 手動從 InvocationContext 解析

## 預估完成時間
- 最少修正 (Phase 1-2): **15 分鐘** → CLI 可編譯但 MarkdownOutputGenerator 功能不完整
- 完整修正 (Phase 1-4): **60-75 分鐘** → 所有功能完整實作

## 替代方案：暫時繞過 MarkdownOutputGenerator

如果時間有限，可以：
1. 修正 Phase 1-2 的錯誤
2. 建立簡化的 MarkdownOutputGenerator stub (只寫入基本資訊)
3. 待 CLI 可編譯後，再逐步實作完整的 Markdown 輸出功能
4. 先專注在 Cosei Adapter 整合，稍後回來完善輸出格式

這樣可以在 **20 分鐘內讓整個專案編譯成功**，然後再逐步補完功能。

## 檔案清單
- ❌ `src/UiDocGen.Cli/Program.cs` - 2 個錯誤
- ❌ `src/UiDocGen.Cli/Services/DocGenOrchestrator.cs` - 3 個錯誤
- ❌ `src/UiDocGen.Cli/Services/MarkdownOutputGenerator.cs` - ~20 個錯誤
- ⚠️ `src/UiDocGen.Cli/Services/AuditReportGenerator.cs` - 1 個警告

## 進度追蹤
- 初始錯誤數: **191 個**
- 當前錯誤數: **~30 個**
- 錯誤減少: **84% ✅**
