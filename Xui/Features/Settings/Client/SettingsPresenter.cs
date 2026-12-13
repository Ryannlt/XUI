using System;
using System.Collections.Generic;
using Xui.Features.Panel;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Settings.Client
{
    public enum SettingMark
    {
        None,
        Config,
        Rotation,
        Kept,
        Changed,
    }

    // Changes wait until Apply, which sends them as rc admin set runs, so the server checks each one as it would a typed rc.
    // A per-side setting is staged under 'name side', since each side is its own set line.
    public sealed class SettingsPresenter
    {
        public const string FavoritesPill = "Favorites";
        private const int MaxRunBytes = 480;

        private readonly PanelPresenter _panel;
        private readonly FavoriteList _favorites;
        private readonly StagedChanges _staged = new();
        private readonly HashSet<string> _open = new(StringComparer.OrdinalIgnoreCase);

        // A filter opens every pill with a match; the ones folded under it are kept apart, and a new filter opens them all again.
        private readonly HashSet<string> _foldedWhileFiltering = new(StringComparer.OrdinalIgnoreCase);
        private string _readData;

        public SettingsPresenter(PanelPresenter panel, SettingsIndex index, FavoriteList favorites)
        {
            _panel = panel;
            Index = index;
            _favorites = favorites;
        }

        // A slider staged a value without a rebuild, so the view brings its Apply bar up to date itself.
        public event Action QuietlyStaged;

        public SettingsIndex Index { get; }

        public SettingsData Data { get; private set; } = new();

        public string Search { get; private set; } = string.Empty;

        public bool ConfigOnly { get; private set; }

        public bool ChangedOnly { get; private set; }

        public SettingKeep Keep { get; private set; } = SettingKeep.Keep;

        public string Picked { get; private set; } = string.Empty;

        public int StagedCount => _staged.Count;

        public bool IsFiltering => Search.Length > 0 || ConfigOnly || ChangedOnly;

        public void Show(PanelPage page)
        {
            if (page.Data == _readData) return;

            _readData = page.Data;
            Data = SettingsCodec.Read(page.Data);
            _staged.Settle(IsNow);
        }

        public List<SettingCategory> Categories() => new List<SettingCategory>(Index.Categories).FindAll(c => Data.Categories.Contains(c.Name));

        public List<SettingSpec> Favorites()
        {
            var favorites = new List<SettingSpec>();
            foreach (SettingCategory category in Categories()) favorites.AddRange(Array.FindAll(category.Settings, s => _favorites.Has(s.Name)));
            return favorites;
        }

        public List<SettingSpec> Shown(IEnumerable<SettingSpec> settings)
        {
            var shown = new List<SettingSpec>();
            foreach (SettingSpec setting in settings)
            {
                if (Passes(setting)) shown.Add(setting);
            }
            return shown;
        }

        public int ConfigChangeCount()
        {
            int count = 0;
            foreach (SettingCategory category in Categories()) count += Array.FindAll(category.Settings, s => SettingRules.IsConfigChange(s, Data)).Length;
            return count;
        }

        public bool IsOpen(string pill) => IsFiltering ? !_foldedWhileFiltering.Contains(pill) : _open.Contains(pill);

        public bool IsFavorite(SettingSpec setting) => _favorites.Has(setting.Name);

        public SettingSpec PickedSetting() => Index.Find(Picked);

        public string Now(SettingSpec setting) => SettingRules.NowOf(setting, Data);

        // A per-side value: what XUI set for that side this map, empty while the side has no cap or every class open.
        public string NowOfSide(SettingSpec setting, string side) => Data.Live.TryGetValue(SettingsState.SideKey(setting.Name, side), out string value) ? value : string.Empty;

        public string ValueOf(SettingSpec setting) => _staged.All.TryGetValue(setting.Name, out string value) ? value : Now(setting);

        public string ValueOfSide(SettingSpec setting, string side) => _staged.All.TryGetValue(SettingsState.SideKey(setting.Name, side), out string value) ? value : NowOfSide(setting, side);

        public bool IsStaged(SettingSpec setting)
        {
            if (_staged.All.ContainsKey(setting.Name)) return true;

            return Array.Exists(SettingsState.SideNames, side => _staged.All.ContainsKey(SettingsState.SideKey(setting.Name, side)));
        }

        public SettingMark MarkOf(SettingSpec setting)
        {
            if (SettingRules.HasConfig(setting, Data, out _)) return SettingMark.Config;
            if (Data.Scopes.TryGetValue(setting.Name, out SettingKeep keep)) return keep == SettingKeep.Keep ? SettingMark.Kept : SettingMark.Rotation;

            return SettingRules.IsChanged(setting, Data) ? SettingMark.Changed : SettingMark.None;
        }

        public void SetSearch(string text) => Filter(() => Search = text?.Trim() ?? string.Empty);

        public void ToggleConfigOnly() => Filter(() => ConfigOnly = !ConfigOnly);

        public void ToggleChangedOnly() => Filter(() => ChangedOnly = !ChangedOnly);

        public void TogglePill(string pill) => Change(() =>
        {
            HashSet<string> set = IsFiltering ? _foldedWhileFiltering : _open;
            if (!set.Remove(pill)) set.Add(pill);
        });

        private void Filter(Action change) => Change(() =>
        {
            change();
            _foldedWhileFiltering.Clear();
        });

        public void ToggleFavorite(SettingSpec setting) => Change(() => _favorites.Toggle(setting.Name));

        // Hovering a row: the view redraws only its help column, so nothing here asks for a rebuild.
        public bool Pick(SettingSpec setting)
        {
            if (Picked == setting.Name) return false;

            Picked = setting.Name;
            return true;
        }

        public void SetKeep(SettingKeep keep) => Change(() => Keep = keep);

        public void Stage(SettingSpec setting, string value) => Change(() => StageQuietly(setting, value));

        // While a slider is dragged: the view updates its own box and count, since a rebuild would drop the thumb.
        public void StageQuietly(SettingSpec setting, string value)
        {
            Picked = setting.Name;
            if (SettingValues.Same(value, Now(setting))) _staged.Remove(setting.Name);
            else _staged.Set(setting.Name, value);
            QuietlyStaged?.Invoke();
        }

        public void StageSide(SettingSpec setting, string side, string value) => Change(() =>
        {
            Picked = setting.Name;
            string key = SettingsState.SideKey(setting.Name, side);
            if (string.Equals(value, NowOfSide(setting, side), StringComparison.OrdinalIgnoreCase)) _staged.Remove(key);
            else _staged.Set(key, value);
        });

        public void BackToDefault(SettingSpec setting) => Stage(setting, SettingRules.DefaultOf(setting));

        public void Revert() => Change(_staged.Clear);

        // Every staged change in as few runs as the cap allows, so the rate cap sees one message, not a burst.
        public void Apply()
        {
            if (_staged.Count == 0) return;

            List<KeyValuePair<string, string>> changes = _staged.Take();
            int at = 0;
            foreach ((string text, int count) in SetLine.Write(Keep, changes.ConvertAll(PairOf), MaxRunBytes))
            {
                List<KeyValuePair<string, string>> sent = changes.GetRange(at, count);
                _panel.RunStaged(text, () => _staged.PutBack(sent));
                at += count;
            }
        }

        // A staged change as set takes it: a side becomes 'attackers 20', or 'attackers reset' when emptied.
        private static KeyValuePair<string, string> PairOf(KeyValuePair<string, string> change)
        {
            int space = change.Key.IndexOf(' ');
            if (space < 0) return change;

            return new KeyValuePair<string, string>(change.Key.Substring(0, space), $"{change.Key.Substring(space + 1)} {(change.Value.Length > 0 ? change.Value : "reset")}");
        }

        private bool IsNow(string key, string value)
        {
            int space = key.IndexOf(' ');
            SettingSpec setting = Index.Find(space < 0 ? key : key.Substring(0, space));
            if (setting == null) return true;

            return space < 0 ? SettingValues.Same(value, Now(setting)) : string.Equals(value, NowOfSide(setting, key.Substring(space + 1)), StringComparison.OrdinalIgnoreCase);
        }

        private bool Passes(SettingSpec setting) =>
            SettingRules.Matches(setting, Search) && (!ConfigOnly || SettingRules.IsConfigChange(setting, Data)) && (!ChangedOnly || SettingRules.IsChanged(setting, Data));

        private void Change(Action change)
        {
            change();
            _panel.Refresh();
        }
    }
}
