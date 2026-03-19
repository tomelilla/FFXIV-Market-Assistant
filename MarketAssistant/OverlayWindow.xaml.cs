using System;
using System.Windows;
using System.Windows.Input;

namespace MarketAssistant
{
    public partial class OverlayWindow : Window
    {
        public OverlayWindow()
        {
            InitializeComponent();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 只有點擊背景或非功能區才移動
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // 釋放
        }

        // 點擊左側紅區
        private void BtnAutoType_Click(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true; // 阻止視窗拖拽
            var vm = DataContext as PluginControlViewModel;
            vm?.AutoTypePriceCommand.Execute(null);
        }

        // 點擊右側白區
        private void BtnCopy_Click(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true; // 阻止視窗拖拽
            var vm = DataContext as PluginControlViewModel;
            vm?.CopySuggestedPriceCommand.Execute(null);
        }

        // 點擊右上角關閉
        private void BtnClose_Click(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            var vm = DataContext as PluginControlViewModel;
            if (vm != null)
            {
                vm.IsOverlayVisible = false;
                vm.ForceShowOverlay = false;
            }
        }
    }
}
