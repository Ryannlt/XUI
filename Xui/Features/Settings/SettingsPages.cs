using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Settings
{
    // The Settings tab, right after Commands: one page drawn by the client's SettingsView, with this map's values for the categories the viewer may change.
    public sealed class SettingsPages : IPageSource
    {
        private const string Tab = "Settings";
        private const string Icon = "S";
        private const int Order = 2;

        private readonly SettingsState _state;
        private readonly SettingsAccess _access;

        public SettingsPages(SettingsState state, SettingsAccess access)
        {
            _state = state;
            _access = access;
        }

        public List<PanelPage> For(int viewerId)
        {
            List<SettingCategory> categories = _access.CategoriesOf(viewerId);
            if (categories.Count == 0) return new List<PanelPage> { PanelPages.Denied(CorePages.Module, Tab, Icon, Order) };

            var page = new PanelPage
            {
                Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Layout = SettingsData.Layout, Data = SettingsCodec.Write(Data(categories)),
                Empty = "Your group has no settings. A superadmin can grant them in the Groups tab, under Settings.",
            };
            return new List<PanelPage> { page };
        }

        private SettingsData Data(List<SettingCategory> categories)
        {
            var data = new SettingsData { IsRead = _state.IsRead };
            foreach (SettingCategory category in categories)
            {
                data.Categories.Add(category.Name);
                foreach (SettingSpec setting in category.Settings) Copy(data, setting);
            }
            return data;
        }

        private void Copy(SettingsData data, SettingSpec setting)
        {
            CopyValue(_state.Live, data.Live, setting);
            CopyValue(_state.Config, data.Config, setting);
            if (_state.Scopes.TryGetValue(setting.Name, out SettingKeep keep)) data.Scopes[setting.Name] = keep;
        }

        private static void CopyValue(IReadOnlyDictionary<string, string> from, Dictionary<string, string> to, SettingSpec setting)
        {
            if (!SettingsState.IsPerSide(setting))
            {
                if (from.TryGetValue(setting.Name, out string value)) to[setting.Name] = value;
                return;
            }
            foreach (string side in SettingsState.SideNames)
            {
                string key = SettingsState.SideKey(setting.Name, side);
                if (from.TryGetValue(key, out string value)) to[key] = value;
            }
        }
    }
}
