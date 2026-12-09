using System;
using System.Collections.Generic;

namespace Xui.Features.Settings
{
    // What the server knows about each setting this map: its value as get last read it, what the rotation's config set, and how long XUI's own changes last.
    // A map change starts the mod over, so all of it is for this map only.
    // The per-side settings (caps and classes) are kept per side, as 'factionMaxPlayers attackers', since one set line changes only the sides it names.
    public sealed class SettingsState
    {
        private const string Both = "both";
        private const string Reset = "reset";
        private const int PairSize = 2;
        public static readonly string[] SideNames = { "attackers", "defenders" };

        private readonly SettingsIndex _index;
        private readonly Dictionary<string, string> _live = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _config = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SettingKeep> _scopes = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _stale = new(StringComparer.OrdinalIgnoreCase);

        public SettingsState(SettingsIndex index)
        {
            _index = index;
        }

        // True until the first frame after load: the config's set lines for this rotation run in that window.
        public bool IsLoading { get; private set; } = true;

        // Every value has been read once since the map loaded.
        public bool IsRead { get; set; }

        public IReadOnlyDictionary<string, string> Live => _live;

        public IReadOnlyDictionary<string, string> Config => _config;

        public IReadOnlyDictionary<string, SettingKeep> Scopes => _scopes;

        // Variables someone set since they were last read.
        public IReadOnlyCollection<string> Stale => _stale;

        public void EndLoading() => IsLoading = false;

        // Every console command the server runs: a set line during the load window is the config's, any later one makes that value stale.
        // get can't read the per-side settings, so a later set line for one is taken as their value.
        public void Hear(string input)
        {
            if (!ConsoleText.TryReadSet(input, out string name, out string value)) return;

            SettingSpec setting = _index.Find(name);
            if (setting == null) return;
            if (IsLoading) Put(_config, setting, value);
            else if (IsPerSide(setting)) Put(_live, setting, value);
            else _stale.Add(setting.Name);
        }

        // An empty value is one get couldn't read, so the tab falls back to the default.
        public void Read(SettingSpec setting, string value)
        {
            _stale.Remove(setting.Name);
            if (IsPerSide(setting)) return;

            if (string.IsNullOrEmpty(value)) _live.Remove(setting.Name);
            else _live[setting.Name] = value;
        }

        // The per-side settings can't be read back with get, so what XUI set is what they show.
        public void Applied(SettingSpec setting, string value, SettingKeep keep)
        {
            _scopes[setting.Name] = keep;
            if (IsPerSide(setting)) Put(_live, setting, value);
            else _stale.Add(setting.Name);
        }

        public static bool IsPerSide(SettingSpec setting) => setting.Kind == SettingKind.Sides || setting.Kind == SettingKind.Classes;

        public static string SideKey(string name, string side) => $"{name} {side}";

        private static void Put(Dictionary<string, string> values, SettingSpec setting, string value)
        {
            if (!IsPerSide(setting))
            {
                values[setting.Name] = value;
                return;
            }
            foreach (KeyValuePair<string, string> side in SplitSides(setting, value))
            {
                if (side.Value.Length == 0) values.Remove(side.Key);
                else values[side.Key] = side.Value;
            }
        }

        // 'attackers 20 defenders 10' as two side keys; a reset as an empty value, which clears that side.
        public static List<KeyValuePair<string, string>> SplitSides(SettingSpec setting, string value)
        {
            var sides = new List<KeyValuePair<string, string>>();
            string[] words = (value ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 1 && IsWord(words[0], Reset))
            {
                foreach (string side in SideNames) sides.Add(new KeyValuePair<string, string>(SideKey(setting.Name, side), string.Empty));
                return sides;
            }
            if (setting.Kind == SettingKind.Classes) AddClasses(setting.Name, words, sides);
            else AddCaps(setting.Name, words, sides);
            return sides;
        }

        private static void AddClasses(string name, string[] words, List<KeyValuePair<string, string>> sides)
        {
            if (words.Length < PairSize) return;

            string classes = IsWord(words[1], Reset) ? string.Empty : string.Join(" ", words, 1, words.Length - 1);
            foreach (string side in SidesOf(words[0])) sides.Add(new KeyValuePair<string, string>(SideKey(name, side), classes));
        }

        private static void AddCaps(string name, string[] words, List<KeyValuePair<string, string>> sides)
        {
            for (int i = 0; i + 1 < words.Length; i += PairSize)
            {
                string cap = IsWord(words[i + 1], Reset) ? string.Empty : words[i + 1];
                foreach (string side in SidesOf(words[i])) sides.Add(new KeyValuePair<string, string>(SideKey(name, side), cap));
            }
        }

        private static IEnumerable<string> SidesOf(string word) => IsWord(word, Both) ? SideNames : Array.FindAll(SideNames, s => IsWord(s, word));

        private static bool IsWord(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
