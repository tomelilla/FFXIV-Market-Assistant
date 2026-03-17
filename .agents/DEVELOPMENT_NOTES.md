# 🛠️ 市場助手開發經驗與技術規範 (TW 7.x 專用)

> **最後更新日期**: 2026-03-17
> **開發環境**: 台服 FFXIV 7.05 版本

本文件記錄了在開發「市場價格助手」過程中解決的關鍵技術問題，作為未來改版或維護時的優先檢查清單。

---

## 📡 1. 網路封包結構 (Market Listing Packet)

台服的市場封包結構與國際服或其他版本有顯著差異，這是導致「讀取偏移」與「行情錯誤」的最主要原因。

### **核心參數 (7.05 版本)**
*   **OpCode**: `0x00E9`
*   **ACT Header Offset**: 通常為 `32` 或 `34` (取決於封包類型，建議檢查 `msg[18]` 或 `msg[20]`)。
*   **Stride (條目間距)**: **`144 bytes`** (⚠️ **極其重要**：國際服為 152 bytes，台服若誤用 152 會導致連續讀取時產生累積位移，讀到錯誤的數量或垃圾數據)。
*   **Price Offset (價格位址)**: `+32 bytes` (相對於條目起始位址)。
*   **ItemID Offset (物品 ID)**: `+44 bytes` (用於驗證目前條目是否正確指向目標物品)。
*   **HQ Flag Offset (品質標記)**: **`+51 bytes`** (⚠️ **避坑指南**：早期版本為 +48，7.05 版已移至 +51，設定錯誤會導致 HQ 判別完全失效)。

### **數據校驗建議**
*   在解析每一筆條目時，**必須**比對該位置的 `ItemID` 是否與起始 ItemID 一致。
*   若不一致，應立即停止解析（Break Loop），防止顯示錯誤的「虛假低價」（通常是誤讀到了隔壁條目的數量欄位）。

---

## 📦 2. 行情分頁累積機制 (Packet Accumulation)

FFXIV 的市場行情通常會被拆分為多個網路封包發送（例如 1~10 筆一個封包，11~20 筆一個封包）。

*   **問題**: 若僅解析當前封包，清單會不斷被後來的 10 筆覆蓋，導致使用者看不到最前面的「超低價」。
*   **解決方案**: 實作一個「時間+ID」緩衝區。
    *   紀錄 `lastItemID` 與 `lastPacketTime`。
    *   若新封包的 ID 相同且時間間隔小於 1-2 秒，則執行 `AddRange` (累積數據) 而非 `Clear`。
    *   透過 `Dispatcher.BeginInvoke` 更新 UI，確保資料合併正確。

---

## 👁️ 3. 智慧場景感知 (Overlay Logic)

為了達成良好的使用者體驗，Overlay 的顯示與隱藏應自動化。

*   **觸發點**: 收到 `0x00E9` 網路封包時，檢查 `MarketPrices.Count > 0` 即自動顯示。
*   **自動隱藏**: 訂閱 `ActGlobals.oFormActMain.OnLogLineRead`，監聽以下關鍵字：
    *   `市場出售物品` / `市場の出品`
    *   `結束了市場` / `出品を終了しました`
*   **手動強制模式**: 提供 `ForceShowOverlay` 屬性配合 CheckBox，讓使用者能單獨開啟 Overlay 以便「調整畫面位置」。

---

## 🎨 4. WPF 與 ACT (WinForms) 整合注意事項

*   **剪貼簿 (Clipboard)**: 必須在 **STA Thread** 執行。在插件環境下，應使用 `viewModel.Dispatcher.Invoke(() => Clipboard.SetText(price))` 確保穩定。
*   **佈局策略**: 
    *   使用 `UniformGrid` 管理 RadioButtons 以節省空間。
    *   利用 `Expander` 包裝行情清單與偵錯日誌，讓介面在非戰鬥期間保持緊湊。
    *   使用 `ComparisonConverter` 處理 Enum 與 RadioButton 的雙向綁定。

---

## 🚨 5. 下次改版預警 (Roadmap)

若未來 FFXIV 發生大改版（如 7.1 或 8.0）導致插件失效，優先檢查順序：
1.  **OpCode** 是否改變 (查閱 FFXIVOpcodes)。
2.  **Stride** 是否從 144 變回 152（或變成其他值）。
3.  **HQ Flag** 是否發生了 1-3 bytes 的微小偏移。

---
*Created by GeminiCLI (Antigravity)*
