using System.Collections.Generic;
using Xui.Shared.Access;
using Xui.Shared.Groups;

namespace Xui.Features.Settings
{
    // Who may change which settings: a grant per category, settings.@Combat, given in the Groups tab (Ryan, 2026-12-03).
    // Superadmins have every category. rc admins have every one but Network, which stays with superadmins until a group is granted it.
    public sealed class SettingsAccess
    {
        public const string Key = "settings";
        public const string GroupName = "Settings";
        private const string CategoryMark = ".@";

        private readonly AccessGate _gate;
        private readonly SettingsIndex _index;

        public SettingsAccess(AccessGate gate, SettingsIndex index)
        {
            _gate = gate;
            _index = index;
        }

        public static string GrantOf(string category) => Key + CategoryMark + category;

        // The access a setting is checked under, so a category grant covers it.
        public static string AccessOf(SettingSpec setting) => $"{Key}.{setting.Name}";

        public bool MayChange(int playerId, SettingCategory category)
        {
            if (_gate.IsSuperadmin(playerId)) return true;
            if (_gate.IsAdmin(playerId) && !category.SuperadminDefault) return true;

            string group = _gate.GroupOf(playerId);
            return _gate.Rules.GrantedBy(group, $"{Key}.{category.Name}", category.Name).Length > 0;
        }

        public bool MayChange(int playerId, SettingSpec setting)
        {
            SettingCategory category = _index.CategoryOf(setting);
            return category != null && MayChange(playerId, category);
        }

        public List<SettingCategory> CategoriesOf(int playerId)
        {
            var categories = new List<SettingCategory>();
            foreach (SettingCategory category in _index.Categories)
            {
                if (MayChange(playerId, category)) categories.Add(category);
            }
            return categories;
        }

        // The Groups tab's Settings pill: one grant per category.
        public static GrantCategory GrantCategory(SettingsIndex index)
        {
            var grants = new GrantCategory { Name = GroupName, Key = Key };
            foreach (SettingCategory category in index.Categories) grants.Commands.Add(new GrantCommand { Label = category.Name, Access = GrantOf(category.Name) });
            return grants;
        }
    }
}
