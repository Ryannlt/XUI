using System;
using System.Collections.Generic;
using Xui.Shared.Game;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    public interface IPanelChannel
    {
        void SendHello();

        void SendBye();

        bool SendRun(string module, int seq, string command);
    }

    public enum PanelState
    {
        Waiting,
        Locked,
        Loaded,
    }

    public enum WireState
    {
        Idle,
        Sent,
        Ok,
        Refused,
    }

    // The panel's truth on the client: which tab, page, group and entry are open, what the player typed, and the last answer.
    // Views draw from it and call back into it; nothing here touches Unity, so the unit tests drive it directly.
    public sealed class PanelPresenter
    {
        public const float ReplyTimeoutSeconds = 5f;
        public const float ConfirmSeconds = 3f;

        // The Favorites pill's group number, kept apart from the page's own groups.
        public const int FavoritesGroup = -2;
        public const int NoGroup = -1;
        private const string CommandSeparator = ";";

        private readonly IPanelChannel _channel;
        private readonly IClock _clock;
        private readonly Dictionary<string, int> _pageOf = new();
        private readonly Dictionary<string, int> _groupOf = new();
        private readonly Dictionary<string, Dictionary<string, string>> _values = new();
        private readonly HashSet<string> _staged = new();
        private readonly Dictionary<string, bool> _expanded = new();
        private readonly Dictionary<int, Pending> _pending = new();
        private readonly OptionRules _rules;
        private EntryIndex _index;
        private int _nextSeq = 1;
        private string _armedKey = string.Empty;
        private float _armedUntil;
        private string _favoritesTab = string.Empty;

        public PanelPresenter(IPanelChannel channel, IClock clock)
        {
            _channel = channel;
            _clock = clock;
            _rules = new OptionRules(Stored);
        }

        // Structure changed: a tab, page, group or entry was picked, a page arrived, or the wire line changed. Views rebuild.
        public event Action Changed;

        // Only a value changed. Views update marks in place and never rebuild, or a slider being dragged would be destroyed under the pointer.
        public event Action ValueChanged;

        // The option whose help the right column shows changed: views redraw that column alone.
        public event Action FocusChanged;

        // A confirming button's arming ran out, acted or passed to another button: views put the plain labels back.
        public event Action ConfirmEnded;

        public string FocusedOption { get; private set; } = string.Empty;

        public PanelBook Book { get; } = new();

        // The Commands tab's picked player, command search and Player commands only chip; they stay through tab changes.
        public CommandFinder Finder { get; } = new();
        public bool IsOpen { get; private set; }
        public string CurrentTabKey { get; private set; } = string.Empty;
        public string PickedKey { get; private set; } = string.Empty;
        public string WireText { get; private set; } = string.Empty;
        public WireState Wire { get; private set; }

        public PanelState State => !Book.HasAnswer ? PanelState.Waiting : Book.Visible().Count == 0 ? PanelState.Locked : PanelState.Loaded;

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            IsOpen = true;
            _channel.SendHello();
            Raise();
        }

        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            _channel.SendBye();
            Raise();
        }

        public void Unlock(Action quietRc)
        {
            quietRc();
            _channel.SendHello();
        }

        public PanelTab CurrentTab()
        {
            List<PanelTab> tabs = Book.Visible();
            if (tabs.Count == 0) return null;
            return tabs.Find(t => t.Key == CurrentTabKey) ?? tabs[0];
        }

        public int PageIndex(PanelTab tab) => _pageOf.TryGetValue(tab.Key, out int index) ? index : 0;

        public PanelPage CurrentPage()
        {
            PanelTab tab = CurrentTab();
            return tab?.PageAt(PageIndex(tab));
        }

        // Every group starts folded (Ryan, 2026-12-09), except the only group of a page that has one.
        public int OpenGroup() => _groupOf.TryGetValue(PageKey(), out int group) ? group : CurrentPage()?.Groups.Count == 1 ? 0 : NoGroup;

        // Pins for one tab's top-level entries, by label; null where no tab has them.
        public IFavorites Favorites { get; private set; }

        public void UseFavorites(IFavorites favorites, string module, string tab)
        {
            Favorites = favorites;
            _favoritesTab = $"{module}|{tab}";
        }

        public bool HasFavorites(PanelPage page) => Favorites != null && page != null && $"{page.Module}|{page.Tab}" == _favoritesTab;

        public bool IsFavorite(PanelEntry entry) => Favorites != null && Favorites.Has(entry.Label);

        public void ToggleFavorite(PanelEntry entry)
        {
            Favorites?.Toggle(entry.Label);
            Raise();
        }

        public PanelEntry PickedEntry() => PickedKey.Length == 0 ? null : Index().Find(PickedKey);

        public bool IsPicked(PanelEntry entry) => PickedKey.Length > 0 && PickedKey == Index().KeyOf(entry);

        public PanelEntry ParentOf(PanelEntry entry) => Index().ParentOf(entry);

        // A parent shows its children while open; until the player folds or opens it, the server's Open flag decides.
        public bool IsExpanded(PanelEntry entry) => _expanded.TryGetValue(EntryKey(entry), out bool open) ? open : entry.Open;

        public bool Shows(PanelEntry entry, PanelOption option) => _rules.Shows(entry, option);

        public bool Shows(PanelEntry entry, PanelChoice choice) => _rules.Shows(entry, choice);

        public void SelectTab(PanelTab tab)
        {
            CurrentTabKey = tab.Key;
            PickedKey = string.Empty;
            Raise();
        }

        public void CycleTab(int step)
        {
            List<PanelTab> tabs = Book.Visible();
            if (tabs.Count == 0) return;
            int at = Math.Max(0, tabs.IndexOf(CurrentTab()));
            SelectTab(tabs[(at + step + tabs.Count) % tabs.Count]);
        }

        public void SelectPage(int index)
        {
            PanelTab tab = CurrentTab();
            if (tab == null) return;
            _pageOf[tab.Key] = index;
            PickedKey = string.Empty;
            Raise();
        }

        public void CyclePage(int step)
        {
            PanelTab tab = CurrentTab();
            if (tab == null || !tab.HasPageStrip) return;
            SelectPage((PageIndex(tab) + step + tab.Pages.Count) % tab.Pages.Count);
        }

        public void ToggleGroup(int group)
        {
            _groupOf[PageKey()] = OpenGroup() == group ? NoGroup : group;
            PickedKey = string.Empty;
            Raise();
        }

        // Picking a parent opens it, and picking it again folds it while it stays picked; picking a leaf again unpicks it.
        public void Pick(PanelEntry entry)
        {
            bool again = IsPicked(entry);
            if (entry.Children.Count > 0)
            {
                _expanded[EntryKey(entry)] = !again || !IsExpanded(entry);
                PickedKey = Index().KeyOf(entry);
            }
            else PickedKey = again ? string.Empty : Index().KeyOf(entry);
            FocusedOption = string.Empty;
            Raise();
        }

        public void Focus(PanelOption option)
        {
            if (FocusedOption == option.Name) return;
            FocusedOption = option.Name;
            FocusChanged?.Invoke();
        }

        // An option hidden by its When rule is empty, and a choice hidden by one gives way to the first shown.
        public string ValueOf(PanelEntry entry, PanelOption option) => _rules.ValueOf(entry, option);

        // A choice with no default to fall back on shows its first value, and that is what a Run sends.
        // A command's own Player option is the finder's picked player, never a first player nobody chose.
        private string Stored(PanelEntry entry, PanelOption option)
        {
            if (CommandFinder.Fills(option)) return Finder.ValueOn(CurrentPage());

            string value = _values.TryGetValue(EntryKey(entry), out Dictionary<string, string> values) && values.TryGetValue(option.Name, out string typed)
                ? typed
                : option.Value;
            return value.Length > 0 || !MustChoose(option) ? value : FirstChoice(option);
        }

        private static bool MustChoose(PanelOption option)
        {
            bool isChoice = option.Type == OptionTypes.Set || (option.Type == OptionTypes.Name && !option.Free);
            return isChoice && option.SettingValue.Length == 0 && option.DefaultLabel.Length == 0 && !option.Optional;
        }

        private static string FirstChoice(PanelOption option) => option.Values.Count > 0 ? option.Values[0].Value : string.Empty;

        public PanelPlayer Target() => Finder.PlayerOn(CurrentPage());

        public void PickTarget(int playerId, string name)
        {
            Finder.Pick(playerId, name);
            Raise();
        }

        public void DropTarget()
        {
            Finder.Drop();
            Raise();
        }

        public void SearchCommands(string text)
        {
            Finder.SetSearch(text);
            Raise();
        }

        public void TogglePlayerCommandsOnly()
        {
            Finder.TogglePlayerCommandsOnly();
            Raise();
        }

        public bool IsStaged(PanelEntry entry) => _staged.Contains(EntryKey(entry));

        public int StagedCount => _staged.Count;

        // A value that shows or hides another option or choice draws the entry again; any other only updates in place.
        public void SetValue(PanelEntry entry, PanelOption option, string value)
        {
            string key = EntryKey(entry);
            string shownBefore = _rules.Signature(entry);
            if (!_values.TryGetValue(key, out Dictionary<string, string> values)) _values[key] = values = new Dictionary<string, string>();
            values[option.Name] = value ?? string.Empty;
            if (CurrentPage() is { Staged: true }) _staged.Add(key);
            FocusedOption = option.Name;
            if (_rules.Signature(entry) != shownBefore)
            {
                Raise();
                return;
            }
            ValueChanged?.Invoke();
            FocusChanged?.Invoke();
        }

        public string CommandOf(PanelEntry entry) => CommandText.Build(entry, ValuesOf(entry));

        // A stored item's typed values are dropped once the server takes the change, since the page it sends back holds them.
        // A command whose player nobody has found yet goes nowhere, and the wire says how to find one.
        public void Run(PanelEntry entry)
        {
            PanelOption missing = entry.Options.Find(o => o.Type == OptionTypes.Player && !o.Optional && Shows(entry, o) && ValueOf(entry, o).Length == 0);
            if (missing != null) ShowWire($"Find a player for {missing.Label} first: type part of a name, a tag or an id.", WireState.Refused);
            else Send(CommandOf(entry), Index().IsStoredItem(entry) ? EntryKey(entry) : string.Empty);
        }

        public void RunSecondary(PanelEntry entry) => Send(CommandText.WithPrefix(entry.Secondary.Text, CommandOf(entry)));

        public void RunAction(PanelAction action) => Send(action.Text);

        // For a view that keeps state of its own, as the Groups tab does: the window draws again.
        public void Refresh() => Raise();

        // Staged settings go as one message holding every changed line, since the server drops bursts over its per-player rate cap.
        public void Apply()
        {
            PanelPage page = CurrentPage();
            if (page == null || _staged.Count == 0) return;

            var lines = new List<string>();
            foreach (PanelGroup group in page.Groups)
            {
                foreach (PanelEntry entry in group.Entries)
                {
                    if (_staged.Contains(EntryKey(entry))) lines.Add(CommandOf(entry));
                }
            }
            _staged.Clear();
            Send(string.Join(CommandSeparator, lines));
        }

        public void Revert()
        {
            foreach (string key in _staged) _values.Remove(key);
            _staged.Clear();
            Raise();
        }

        public void OnPage(PanelPage page)
        {
            int place = Index().PlaceOf(PickedKey);
            Book.Accept(page);
            FollowRenamed(place);
            Raise();
        }

        // Renaming a program changes its label and so its key, but it keeps its place, so the pick and its fold follow it there.
        private void FollowRenamed(int place)
        {
            if (PickedKey.Length == 0 || Index().Find(PickedKey) != null) return;

            string moved = Index().KeyAt(place);
            if (_expanded.TryGetValue($"{PageKey()}|{PickedKey}", out bool open)) _expanded[$"{PageKey()}|{moved}"] = open;
            PickedKey = moved;
        }

        public void OnReply(int seq, bool ok, string text)
        {
            if (!_pending.TryGetValue(seq, out Pending pending)) return;

            _pending.Remove(seq);
            if (ok && pending.ClearKey.Length > 0) _values.Remove(pending.ClearKey);
            ShowWire(text, ok ? WireState.Ok : WireState.Refused);
        }

        public void Tick()
        {
            float now = _clock.RealSeconds;
            foreach (KeyValuePair<int, Pending> pending in new List<KeyValuePair<int, Pending>>(_pending))
            {
                if (now - pending.Value.SentAt < ReplyTimeoutSeconds) continue;
                _pending.Remove(pending.Key);
                ShowWire($"No answer from {pending.Value.Module}.", WireState.Refused);
            }
            if (_armedKey.Length > 0 && now > _armedUntil) Disarm();
        }

        // The first press of a confirming button only arms it; a second press of the same button within ConfirmSeconds acts.
        public bool PressConfirm(string key)
        {
            bool acts = _armedKey == key && _clock.RealSeconds <= _armedUntil;
            Disarm();
            if (acts) return true;

            _armedKey = key;
            _armedUntil = _clock.RealSeconds + ConfirmSeconds;
            return false;
        }

        public bool IsArmed(string key) => _armedKey == key;

        private void Disarm()
        {
            if (_armedKey.Length == 0) return;

            _armedKey = string.Empty;
            ConfirmEnded?.Invoke();
        }

        private void Send(string command, string clearKey = "")
        {
            PanelTab tab = CurrentTab();
            if (tab == null || command.Length == 0) return;

            int seq = _nextSeq++;
            if (!_channel.SendRun(tab.Module, seq, command))
            {
                ShowWire("Not sent: the command is too long or the server can't be reached.", WireState.Refused);
                return;
            }
            _pending[seq] = new Pending(tab.Module, _clock.RealSeconds, clearKey);
            ShowWire($"rc {command}", WireState.Sent);
        }

        // A refusal the client finds on its own, as a form sent with a field missing, shown as the server's would be.
        public void ShowRefusal(string text) => ShowWire(text, WireState.Refused);

        private void ShowWire(string text, WireState state)
        {
            WireText = text;
            Wire = state;
            Raise();
        }

        private Dictionary<string, string> ValuesOf(PanelEntry entry)
        {
            var values = new Dictionary<string, string>();
            foreach (PanelOption option in entry.Options) values[option.Name] = ValueOf(entry, option);
            return values;
        }

        private string PageKey()
        {
            PanelTab tab = CurrentTab();
            return tab == null ? string.Empty : $"{tab.Key}|{PageIndex(tab)}";
        }

        private string EntryKey(PanelEntry entry) => $"{PageKey()}|{Index().KeyOf(entry)}";

        private EntryIndex Index()
        {
            PanelPage page = CurrentPage();
            if (_index == null || _index.Page != page) _index = EntryIndex.Of(page);
            return _index;
        }

        private void Raise() => Changed?.Invoke();

        private readonly struct Pending
        {
            public Pending(string module, float sentAt, string clearKey)
            {
                Module = module;
                SentAt = sentAt;
                ClearKey = clearKey;
            }

            public string Module { get; }
            public float SentAt { get; }
            public string ClearKey { get; }
        }
    }
}
