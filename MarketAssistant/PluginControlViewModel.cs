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
        public string DisplayPrice => Price.ToString("N0");
        public string QualityMarker => IsHQ ? "⭐" : ""; // 使用星號標記 HQ
        public Visibility HQVisibility => IsHQ ? Visibility.Visible : Visibility.Collapsed;
    }

    public enum PricingStrategy { Exact, Match, Round10, Round100, Round1000 }
    public enum QualityTarget { All, HQOnly, NQOnly }

    public class PluginControlViewModel : PropertyNotifier
    {
        public System.Windows.Threading.Dispatcher Dispatcher { get; }

        private string _currentItemName = "等待掃描行情...";
        public string CurrentItemName { get => _currentItemName; set { _currentItemName = value; OnPropertyChanged(); } }

        private ObservableCollection<MarketPriceInfo> _marketPrices = new ObservableCollection<MarketPriceInfo>();
        public ObservableCollection<MarketPriceInfo> MarketPrices { get => _marketPrices; set { _marketPrices = value; UpdateSuggestedPrice(); OnPropertyChanged(); } }

        private string _suggestedPrice = "---";
        public string SuggestedPrice { get => _suggestedPrice; set { _suggestedPrice = value; OnPropertyChanged(); } }

        private int _undercutAmount = 1;
        public int UndercutAmount { get => _undercutAmount; set { _undercutAmount = value; UpdateSuggestedPrice(); OnPropertyChanged(); } }

        private PricingStrategy _strategy = PricingStrategy.Exact;
        public PricingStrategy Strategy { get => _strategy; set { _strategy = value; UpdateSuggestedPrice(); OnPropertyChanged(); } }

        private QualityTarget _targetQuality = QualityTarget.All;
        public QualityTarget TargetQuality { get => _targetQuality; set { _targetQuality = value; UpdateSuggestedPrice(); OnPropertyChanged(); } }

        private bool _isOverlayVisible = false;
        public bool IsOverlayVisible { get => _isOverlayVisible; set { _isOverlayVisible = value; OnPropertyChanged(); OnPropertyChanged(nameof(OverlayShowStatus)); } }

        private bool _forceShowOverlay = false;
        public bool ForceShowOverlay { get => _forceShowOverlay; set { _forceShowOverlay = value; OnPropertyChanged(); OnPropertyChanged(nameof(OverlayShowStatus)); } }

        public Visibility OverlayShowStatus => (IsOverlayVisible || ForceShowOverlay) ? Visibility.Visible : Visibility.Collapsed;

        public ObservableCollection<string> DebugLogs { get; } = new ObservableCollection<string>();
        public ICommand CopySuggestedPriceCommand { get; }
        public DelegateCommand ShowHelpCommand { get; }

        public PluginControlViewModel()
        {
            Dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            CopySuggestedPriceCommand = new DelegateCommand((_) => {
                if (SuggestedPrice != "---") {
                    string priceToCopy = SuggestedPrice.Replace(",", "").Trim();
                    try { Dispatcher.Invoke(() => Clipboard.SetText(priceToCopy)); AddDebugLog($"已複製價格: {priceToCopy}"); } catch (Exception ex) { AddDebugLog($"複製失敗: {ex.Message}"); }
                }
            });
            ShowHelpCommand = new DelegateCommand(_ => ShowHelpDialog());
        }

        private void ShowHelpDialog()
        {
            string helpText = "【市場價格助手 - 功能說明】\n\n" +
                              "1. 品質過濾：\n" +
                              "   - 全部：不論 NQ/HQ，取全場最低。\n" +
                              "   - 僅限 HQ：忽略所有 NQ 價格，只跟 HQ 競爭。\n\n" +
                              "2. 定價邏輯：\n" +
                              "   - 減價：最低價減去 X Gil。\n" +
                              "   - 相同：跟最低價完全一樣。\n" +
                              "   - 取零：將價格自動進位/去位到 0 (\n" +
                              "     例如 14,999 -> 14,000)。\n\n" +
                              "3. 自動化功能：\n" +
                              "   - 開啟雇員定價視窗後，懸浮窗會自動跳出，點擊即可複製。\n" +
                              "   - 當關閉定價視窗後，懸浮窗會自動隱藏。";

            System.Windows.MessageBox.Show(helpText, "使用功能說明", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }

        public void AddDebugLog(string message)
        {
            Dispatcher?.BeginInvoke(new Action(() => {
                DebugLogs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
                if (DebugLogs.Count > 30) DebugLogs.RemoveAt(30);
            }));
        }

        public void UpdateSuggestedPrice()
        {
            if (MarketPrices != null && MarketPrices.Count > 0)
            {
                // 根據品質需求過濾行情
                var filteredPrices = MarketPrices.AsEnumerable();
                if (TargetQuality == QualityTarget.HQOnly) 
                    filteredPrices = filteredPrices.Where(p => p.IsHQ);
                else if (TargetQuality == QualityTarget.NQOnly) 
                    filteredPrices = filteredPrices.Where(p => !p.IsHQ);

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
                    SuggestedPrice = finalPrice.ToString("N0");
                    IsOverlayVisible = true;
                }
                else
                {
                    SuggestedPrice = "---"; // 沒找到符合品質的價格
                }
            }
            else
            {
                SuggestedPrice = "---";
                IsOverlayVisible = false;
            }
        }
    }

    public class DelegateCommand : ICommand
    {
        private readonly Action<object> _execute;
        public DelegateCommand(Action<object> execute) => _execute = execute;
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute(parameter);
        public event EventHandler CanExecuteChanged;
    }
}
