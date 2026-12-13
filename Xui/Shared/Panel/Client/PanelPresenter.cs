using System;
using System.Collections.Generic;
using System.Linq;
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

    // Nothing here touches Unity, so the unit tests drive it directly.
    public sealed class PanelPresenter
    {
        public const float ReplyTimeoutSeconds = 5f;
        private const float OpeningSeconds = 1.5f;
        private const float SettleSeconds = 0.1f;

        // The Favorites pill's group number, kept apart from the page's own groups.
        public const int FavoritesGroup = -2;
        public const int NoGroup = -1;

        // The option a stored item takes its name from, as MDS's programs do.
        private const string NameOption = "name";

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
        private bool _isStale;
        private float _openedAt = float.MinValue;
        private float _arrivedAt;
        private string _drawnTabs = string.Empty;
        private string _favoritesTab = string.Empty;

        public PanelPresenter(IPanelChannel channel, IClock clock)
        {
            _channel = channel;
            _clock = clock;
            _rules = new OptionRules(Stored);
            Confirms = new ConfirmArming(clock);
        }

        // Structure changed: a tab, page, group or entry was picked, a page arrived, or the wire line changed. Views rebuild.
        public event Action Changed;

        // Only a value changed. Views update marks in place and never rebuild, or a slider being dragged would be destroyed under the pointer.
        public event Action ValueChanged;

        // The option whose help the right column shows changed: views redraw that column alone.
        public event Action FocusChanged;

        public string FocusedOption { get; private set; } = string.Empty;

        public PanelBook Book { get; } = new();

        public ConfirmArming Confirms { get; }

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
            _openedAt = _clock.RealSeconds;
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

        // Every group starts folded, except the only group of a page that has one.
        public int OpenGroup() => _groupOf.TryGetValue(PageKey(), out int group) ? group : CurrentPage()?.Groups.Count == 1 ? 0 : NoGroup;

        // Pins for one tab's top-level entries, by label; null where no tab has them.
        public IFavorites Favorites { get; private set; }

        public void UseFavorites(IFavorites favorites, string module, string tab)
        {
            Favorites = favorites;
            _favoritesTab = $"{module}|{tab}";
        }

        public bool HasFavorites(PanelPage page) => Favorites != null && page != null && $"{page.Module}|{page.Tab}" == _favoritesTab;

        public bool IsFavorite(PanelEntry entry) => Favorites != null && Favorites.Has(PinOf(entry));

        public void ToggleFavorite(PanelEntry entry)
        {
            Favorites?.Toggle(PinOf(entry));
            Raise();
        }

        // XUI's own pins go by label, since that is how players' saved lists name them; a mod's go by its key and id, so two mods never share one.
        private string PinOf(PanelEntry entry) => Book.PageOf(entry) is { } page ? $"{page.Module}/{EntryIndex.NameOf(entry)}" : entry.Label;

        // The mod whose entry this is, as players know it; empty for an entry of the tab's own.
        public string ModOf(PanelEntry entry) => Book.PageOf(entry)?.Tab ?? string.Empty;

        // The page whose players and arenas an entry's options pick from.
        public PanelPage PageOf(PanelEntry entry) => Book.PageOf(entry) ?? CurrentPage();

        private string ModuleOf(PanelEntry entry) => Book.PageOf(entry)?.Module ?? CurrentTab()?.Module;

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

        public void ToggleGroup(int group)
        {
            _groupOf[PageKey()] = OpenGroup() == group ? NoGroup : group;
            PickedKey = string.Empty;
            Raise();
        }

        // The pad passing over a parent picks it and leaves it folded; a press then opens it through Pick.
        public void Land(PanelEntry entry)
        {
            PickedKey = Index().KeyOf(entry);
            FocusedOption = string.Empty;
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

        public void ToggleModsOnly()
        {
            Finder.ToggleModsOnly();
            Raise();
        }

        public List<(string Key, string Value)> FactsOf(PanelEntry entry) =>
            Book.PageOf(entry) is { } page ? ModFacts.Of(entry, page, Book.ManifestOf(page.Module)) : new List<(string Key, string Value)>();

        public bool IsStaged(PanelEntry entry) => _staged.Contains(EntryKey(entry));

        // Each page counts, applies and reverts its own changes; another page's keep waiting there.
        public int StagedCount => StagedHere().Count;

        private List<string> StagedHere()
        {
            string page = $"{PageKey()}|";
            return _staged.Where(key => key.StartsWith(page, StringComparison.Ordinal)).ToList();
        }

        // A value that shows or hides another option or choice draws the entry again; any other only updates in place.
        public void SetValue(PanelEntry entry, PanelOption option, string value)
        {
            string key = EntryKey(entry);
            string shownBefore = _rules.Signature(entry);
            if (!_values.TryGetValue(key, out Dictionary<string, string> values)) _values[key] = values = new Dictionary<string, string>();
            values[option.Name] = value ?? string.Empty;
            if (CurrentPage() is { Staged: true }) Stage(entry, key);
            FocusedOption = option.Name;
            if (_rules.Signature(entry) != shownBefore || option.Name == NameOption)
            {
                Raise();
                return;
            }
            ValueChanged?.Invoke();
            FocusChanged?.Invoke();
        }

        // A value put back to what the server has is no change to send.
        private void Stage(PanelEntry entry, string key)
        {
            if (entry.Options.Exists(option => !OptionRules.Same(option, Stored(entry, option), option.Value))) _staged.Add(key);
            else _staged.Remove(key);
        }

        public string CommandOf(PanelEntry entry) => CommandText.Build(entry, ValuesOf(entry));

        // A saved item's row follows the name being typed for it, in Gold until Save, so a rename shows in the list at once.
        public string LabelOf(PanelEntry entry) => IsRenamed(entry) ? TypedName(entry) : entry.Label;

        public bool IsRenamed(PanelEntry entry)
        {
            string typed = TypedName(entry);
            return entry.Kind != EntryKinds.Add && typed.Length > 0 && typed != entry.Label;
        }

        private string TypedName(PanelEntry entry)
        {
            PanelOption name = entry.Options.Find(o => o.Name == NameOption);
            return name == null ? string.Empty : ValueOf(entry, name);
        }

        // A stored item's typed values are dropped once the server takes the change, since the page it sends back holds them.
        // A command whose player nobody has found yet goes nowhere, and the wire says how to find one.
        public void Run(PanelEntry entry)
        {
            PanelOption missing = entry.Options.Find(o => o.Type == OptionTypes.Player && !o.Optional && Shows(entry, o) && ValueOf(entry, o).Length == 0);
            if (missing != null) ShowWire($"Find a player for {missing.Label} first: type part of a name, a tag or an id.", WireState.Refused);
            else Send(CommandOf(entry), ModuleOf(entry), Index().IsStoredItem(entry) ? new Typed(new[] { EntryKey(entry) }, false) : default);
        }

        public void RunSecondary(PanelEntry entry) => Send(CommandText.WithPrefix(entry.Secondary.Text, CommandOf(entry)), ModuleOf(entry));

        // entry is the one whose button it is; a button of the page itself has none and goes to the tab's own module.
        public void RunAction(PanelAction action, PanelEntry entry = null) => Send(action.Text, ModuleOf(entry));

        // A view's own staged changes: refused runs when the server turns them down, never answers or never got them, so the view can stage them again.
        public void RunStaged(string text, Action refused) => Send(text, ModuleOf(null), new Typed(null, false, refused));

        // For a view that keeps state of its own, as the Groups tab does: the window draws again.
        public void Refresh() => Raise();

        // Staged settings go as few messages as fit, since the server drops bursts over its per-player rate cap.
        public void Apply()
        {
            PanelPage page = CurrentPage();
            List<string> keys = StagedHere();
            if (page == null || keys.Count == 0) return;

            var runs = new StagedRuns();
            foreach (PanelEntry entry in page.Groups.SelectMany(group => group.Entries))
            {
                if (_staged.Contains(EntryKey(entry))) runs.Add(ModuleOf(entry), EntryKey(entry), CommandOf(entry));
            }
            _staged.ExceptWith(keys);
            foreach (StagedRun run in runs.All) Send(run.Command, run.Module, new Typed(run.Keys, true));
        }

        public void Revert()
        {
            foreach (string key in StagedHere())
            {
                _values.Remove(key);
                _staged.Remove(key);
            }
            Raise();
        }

        public void OnPage(PanelPage page)
        {
            int place = Index().PlaceOf(PickedKey);
            Book.Accept(page);
            FollowRenamed(place);
            _arrivedAt = _clock.RealSeconds;
            _isStale |= Shows(page);
        }

        // Only a page on screen, or one that changes the tabs, is worth a redraw.
        private bool Shows(PanelPage page) => CurrentTab() is not { } current || page.Tab == current.Name || SharedPlaces.IsPlaced(page) || TabNames() != _drawnTabs;

        private string TabNames() => string.Join("|", Book.Visible().ConvertAll(tab => tab.Name));

        // Opening brings every mod's pages within a moment, and drawing the tab again for each would freeze the game, so they are drawn together once they stop coming.
        private void DrawArrived(float now)
        {
            if (!_isStale) return;

            bool opening = now - _openedAt < OpeningSeconds;
            if (!opening || now - _arrivedAt >= SettleSeconds) Raise();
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
            if (ok) Drop(pending.Typed);
            else Restage(pending.Typed);
            ShowWire(text, ok ? WireState.Ok : WireState.Refused);
        }

        public void Tick()
        {
            float now = _clock.RealSeconds;
            foreach (KeyValuePair<int, Pending> pending in new List<KeyValuePair<int, Pending>>(_pending))
            {
                if (now - pending.Value.SentAt < ReplyTimeoutSeconds) continue;
                _pending.Remove(pending.Key);
                Restage(pending.Value.Typed);
                ShowWire($"No answer from {pending.Value.Module}.", WireState.Refused);
            }
            Confirms.Tick();
            DrawArrived(now);
        }

        // What was typed again while the answer was on its way is newer than what the server took, so it stays.
        private void Drop(Typed typed)
        {
            foreach (string key in typed.Keys)
            {
                if (!_staged.Contains(key)) _values.Remove(key);
            }
        }

        // Changes the server didn't take wait again, so Apply can send them once more.
        private void Restage(Typed typed)
        {
            if (typed.IsStaged) _staged.UnionWith(typed.Keys);
            typed.Refused?.Invoke();
        }

        private void Send(string command, string module, Typed typed = default)
        {
            if (module == null || command.Length == 0) return;

            int seq = _nextSeq++;
            if (!_channel.SendRun(module, seq, command))
            {
                Restage(typed);
                ShowWire("Not sent: the command is too long or the server can't be reached.", WireState.Refused);
                return;
            }
            _pending[seq] = new Pending(module, _clock.RealSeconds, typed);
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
            bool isOwn = ModuleOf(entry) == SharedPlaces.Host;
            var values = new Dictionary<string, string>();
            foreach (PanelOption option in entry.Options)
            {
                string value = ValueOf(entry, option);
                values[option.Name] = isOwn && option.Type == OptionTypes.Text && !CommandText.IsWholeCommand(entry, option) ? CommandText.OneCommand(value) : value;
            }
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

        private void Raise()
        {
            _isStale = false;
            _drawnTabs = TabNames();
            Changed?.Invoke();
        }

        // The entries whose typed values a command carries, dropped once the server takes it.
        private readonly struct Typed
        {
            private readonly IReadOnlyList<string> _keys;

            public Typed(IReadOnlyList<string> keys, bool isStaged, Action refused = null)
            {
                _keys = keys;
                IsStaged = isStaged;
                Refused = refused;
            }

            public IReadOnlyList<string> Keys => _keys ?? Array.Empty<string>();
            public bool IsStaged { get; }

            // Null unless a view keeps its staged changes itself.
            public Action Refused { get; }
        }

        private readonly struct Pending
        {
            public Pending(string module, float sentAt, Typed typed)
            {
                Module = module;
                SentAt = sentAt;
                Typed = typed;
            }

            public string Module { get; }
            public float SentAt { get; }
            public Typed Typed { get; }
        }
    }
}
