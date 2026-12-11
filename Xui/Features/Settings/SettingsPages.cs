using System.Collections.Generic;
using Xui.Features.Appearance.View;
using Xui.Features.Core;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Settings
{
    // The Settings tab, right after Commands: the Server section drawn by the client's SettingsView, with this map's values for the categories the viewer may change.
    public sealed class SettingsPages : IPageSource
    {
        private const string Tab = "Settings";
        private const string Icon = "S";
        private const int Order = 2;
        private const int SectionCount = 2;
        private const string ServerPage = "Server";
        private const string AppearancePage = "Appearance";

        private readonly SettingsState _state;
        private readonly SettingsAccess _access;

        public SettingsPages(SettingsState state, SettingsAccess access)
        {
            _state = state;
            _access = access;
        }

        // Two sections: Server for the categories this player may change, and Appearance, their own look, for everyone (phase 14).
        // Without a category, Server explains how to get access, so the tab never hides now.
        public List<PanelPage> For(int viewerId)
        {
            List<SettingCategory> categories = _access.CategoriesOf(viewerId);
            PanelPage server = Section(ServerPage, 0);
            server.Empty = "Your group has no settings. A superadmin can grant them in the Groups tab, under Settings.";
            server.Layout = categories.Count == 0 ? LockedView.Layout : SettingsData.Layout;
            if (categories.Count > 0) server.Data = SettingsCodec.Write(Data(categories));
            PanelPage appearance = Section(AppearancePage, 1);
            appearance.Layout = AppearanceView.Layout;
            return new List<PanelPage> { server, appearance };
        }

        private static PanelPage Section(string name, int index) => new()
        {
            Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Page = name, PageIndex = index, PageCount = SectionCount,
        };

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
