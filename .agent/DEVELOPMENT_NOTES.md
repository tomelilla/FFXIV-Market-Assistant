# 🛠️ 市場助手開發經驗與技術規範 (TW 7.x 專用)

> **最後更新日期**: 2026-03-18 (v1.0.0 正式版發佈後)
> **開發環境**: 台服 FFXIV 7.05 版本

本文件記錄了在開發「市場價格助手」過程中解決的關鍵技術問題，作為未來改版或維護時的優先檢查清單。

---

## 📡 1. 網路封包結構 (Market Listing Packet)

台服的市場封包結構與國際服或其他版本有顯著差異，這是導致「讀取偏移」與「行情錯誤」的最主要原因。

### **核心參數 (7.05 版本)**
*   **OpCode**: `0x00E9` / `0x00EB`
*   **Stride (條目間距)**: **`144 bytes`** (⚠️ **核心規則**：台服若誤用 152 會導致解析漂移)。
*   **Price Offset**: `+32 bytes`
*   **ItemID Offset**: `+44 bytes`
*   **HQ Flag Offset**: **`+134 bytes`** (⚠️ **7.05 突破性發現**：透過 Hex Dump 比對，確認 HQ 標誌已移至條目尾端)。

---

## 📦 2. 行情分頁累積機制 (Packet Accumulation)

*   **機制**: 實作了時間緩衝與 ID 驗證。
*   **邏輯**: 
    - 若新封包與上一封包 ItemID 相同且間隔 < 500ms，執行 `AddRange`。
    - 若 ID 不同或超時，執行 `Reset`。
    - 解析時強制校驗每一筆 Entry 的 ItemID，若漂移則立即中斷。

---

## ⌨️ 3. 智慧輸入與自動送出 (Auto-Type)

為了提升出貨效率，實作了「模擬按鍵」功能。

*   **目前方案**: 使用 `System.Windows.Forms.SendKeys.SendWait`。
*   **指令流程**: `Ctrl+A` -> `Backspace` -> `數字鍵值` -> `Enter`。
*   **現存問題 (待解決)**: 
    - 點擊 Overlay 時焦點會離開遊戲，導致按鍵送錯地方。
    - 目前嘗試過縮短延遲與 `ShowActivated=False`，但在部分機器上仍無反應。
    - **明日計畫**: 嘗試使用更底層的 `SendMessage` 或 `InputSimulator` 方案。

---

## 🎨 4. UI 與互動優化 (UI Enhancement)

*   **Overlay 佈局**:
    - **左側 (紅區/￥)**: 觸發「自動送出」，游標設為 `Hand`。
    - **右側 (白區/金額)**: 觸發「僅點擊複製」，游標設為 `Hand`。
    - **右上角 (拖拽柄 `⠿`)**: 專屬拖拽區域，游標設為 `SizeAll`，解決使用者不知道哪裡可以移動的問題。
*   **技術實現**: 
    - 使用 `Focusable="False"` 與 `ShowActivated="False"` 防止奪取遊戲焦點。

---

## ⚙️ 6. ACT 插件介面調整 (ACT UI & Persistence)

為了讓操作更直覺且符合使用者習慣，進行了以下重大調整：

*   **下拉選單化 (ComboBox Integration)**:
    - 將原本雜亂的 `RadioButton` 替換為 `ComboBox`，包含「目標品質」與「定價邏輯」。
    - 使用 `EnumDescriptionConverter` 確保列舉值顯示為友善的中文名稱。
*   **設定持久化 (Persistence)**:
    - 實作自動儲存功能，設定檔存放於 ACT 的 `AppData\Config\MarketAssistant.config`。
    - 下次啟動插件時會自動恢復「減價數額」、「定價邏輯」與「品質目標」。
*   **整合式幫助手冊**:
    - 移除介面底部的冗長說明文字，改為右上角的 `(?)` 按鈕。
    - 懸停於 `(?)` 會顯示簡單 Tip，點擊則彈出包含「品質過濾」、「定價策略」與「自動化細節」的完整對話框。

---

## 📊 8. 日誌系統增強 (Logging Evolution)

為方便使用者追蹤行情變化與排錯，對日誌系統進行了升級：

*   **日誌控制**: 新增「清除」與「複製」功能。
*   **檔案儲存 (File Persistence)**:
    - 支援將日誌同步寫入至本機檔案。
    - **每日檔案**: 檔案名稱採用 `MarketAssistant_YYYYMMDD.log` 格式，與遊戲日誌慣例一致。
    - **自定義目錄**: 使用者可自行指定儲存位置，預設路徑位於 ACT AppData 中。

---

## 🚨 9. 下次改版預警 (Roadmap)
...

