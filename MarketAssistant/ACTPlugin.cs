using Advanced_Combat_Tracker;
using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace MarketAssistant
{
    // 這是跳板入口，它不引用任何 Lotlab.PluginCommon 的型別作為成員變數
    // 這樣可以保證在 InitPlugin 執行前，不會觸發對外部 DLL 的載入
    public class ACTPlugin : IActPluginV1
    {
        private object _realPlugin;
        private MethodInfo _deInitMethod;

        static ACTPlugin()
        {
            // 在靜態建構子中設定解析器
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                try
                {
                    string folderPath = Path.GetDirectoryName(typeof(ACTPlugin).Assembly.Location);
                    string assemblyName = new AssemblyName(args.Name).Name;
                    string assemblyPath = Path.Combine(folderPath, assemblyName + ".dll");
                    if (File.Exists(assemblyPath)) return Assembly.LoadFrom(assemblyPath);
                }
                catch { }
                return null;
            };
        }

        public void InitPlugin(TabPage pluginScreenSpace, Label pluginStatusText)
        {
            try
            {
                // 用反射動態建立真正的核心邏輯，避免靜態型別連結
                var coreAssembly = typeof(ACTPlugin).Assembly;
                var coreType = coreAssembly.GetType("MarketAssistant.MarketAssistantCore");
                if (coreType == null)
                {
                    pluginStatusText.Text = "錯誤: 找不到核心組件。";
                    return;
                }

                _realPlugin = Activator.CreateInstance(coreType);
                var initMethod = coreType.GetMethod("InitPlugin");
                _deInitMethod = coreType.GetMethod("DeInitPlugin");

                if (initMethod != null)
                {
                    initMethod.Invoke(_realPlugin, new object[] { pluginScreenSpace, pluginStatusText });
                }
            }
            catch (Exception ex)
            {
                pluginStatusText.Text = "載入失敗: " + ex.Message;
                // 這裡方便測試，可以直接顯示內部的 Full Message
                MessageBox.Show(ex.ToString(), "MarketAssistant Loading Error");
            }
        }

        public void DeInitPlugin()
        {
            try
            {
                if (_realPlugin != null && _deInitMethod != null)
                {
                    _deInitMethod.Invoke(_realPlugin, null);
                }
            }
            catch { }
            _realPlugin = null;
        }
    }
}
