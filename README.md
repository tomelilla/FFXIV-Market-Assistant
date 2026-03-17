# FFXIV Market Assistant (TW Stable) 🚀

針對《最終幻想 14》台灣伺服器（2026 年 7.05 版本）優化的市場智慧助手插件。透過解析網路封包，幫助玩家以極高效率進行市場出貨壓價。

[![Version](https://img.shields.io/badge/Version-1.0.0-blue.svg)](#)
[![Platform](https://img.shields.io/badge/Platform-ACT-orange.svg)](#)
[![FFXIV](https://img.shields.io/badge/FFXIV-TW--7.05-red.svg)](#)

## ✨ 核心特色

- **智慧封包解析**：專為台服 7.x 調整的 Stride (144 bytes) 與 HQ 標誌位址 (+134)。
- **全量行情捕捉**：打破 10 筆行情限制，自動合併分頁封包，掌握完整的市場脈動。
- **品質導向定價**：支援「僅限 HQ」模式，自動過濾 NQ 賣家，讓您的精緻成品永遠保持最低價。
- **取零殺價策略**：支援「千位取零」等三種智慧位數轉換，將 14,999 轉為 14,000，心理戰優勢拉滿。
- **自動化隱藏**：智慧監聽遊戲日誌，當您關閉市場窗口時，Overlay 會自發性隱藏，不擋視線。
- **STA 支援**：完美解決剪貼簿操作的穩定性問題。

## 🛠️ 安裝說明

1. 下載 `MarketAssistant.dll`。
2. 在 ACT (Advanced Combat Tracker) 的 `Plugins` 頁籤中載入。
3. 啟動後，在插件介面勾選「調整位置」來擺放您的 Overlay。

## ⚙️ 技術規範 (開發者參考)

如果您需要自行維護或針對改版進行更新，請參考：
- **Stride**: 144 bytes
- **Price Offset**: +32
- **ItemID Offset**: +44
- **HQ Flag Offset**: +134 (台服 7.05 特有)
- 更多細節請見 [DEVELOPMENT_NOTES.md](.agents/DEVELOPMENT_NOTES.md)。

## 🤝 貢獻者

- **GeminiCLI (Antigravity)** - *Lead Developer*

---
*本項目僅供技術交流使用，請遵守遊戲營運商之相關規範。*
