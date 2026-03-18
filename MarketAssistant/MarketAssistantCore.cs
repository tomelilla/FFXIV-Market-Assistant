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
            
            // 【強效版號注入】
            try {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var path = assembly.Location;
                if (string.IsNullOrEmpty(path)) path = new Uri(assembly.CodeBase).LocalPath;
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) {
                    viewModel.BuildTimestamp = File.GetLastWriteTime(path).ToString("MM/dd HH:mm:ss");
                }
            } catch { viewModel.BuildTimestamp = "GetPathErr"; }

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

                    if (price > 1 && price < 1500000000)
                    {
                        currentPacketPrices.Add(new MarketPriceInfo { Price = price, IsHQ = isHQ });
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

                    var finalData = accumulatedPrices.GroupBy(p => new { p.Price, p.IsHQ }).Select(g => g.First()).OrderBy(p => p.Price).ToList();
                    string itemName = GetItemName(currentItemID);

                    viewModel.Dispatcher.BeginInvoke(new Action(() => {
                        viewModel.MarketPrices = new System.Collections.ObjectModel.ObservableCollection<MarketPriceInfo>(finalData);
                        viewModel.CurrentItemName = $"{itemName} ({finalData.Count} 筆行情)";
                        viewModel.UpdateSuggestedPrice();
                        viewModel.IsOverlayVisible = true;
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
            if (logInfo.logLine.Contains("市場出售物品") || logInfo.logLine.Contains("結束了市場"))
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
