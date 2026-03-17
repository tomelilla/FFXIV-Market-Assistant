using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Reflection;
using System.Collections.Generic;

namespace MarketAssistant.Internal
{
    // --- 從 Lotlab.PluginCommon.WPF 移植 ---
    public abstract class PropertyNotifier : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // --- 從 Lotlab.PluginCommon 移植 ---
    public abstract class ClassProxy
    {
        protected object Instance { get; }
        protected Type ObjType { get; }

        public ClassProxy(Type type, object instance)
        {
            ObjType = type;
            Instance = instance;
        }

        public ClassProxy(object instance) : this(instance.GetType(), instance) { }

        protected object PropertyGet([CallerMemberName] string name = "", BindingFlags flags = BindingFlags.Instance | BindingFlags.Public)
        {
            var prop = ObjType.GetProperty(name, flags);
            if (prop == null) throw new Exception($"Property not found: {name} on {ObjType.FullName}");
            return prop.GetValue(Instance);
        }

        protected void EventAdd(Delegate del, [CallerMemberName] string name = "")
        {
            var ev = ObjType.GetEvent(name);
            if (ev == null) throw new Exception($"Event not found: {name} on {ObjType.FullName}");
            var t = ev.EventHandlerType;
            var targ = Delegate.CreateDelegate(t, del.Target, del.Method);
            ev.AddEventHandler(Instance, targ);
        }

        protected void EventRemove(Delegate del, [CallerMemberName] string name = "")
        {
            var ev = ObjType.GetEvent(name);
            if (ev == null) return;
            var t = ev.EventHandlerType;
            var targ = Delegate.CreateDelegate(t, del.Target, del.Method);
            ev.RemoveEventHandler(Instance, targ);
        }
    }

    // --- 從 Lotlab.PluginCommon.FFXIV 移植 ---
    public class ACTPluginProxy : ClassProxy
    {
        public ACTPluginProxy(object instance) : base(instance)
        {
            DataSubscription = new DataSubscriptionProxy(PropertyGet(nameof(DataSubscription)));
        }

        public DataSubscriptionProxy DataSubscription { get; }
        public bool PluginStarted { get => (bool)PropertyGet(); }

        public static bool IsFFXIVPlugin(object instance)
        {
            return instance.GetType().FullName == "FFXIV_ACT_Plugin.FFXIV_ACT_Plugin";
        }
    }

    public delegate void NetworkReceivedDelegate(string connection, long epoch, byte[] message);

    public class DataSubscriptionProxy : ClassProxy
    {
        public DataSubscriptionProxy(object instance) : base(instance) { }

        public event NetworkReceivedDelegate NetworkReceived
        {
            add => EventAdd(value);
            remove => EventRemove(value);
        }
    }
}
