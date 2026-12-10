using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Players.Client
{
    // The Players tab's state on the client: mode, layout, grouping, chips, search and the picked player, read from the page the server sent.
    // Search runs here on what the page holds, so typing never waits on the server.
    public sealed class RosterPresenter
    {
        public const int NoPick = -1;
        public const string NoRegiment = "No regiment";
        private const string CommandsTab = "Commands";

        private readonly PanelPresenter _panel;
        private readonly HashSet<PlayerState> _chips = new() { PlayerState.Human };
        private readonly HashSet<string> _folded = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _open = new(StringComparer.OrdinalIgnoreCase);
        private PlayerQuery _query;
        private string _readData;

        public RosterPresenter(PanelPresenter panel)
        {
            _panel = panel;
        }

        public RosterData Data { get; private set; } = new();

        public RosterMode Mode { get; private set; }

        public bool Split { get; private set; }

        public RosterGrouping Grouping { get; private set; }

        public RosterSort Sort { get; private set; }

        public string Search { get; private set; } = string.Empty;

        public int Picked { get; private set; } = NoPick;

        // A Warn, Kick or Ban that opens the Bans tab's form: its word, the player id and name.
        public event Action<string, int, string> FormAsked;

        // The picked player's message field is open.
        public bool Writing { get; private set; }

        // Read again only when the server sent new data, so the picks survive a redraw.
        public void Show(PanelPage page)
        {
            if (page.Data == _readData) return;

            _readData = page.Data;
            Data = RosterCodec.Read(page.Data);
            if (!Data.Players.Exists(player => player.PlayerId == Picked)) Picked = NoPick;
        }

        public List<RosterPlayer> Shown() => ShownIn(Mode);

        public int CountIn(RosterMode mode) => mode == RosterMode.Regiments ? RegimentsOf(Data.Players).Count : Data.Players.FindAll(player => InMode(player, mode)).Count;

        public List<RosterSection> Sections(List<RosterPlayer> shown, RosterGrouping grouping)
        {
            var sections = new List<RosterSection>();
            foreach (RosterPlayer player in shown)
            {
                string name = SectionOf(player, grouping);
                RosterSection section = sections.Find(s => s.Name == name);
                if (section == null) sections.Add(section = new RosterSection(name, grouping == RosterGrouping.Side ? player.Faction : null, player.Side));
                section.Players.Add(player);
            }
            if (grouping == RosterGrouping.Side) sections.Sort((a, b) => a.Side.CompareTo(b.Side));
            else sections.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return sections;
        }

        public List<RosterSection> Regiments() => RegimentsOf(Shown());

        public List<RosterAction> ActionsFor(RosterPlayer player)
        {
            var actions = new List<RosterAction>();
            foreach (int index in player.Allowed)
            {
                if (index >= 0 && index < Data.Actions.Count) actions.Add(Data.Actions[index]);
            }
            return actions;
        }

        public bool Has(PlayerState chip) => _chips.Contains(chip);

        public bool IsFolded(string section) => _folded.Contains(section);

        public bool IsOpen(string regiment) => _open.Contains(regiment);

        // The view's confirm key for an action that asks twice (Kick, Ban), empty for one that acts at once.
        public string ConfirmKeyOf(RosterPlayer player, RosterAction action) => action.Confirm ? ConfirmKey(player, action) : string.Empty;

        public void SetMode(RosterMode mode) => Change(() => Mode = mode);

        public void SetSplit(bool split) => Change(() => Split = split);

        public void SetGrouping(RosterGrouping grouping) => Change(() => Grouping = grouping);

        public void SetSort(RosterSort sort) => Change(() => Sort = sort);

        public void SetSearch(string text) => Change(() =>
        {
            Search = text?.Trim() ?? string.Empty;
            _query = Search.Length > 0 ? PlayerSearch.Parse(Search) : null;
        });

        public void ToggleChip(PlayerState chip) => Change(() => Flip(_chips, chip));

        public void ToggleFold(string section) => Change(() => Flip(_folded, section));

        public void ToggleRegiment(string regiment) => Change(() => Flip(_open, regiment));

        public void Pick(int playerId) => Change(() =>
        {
            Picked = Picked == playerId ? NoPick : playerId;
            Writing = false;
        });

        // A message opens its field first; an action that asks twice has been confirmed in the view (ConfirmKeyOf).
        public void Run(RosterPlayer player, RosterAction action)
        {
            if (action.Form.Length > 0) FormAsked?.Invoke(action.Form, player.PlayerId, player.Name);
            else if (action.NeedsText) Change(() => Writing = true);
            else _panel.RunAction(new PanelAction { Text = action.For(player.PlayerId, string.Empty) });
        }

        public void SendMessage(RosterPlayer player, string text)
        {
            RosterAction message = Data.Actions.Find(action => action.NeedsText && action.Form.Length == 0);
            if (message == null || string.IsNullOrWhiteSpace(text)) return;

            Writing = false;
            _panel.RunAction(new PanelAction { Text = message.For(player.PlayerId, text.Trim()) });
        }

        // All commands: the Commands tab, acting on this player.
        public void OpenCommands(RosterPlayer player)
        {
            _panel.Finder.Pick(player.PlayerId, player.Name);
            PanelTab commands = _panel.Book.Visible().Find(tab => tab.Name == CommandsTab);
            if (commands != null) _panel.SelectTab(commands);
        }

        public static string ClassName(RosterPlayer player) => player.Spawn != null ? SearchWords.ClassName(player.Spawn.PlayerClass) : "Not spawned";

        public static string FactionName(RosterPlayer player) => player.Faction.HasValue ? FactionResolver.DisplayName(player.Faction.Value) : "No side";

        public static string RegimentOf(RosterPlayer player) => player.RegimentTag.Length > 0 ? player.RegimentTag : NoRegiment;

        private List<RosterPlayer> ShownIn(RosterMode mode)
        {
            List<RosterPlayer> shown = Data.Players.FindAll(player => InMode(player, mode) && PassesChips(player) && (_query == null || _query.Matches(player, player.Side)));
            shown.Sort(Compare);
            return shown;
        }

        private static bool InMode(RosterPlayer player, RosterMode mode) => mode switch
        {
            RosterMode.Players => player.Side != PlayerSide.None,
            RosterMode.Unspawned => player.Side == PlayerSide.None,
            _ => true,
        };

        // Both chips of a pair on, or both off, lets everyone through.
        private bool PassesChips(RosterPlayer player)
        {
            bool life = Has(PlayerState.Alive) == Has(PlayerState.Dead) || Has(PlayerState.Alive) == player.IsAlive;
            bool kind = Has(PlayerState.Human) == Has(PlayerState.Bot) || Has(PlayerState.Bot) == player.IsBot;
            return life && kind;
        }

        private int Compare(RosterPlayer a, RosterPlayer b)
        {
            int order = Sort switch
            {
                RosterSort.Name => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase),
                RosterSort.Class => string.CompareOrdinal(ClassName(a), ClassName(b)),
                RosterSort.Side => a.Side.CompareTo(b.Side),
                _ => 0,
            };
            return order != 0 ? order : a.PlayerId.CompareTo(b.PlayerId);
        }

        // The unspawned list has no sections.
        private string SectionOf(RosterPlayer player, RosterGrouping grouping) => Mode != RosterMode.Players ? string.Empty : grouping switch
        {
            RosterGrouping.Side => $"{player.Side}, {FactionName(player)}",
            RosterGrouping.Regiment => RegimentOf(player),
            RosterGrouping.Class => ClassName(player),
            _ => string.Empty,
        };

        private static List<RosterSection> RegimentsOf(List<RosterPlayer> players)
        {
            var regiments = new List<RosterSection>();
            foreach (RosterPlayer player in players)
            {
                string name = RegimentOf(player);
                RosterSection regiment = regiments.Find(r => r.Name == name);
                if (regiment == null) regiments.Add(regiment = new RosterSection(name, null, PlayerSide.None));
                regiment.Players.Add(player);
            }
            regiments.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return regiments;
        }

        private static void Flip<T>(HashSet<T> set, T item)
        {
            if (!set.Remove(item)) set.Add(item);
        }

        private string ConfirmKey(RosterPlayer player, RosterAction action) => $"players/{player.PlayerId}/{action.Label}";

        private void Change(Action change)
        {
            change();
            _panel.Refresh();
        }
    }
}
