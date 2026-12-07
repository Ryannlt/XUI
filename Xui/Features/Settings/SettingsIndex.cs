using System;
using System.Collections.Generic;

namespace Xui.Features.Settings
{
    // The catalog's categories in order, with each setting found by its variable name, as the game's set takes it in any case.
    public sealed class SettingsIndex
    {
        private readonly Dictionary<string, SettingSpec> _byName = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SettingCategory> _categories = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<SettingSpec> _all = new();

        public SettingsIndex(SettingCategory[] categories)
        {
            Categories = categories;
            foreach (SettingCategory category in categories)
            {
                _categories[category.Name] = category;
                foreach (SettingSpec setting in category.Settings)
                {
                    _byName[setting.Name] = setting;
                    _all.Add(setting);
                }
            }
        }

        public IReadOnlyList<SettingCategory> Categories { get; }

        public IReadOnlyList<SettingSpec> All => _all;

        public static SettingsIndex FromCatalog() => new(SettingsCatalog.Categories());

        // Null for a variable the tab doesn't offer.
        public SettingSpec Find(string name) => name != null && _byName.TryGetValue(name, out SettingSpec setting) ? setting : null;

        public SettingCategory CategoryOf(SettingSpec setting) => _categories.TryGetValue(setting.Category, out SettingCategory category) ? category : null;
    }
}
