using Advanced_Combat_Tracker;
using MarketAssistant.Internal;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Linq;
using System.Collections.Generic;
using System;
using System.IO;

namespace MarketAssistant
{
    public class MarketAssistantCore
    {
        ACTPluginProxy ffxiv { get; set; } = null;
        PluginControlViewModel viewModel { get; set; } = null;
        OverlayWindow overlayWin { get; set; } = null;

        private uint lastItemID = 0;
        private DateTime lastPacketTime = DateTime.MinValue;
        private List<MarketPriceInfo> accumulatedPrices = new List<MarketPriceInfo>();
        private bool isRetainerMode = false;

        public void InitPlugin(TabPage pluginScreenSpace, Label pluginStatusText)
        {
            var plugins = ActGlobals.oFormActMain.ActPlugins;
            foreach (var item in plugins)
            {
                if (ACTPluginProxy.IsFFXIVPlugin(item.pluginObj))
                {
                    ffxiv = new ACTPluginProxy(item.pluginObj);
                    break;
                }
            }
            if (ffxiv == null || !ffxiv.PluginStarted) return;

            viewModel = new PluginControlViewModel();
            
            // 使用編譯時注入的 BuildInfo.Timestamp
            viewModel.BuildTimestamp = BuildInfo.Timestamp;


            var host = new ElementHost() { Dock = DockStyle.Fill, Child = new PluginControl() { DataContext = viewModel } };
            pluginScreenSpace.Controls.Add(host);

            viewModel.Dispatcher.BeginInvoke(new Action(() => {
                overlayWin = new OverlayWindow { DataContext = viewModel };
                overlayWin.Show();
            }));

            ffxiv.DataSubscription.NetworkReceived += onNetworkReceived;
            ActGlobals.oFormActMain.OnLogLineRead += OnLogLineRead;
        }

        private void onNetworkReceived(string connection, long epoch, byte[] msg)
        {
            if (msg == null || msg.Length < 100) return;
            ushort op = BitConverter.ToUInt16(msg, 18);
            if (op == 0x00E9 || op == 0x00EB) ParseMarketListing(msg, op);
        }

        private void ParseMarketListing(byte[] data, ushort opCode)
        {
            try
            {
                int actHeaderOffset = (BitConverter.ToUInt16(data, 20) == opCode) ? 34 : 32;
                int entrySize = 144;      
                int priceRelOffset = 32; 
                int itemRelOffset = 44;
                int nameRelOffset = 64;   // Retainer name starts here
                int hqRelOffset = 134;

                uint currentItemID = BitConverter.ToUInt32(data, actHeaderOffset + itemRelOffset);
                var currentPacketPrices = new List<MarketPriceInfo>();

                for (int i = 0; i < 50; i++)
                {
                    int baseIdx = actHeaderOffset + (i * entrySize);
                    if (baseIdx + entrySize > data.Length) break;
                    
                    uint entryItemID = BitConverter.ToUInt32(data, baseIdx + itemRelOffset);
                    if (i > 0 && entryItemID != currentItemID) break;

                    uint price = BitConverter.ToUInt32(data, baseIdx + priceRelOffset);
                    bool isHQ = (data[baseIdx + hqRelOffset] == 0x01);
                    
                    // Parse Retainer Name
                    string name = "";
                    try {
                        name = System.Text.Encoding.UTF8.GetString(data, baseIdx + nameRelOffset, 32).Split('\0')[0];
                    } catch { }

                    if (price > 1 && price < 1500000000)
                    {
                        currentPacketPrices.Add(new MarketPriceInfo { Price = price, IsHQ = isHQ, RetainerName = name });
                    }
                    else if (i > 0) break;
                }

                if (currentPacketPrices.Count > 0)
                {
                    if (currentItemID != lastItemID) accumulatedPrices = currentPacketPrices;
                    else {
                        if (DateTime.Now - lastPacketTime > TimeSpan.FromMilliseconds(500))
                            accumulatedPrices.AddRange(currentPacketPrices);
                    }

                    lastItemID = currentItemID;
                    lastPacketTime = DateTime.Now;

                    var finalData = accumulatedPrices.GroupBy(p => new { p.Price, p.IsHQ, p.RetainerName }).Select(g => g.First()).OrderBy(p => p.Price).ToList();
                    string itemName = GetItemName(currentItemID);

                    viewModel.Dispatcher.BeginInvoke(new Action(() => {
                        viewModel.MarketPrices = new System.Collections.ObjectModel.ObservableCollection<MarketPriceInfo>(finalData);
                        viewModel.CurrentItemName = $"{itemName} ({finalData.Count} 筆行情)";
                        viewModel.UpdateSuggestedPrice();
                        if (isRetainerMode) viewModel.IsOverlayVisible = true;
                    }));
                }
            }
            catch (Exception) { }
        }

        private string GetItemName(uint id)
        {
            if (id == 5334) return "竹材";
            if (id == 19934) return "檉木原木";
            if (id == 42942) return "舊日王國繁敵指環";
            if (id == 5365) return "真獅鷲精準馬褲";
            return $"物品 ID: {id}";
        }

        private void OnLogLineRead(bool isImport, LogLineEventArgs logInfo)
        {
            string line = logInfo.logLine;

            // 進入僱員互動或是進入出售視窗則啟用模式
            if (line.Contains("與") && line.Contains("開始了交涉"))
            {
                isRetainerMode = true;
                // 解析僱員名稱：例如 "與 曉月 開始了交涉。" -> "曉月"
                try {
                    int start = line.IndexOf("與") + 1;
                    int end = line.IndexOf("開始了交涉");
                    if (start >= 0 && end > start) {
                        string name = line.Substring(start, end - start).Trim();
                        if (viewModel != null) viewModel.UserRetainerName = name;
                    }
                } catch { }
            }
            else if (line.Contains("市場出售物品"))
            {
                isRetainerMode = true;
            }

            // 離開僱員互動或是關閉市場視窗則解除模式
            if (line.Contains("結束了對") && line.Contains("指示") || line.Contains("結束了市場") || 
                line.Contains("離開了市場") || line.Contains("取消了呼喚僱員"))
            {
                isRetainerMode = false;
            }

            // 原有的清除邏輯：當進入出售視窗或是結束市場時，重置資料
            if (line.Contains("市場出售物品") || line.Contains("結束了市場"))
            {
                if (viewModel != null) {
                    viewModel.Dispatcher.BeginInvoke(new Action(() => {
                        if (!viewModel.ForceShowOverlay) viewModel.IsOverlayVisible = false;
                        viewModel.MarketPrices.Clear();
                        lastItemID = 0;
                    }));
                }
            }
        }

        public void DeInitPlugin() 
        { 
            if (ffxiv != null) ffxiv.DataSubscription.NetworkReceived -= onNetworkReceived; 
            ActGlobals.oFormActMain.OnLogLineRead -= OnLogLineRead;
            if (overlayWin != null) overlayWin.Dispatcher.Invoke(() => overlayWin.Close());
        }
    }
}
