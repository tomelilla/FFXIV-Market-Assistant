using MarketAssistant.Internal;
using System.Collections.ObjectModel;
using System.Windows;
using System.Linq;
using System.Windows.Input;
using System;

namespace MarketAssistant
{
    public class MarketPriceInfo
    {
        public long Price { get; set; }
        public bool IsHQ { get; set; }
        public string RetainerName { get; set; } = "";
        
        public string DisplayPrice => Price > 0 ? Price.ToString("N0") : "";
        public string QualityMarker => (Price > 0 && IsHQ) ? "⭐" : "";
        public Visibility HQVisibility => (Price > 0 && IsHQ) ? Visibility.Visible : Visibility.Collapsed;
    }

    public enum PricingStrategy { Exact, Match, Round10, Round100, Round1000 }
    public enum QualityTarget { All, HQOnly, NQOnly, Auto }

    public class PluginControlViewModel : PropertyNotifier
    {
        private string configPath = System.IO.Path.Combine(Advanced_Combat_Tracker.ActGlobals.oFormActMain.AppDataFolder.FullName, "Config", "MarketAssistant.config");
        public System.Windows.Threading.Dispatcher Dispatcher { get; }
        private System.Windows.Threading.DispatcherTimer _copySuccessTimer;

        private string _currentItemName = "等待掃描行情...";
        public string CurrentItemName { get => _currentItemName; set { _currentItemName = value; OnPropertyChanged(); } }

        private string _buildTimestamp = BuildInfo.Timestamp;
        public string BuildTimestamp { get => _buildTimestamp; set { _buildTimestamp = value; OnPropertyChanged(); } }

        private ObservableCollection<MarketPriceInfo> _marketPrices = new ObservableCollection<MarketPriceInfo>(Enumerable.Range(0, 10).Select(_ => new MarketPriceInfo()));
        public ObservableCollection<MarketPriceInfo> MarketPrices 
        { 
            get => _marketPrices; 
            set 
            { 
                var list = value.ToList();
                while (list.Count < 10) list.Add(new MarketPriceInfo());
                _marketPrices = new ObservableCollection<MarketPriceInfo>(list);
                UpdateSuggestedPrice(); 
                OnPropertyChanged(); 
            } 
        }

        private string _suggestedPrice = "---";
        public string SuggestedPrice { get => _suggestedPrice; set { _suggestedPrice = value; OnPropertyChanged(); } }

        private int _undercutAmount = 1;
        public int UndercutAmount { get => _undercutAmount; set { _undercutAmount = value; UpdateSuggestedPrice(); SaveSettings(); OnPropertyChanged(); } }

        private PricingStrategy _strategy = PricingStrategy.Exact;
        public PricingStrategy Strategy { get => _strategy; set { _strategy = value; UpdateSuggestedPrice(); SaveSettings(); OnPropertyChanged(); } }

        private QualityTarget _targetQuality = QualityTarget.All;
        public QualityTarget TargetQuality { get => _targetQuality; set { _targetQuality = value; UpdateSuggestedPrice(); SaveSettings(); OnPropertyChanged(); } }

        private bool _isOverlayVisible = false;
        public bool IsOverlayVisible { get => _isOverlayVisible; set { _isOverlayVisible = value; OnPropertyChanged(); OnPropertyChanged(nameof(OverlayShowStatus)); } }

        private bool _isCopySuccessVisible = false;
        public bool IsCopySuccessVisible { get => _isCopySuccessVisible; set { _isCopySuccessVisible = value; OnPropertyChanged(); } }

        private bool _autoCopyOnUpdate = false;
        public bool AutoCopyOnUpdate { get => _autoCopyOnUpdate; set { _autoCopyOnUpdate = value; SaveSettings(); OnPropertyChanged(); } }

        private bool _isFileLoggingEnabled = false;
        public bool IsFileLoggingEnabled { get => _isFileLoggingEnabled; set { _isFileLoggingEnabled = value; SaveSettings(); OnPropertyChanged(); } }

        private string _logDirectory = System.IO.Path.Combine(Advanced_Combat_Tracker.ActGlobals.oFormActMain.AppDataFolder.FullName, "Logs", "MarketAssistant");
        public string LogDirectory { get => _logDirectory; set { _logDirectory = value; SaveSettings(); OnPropertyChanged(); } }

        private string _userRetainerName = "";
        public string UserRetainerName { get => _userRetainerName; set { _userRetainerName = value; OnPropertyChanged(); } }

        public ObservableCollection<string> DebugLogs { get; } = new ObservableCollection<string>();

        public ICommand CopySuggestedPriceCommand { get; }
        public ICommand SetQualityCommand { get; }
        public DelegateCommand ShowHelpCommand { get; }
        public ICommand ClearLogsCommand { get; }
        public ICommand CopyLogsCommand { get; }
        public ICommand BrowseLogDirectoryCommand { get; }

        public Array AllStrategies => Enum.GetValues(typeof(PricingStrategy));
        public Array AllQualities => Enum.GetValues(typeof(QualityTarget));

        public PluginControlViewModel()
        {
            Dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            LoadSettings();

            // 初始化複製成功計時器
            _copySuccessTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            _copySuccessTimer.Tick += (s, e) => {
                IsCopySuccessVisible = false;
                _copySuccessTimer.Stop();
            };

            CopySuggestedPriceCommand = new DelegateCommand((_) => {
                if (SuggestedPrice != "---") {
                    string priceToCopy = SuggestedPrice.Replace(",", "").Trim();
                    try { 
                        // 重置狀態與計時器
                        _copySuccessTimer?.Stop();

                        // 使用非同步方式寫入剪貼簿，避免潛在的 COM 延遲阻塞 UI
                        Dispatcher.BeginInvoke(new Action(() => {
                            try {
                                System.Windows.Clipboard.SetText(priceToCopy);
                                IsCopySuccessVisible = true;
                                _copySuccessTimer?.Start();
                                AddDebugLog($"已複製價格: {priceToCopy}"); 
                            } catch (Exception ex) {
                                AddDebugLog($"剪貼簿訪問錯誤 (可能被鎖定): {ex.Message}");
                            }
                        }));
                    } catch (Exception ex) { 
                        AddDebugLog($"複製作業異常: {ex.Message}"); 
                    }
                }
            });

            SetQualityCommand = new DelegateCommand(param => {
                if (param is QualityTarget quality) {
                    TargetQuality = quality;
                    AddDebugLog($"[Overlay] 切換品質目標至: {quality}");
                } else if (param is string str && Enum.TryParse(str, out QualityTarget q)) {
                    TargetQuality = q;
                    AddDebugLog($"[Overlay] 切換品質目標至: {q}");
                }
            });

            ClearLogsCommand = new DelegateCommand(_ => {
                DebugLogs.Clear();
                AddDebugLog("日誌已清除");
            });

            CopyLogsCommand = new DelegateCommand(_ => {
                if (DebugLogs.Count > 0) {
                    string allLogs = string.Join(Environment.NewLine, DebugLogs);
                    System.Windows.Clipboard.SetText(allLogs);
                    AddDebugLog("已複製所有日誌到剪貼簿");
                }
            });

            BrowseLogDirectoryCommand = new DelegateCommand(_ => {
                using (var dialog = new System.Windows.Forms.FolderBrowserDialog()) {
                    dialog.SelectedPath = LogDirectory;
                    if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) {
                        LogDirectory = dialog.SelectedPath;
                    }
                }
            });

            ShowHelpCommand = new DelegateCommand(_ => ShowHelpDialog());
        }

        private bool isLoading = false;
        private void SaveSettings()
        {
            if (isLoading) return;
            try {
                string dir = System.IO.Path.GetDirectoryName(configPath);
                if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                string content = $"{UndercutAmount}|{(int)Strategy}|{(int)TargetQuality}|{IsFileLoggingEnabled}|{LogDirectory}|{AutoCopyOnUpdate}";
                System.IO.File.WriteAllText(configPath, content);
            } catch { }
        }

        private void LoadSettings()
        {
            if (!System.IO.File.Exists(configPath)) return;
            try {
                isLoading = true;
                string content = System.IO.File.ReadAllText(configPath);
                string[] parts = content.Split('|');
                if (parts.Length >= 3) {
                    if (int.TryParse(parts[0], out int u)) UndercutAmount = u;
                    if (int.TryParse(parts[1], out int s)) Strategy = (PricingStrategy)s;
                    if (int.TryParse(parts[2], out int q)) TargetQuality = (QualityTarget)q;
                }
                if (parts.Length >= 5) {
                    if (bool.TryParse(parts[3], out bool f)) IsFileLoggingEnabled = f;
                    LogDirectory = parts[4];
                }
                if (parts.Length >= 6) {
                    if (bool.TryParse(parts[5], out bool ac)) AutoCopyOnUpdate = ac;
                }
            } catch { }
            finally { isLoading = false; }
        }

        public void ShowHelpDialog()
        {
            string helpText = "【市場價格助手 - 完整功能說明】\n\n" +
                              "💡 基本使用指引：\n" +
                              "• 功能觸發：打開雇員【調整價格】視窗，點擊【查看市場時價】。\n" +
                               "• 快速複製：點擊 Overlay 或【點擊複製】按鈕即可完成。\n" +
                               "• 智慧壓價：選取【僅限 HQ】可跳過 NQ，選取【千位取零】可秒殺對手。\n\n" +
                               "1. 品質過濾 (Target Quality)：\n" +
                               "   - 全部：不論 NQ/HQ，取全場最低價進行壓價。\n" +
                               "   - 僅限 HQ：忽略所有 NQ 價格，只跟 HQ 競爭（成品推薦）。\n" +
                               "   - 僅限 NQ：忽略 HQ，適用於低級材料市場。\n\n" +
                               "2. 定價邏輯 (Pricing Strategy)：\n" +
                               "   - 減價 (-X)：最低價減去您設定的 Gil 值。\n" +
                               "   - 相同金額：與當前市場最低價完全一樣（減少惡性削價）。\n" +
                               "   - 位數取零：將價格自動進位到 0，例如 14,999 -> 14,000，利用心理位數優勢。\n\n" +
                               "3. 自動化與隱藏：\n" +
                               "   - 懸浮窗 (Overlay) 會隨遊戲市場視窗自動顯示/隱藏。\n\n" +
                               "4. 系統日誌：\n" +
                               "   - 支援將操作紀錄自動儲存至檔案，方便事後追蹤行情變化。";

            System.Windows.MessageBox.Show(helpText, "市場助手使用說明", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }



        private bool _forceShowOverlay = false;
        public bool ForceShowOverlay { get => _forceShowOverlay; set { _forceShowOverlay = value; OnPropertyChanged(); OnPropertyChanged(nameof(OverlayShowStatus)); } }

        public Visibility OverlayShowStatus => (IsOverlayVisible || ForceShowOverlay) ? Visibility.Visible : Visibility.Collapsed;

        public void AddDebugLog(string message)
        {
            string timeStr = DateTime.Now.ToString("HH:mm:ss");
            string logEntry = $"[{timeStr}] {message}";

            Dispatcher?.BeginInvoke(new Action(() => {
                DebugLogs.Insert(0, logEntry);
                if (DebugLogs.Count > 30) DebugLogs.RemoveAt(30);
            }));

            if (IsFileLoggingEnabled)
            {
                System.Threading.Tasks.Task.Run(() => {
                    try {
                        if (!System.IO.Directory.Exists(LogDirectory)) System.IO.Directory.CreateDirectory(LogDirectory);
                        string fileName = $"MarketAssistant_{DateTime.Now:yyyyMMdd}.log";
                        string fullPath = System.IO.Path.Combine(LogDirectory, fileName);
                        System.IO.File.AppendAllText(fullPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
                    } catch { }
                });
            }
        }


        public void UpdateSuggestedPrice()
        {
            if (MarketPrices != null)
            {
                // 過濾掉價格為 0 的空行
                var validPrices = MarketPrices.Where(p => p.Price > 0).ToList();
                
                var filteredPrices = validPrices.AsEnumerable();

                // 智慧品質識別
                if (TargetQuality == QualityTarget.Auto)
                {
                    if (!string.IsNullOrEmpty(UserRetainerName))
                    {
                        var myEntry = validPrices.FirstOrDefault(p => p.RetainerName == UserRetainerName);
                        if (myEntry != null)
                        {
                            filteredPrices = filteredPrices.Where(p => p.IsHQ == myEntry.IsHQ);
                            AddDebugLog($"[AutoQuality] 識別當前物品為 {(myEntry.IsHQ ? "HQ" : "NQ")}");
                        }
                    }
                }
                else if (TargetQuality == QualityTarget.HQOnly) filteredPrices = filteredPrices.Where(p => p.IsHQ);
                else if (TargetQuality == QualityTarget.NQOnly) filteredPrices = filteredPrices.Where(p => !p.IsHQ);

                var lowestEntry = filteredPrices.OrderBy(p => p.Price).FirstOrDefault();
                if (lowestEntry != null)
                {
                    long basePrice = lowestEntry.Price;
                    long finalPrice = basePrice;
                    switch (Strategy)
                    {
                        case PricingStrategy.Exact: finalPrice = basePrice - UndercutAmount; break;
                        case PricingStrategy.Match: finalPrice = basePrice; break;
                        case PricingStrategy.Round10: finalPrice = (basePrice / 10) * 10; if (finalPrice >= basePrice) finalPrice -= 10; break;
                        case PricingStrategy.Round100: finalPrice = (basePrice / 100) * 100; if (finalPrice >= basePrice) finalPrice -= 100; break;
                        case PricingStrategy.Round1000: finalPrice = (basePrice / 1000) * 1000; if (finalPrice >= basePrice) finalPrice -= 1000; break;
                    }
                    if (finalPrice < 1) finalPrice = 1;
                    string newPrice = finalPrice.ToString("N0");
                    if (SuggestedPrice != newPrice)
                    {
                        SuggestedPrice = newPrice;
                        if (AutoCopyOnUpdate && newPrice != "---")
                        {
                            CopySuggestedPriceCommand.Execute(null);
                        }
                    }
                }
                else SuggestedPrice = "---";
            }
            else SuggestedPrice = "---";
        }
    }

    public class DelegateCommand : ICommand
    {
        private readonly Action<object> _execute;
        public DelegateCommand(Action<object> execute) => _execute = execute;
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute(parameter);
        public event EventHandler CanExecuteChanged { add { } remove { } }
    }
}
