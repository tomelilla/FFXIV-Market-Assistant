# FFXIV Market Assistant 開發紀錄

> **Author**: GeminiCLI
> **Last Updated**: 2026-03-17
> **Status**: 偵錯與封包捕捉階段 (Debug & Packet Capture)

---

## 🏗️ 專案架構 (Architecture)

本專案是一個 ACT (Advanced Combat Tracker) 插件，採用「跳板加載」模式以解決 DLL 依賴與加載順序問題。

### 1. 核心組件
- **`ACTPlugin.cs`**: 插件入口點。繼承 `IActPluginV1`，負責設定 `AssemblyResolve` 並使用反射 (Reflection) 加載核心邏輯，避免靜態引用導致的 `FileNotFoundException`。
- **`MarketAssistantCore.cs`**: 插件核心邏輯。負責與 `FFXIV_ACT_Plugin` 訂閱網路封包事件 (`NetworkReceived`)，並初始化 UI。
- **`NativeHelpers.cs` (重要)**: 包含從 `Lotlab.PluginCommon` 移植的核心 Helper。為了減少外部依賴並簡化佈署，將原本分散的 `ClassProxy`、`PropertyNotifier` 等邏輯併入此檔案。
- **`PluginControl.xaml`**: WPF 介面，使用 `ElementHost` 嵌入 WinForms。

### 2. 技術棧
- **Language**: C# 7.3+
- **Framework**: .NET Framework 4.8
- **UI**: WPF (MVVM Pattern)
- **Dependency**: `FFXIV_ACT_Plugin.dll` (解析核心)

---

## 🛠️ 最近更新 (Latest Changes)

### 2026-03-17 修正事項
- **Dispatcher 修正**: 
  - 修正了 `PluginControlViewModel` 在 `AddDebugLog` 時因 `Application.Current` 為空導致的 UI 更新失敗。
  - 現在在 `ViewModel` 構造函數中捕捉 `Dispatcher.CurrentDispatcher`，確保封包日誌能正確推送到 WPF 介面。
- **啟動診斷 (Diagnostic Logs)**:
  - 在 `InitPlugin` 階段新增多條診斷日誌，確認插件與 `FFXIV_ACT_Plugin` 的連動狀態。
- **反射安全性強化**:
  - 在 `NativeHelpers.cs` 中增加了屬性與事件獲取的 null 檢查，並提供明確的錯誤原因。

---

## 📡 封包偵測指引 (OpCode Identification)

目前的開發重點在於識別 **市場行情 (Market Board Prices)** 的 OpCode。
- **當前行為**: 插件會捕捉 **所有** 長度 > 32 bytes 的封包並顯示 OpCode 與 Hex。
- **尋找方法**: 
  1. 在遊戲中打開市場版。
  2. 點擊「查看行情」。
  3. 觀察插件 UI 中的「封包偵測日誌」，記下最頻繁出現或伴隨動作出現的 `Op: 0xXXXX`。
  4. 比對 `ffxiv-datamining` 或其他工具提供的 OpCode 進行解析。

---

## 🚀 後續開發計畫 (Next Steps)
1. [ ] **確定 OpCode**: 透過手動點擊市場行情，過濾出對應的市場數據 OpCode。
2. [ ] **封包解析器**: 針對確認的 OpCode，撰寫對應的封包結構解析邏輯 (Packet Struct Parsing)。
3. [ ] **介面最佳化**: 當抓取到價格後，將其顯示在「市場最低價格」列表，並自動計算壓價建議。

---

## 📦 佈署與自動化 (Deployment & Automation)
- **開發路徑**: `G:\FF14-repo\FFXIV-Market-Assistant`
- **佈署目標**: `G:\ACTv3\Plugins\MarketAssistant`
- **自動化腳本**: 根目錄下的 `build_and_deploy.ps1`
- **執行方式**: 在 PowerShell 中執行 `.\build_and_deploy.ps1` 即可完成建置與佈署。
- **AI 指令**: 以後你可以直接叫我 `/deploy` 來執行自動化流程。
