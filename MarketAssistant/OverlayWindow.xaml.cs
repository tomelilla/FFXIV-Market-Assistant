using System.Windows;
using System.Windows.Input;
using System;

namespace MarketAssistant
{
    public partial class OverlayWindow : Window
    {
        private DateTime _lastDownTime;

        public OverlayWindow()
        {
            InitializeComponent();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _lastDownTime = DateTime.Now;
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // 如果點擊時間很短（不是在長按拖動），則觸發複製
            TimeSpan duration = DateTime.Now - _lastDownTime;
            if (duration.TotalMilliseconds < 200)
            {
                if (DataContext is PluginControlViewModel vm)
                {
                    vm.CopySuggestedPriceCommand.Execute(null);
                }
            }
        }
    }
}
