using System;

namespace Xui.Features.Settings.Client
{
    // The Settings tab's rules for a value: what it is now, whether it differs from the default, and whether the config changed it.
    public static class SettingRules
    {
        // A switch's default is stored as true or false, and get prints True or False.
        public static string DefaultOf(SettingSpec setting)
        {
            if (!setting.HasDefault || setting.Kind != SettingKind.Switch) return setting.Default;

            return string.Equals(setting.Default, "true", StringComparison.OrdinalIgnoreCase) ? SettingValues.True : SettingValues.False;
        }

        // The value get read this map, or the default while it couldn't be read.
        public static string NowOf(SettingSpec setting, SettingsData data) => data.Live.TryGetValue(setting.Name, out string value) ? value : DefaultOf(setting);

        public static bool IsChanged(SettingSpec setting, SettingsData data)
        {
            if (!setting.HasDefault || !data.Live.TryGetValue(setting.Name, out string value)) return false;

            return !SettingValues.Same(value, DefaultOf(setting));
        }

        // The Changed by config button: what the config set to something other than the default, leaving out what the rotation itself needs (Ryan, 2026-12-03).
        public static bool IsConfigChange(SettingSpec setting, SettingsData data)
        {
            if (setting.RotationRequired || !HasConfig(setting, data, out string value)) return false;

            return !setting.HasDefault || !SettingValues.Same(value, DefaultOf(setting));
        }

        public static bool HasConfig(SettingSpec setting, SettingsData data, out string value)
        {
            value = string.Empty;
            if (data.Config.TryGetValue(setting.Name, out value)) return true;
            if (!SettingsState.IsPerSide(setting)) return false;

            foreach (string side in SettingsState.SideNames)
            {
                if (data.Config.TryGetValue(SettingsState.SideKey(setting.Name, side), out value)) return true;
            }
            return false;
        }

        // The search looks in the label, the variable name and the help.
        public static bool Matches(SettingSpec setting, string search)
        {
            if (string.IsNullOrEmpty(search)) return true;

            return Contains(setting.Label, search) || Contains(setting.Name, search) || Contains(setting.Description, search);
        }

        private static bool Contains(string text, string part) => (text ?? string.Empty).IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
