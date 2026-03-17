---
description: Build and deploy the MarketAssistant ACT plugin
---

// turbo-all

1. 如果有指定新版本號，請更新 `VERSION` 文件與 `MarketAssistant.csproj`。
2. 執行建置與部署腳本：
   `powershell -ExecutionPolicy Bypass -File g:\FF14-repo\FFXIV-Market-Assistant\build_and_deploy.ps1`
3. 更新 `README.md` 中的版本標記（若版本有變動）。
4. 執行 Git Commit 與 Tag（若版本有變動）。
