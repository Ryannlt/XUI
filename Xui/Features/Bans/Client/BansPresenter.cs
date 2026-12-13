using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Bans.Client
{
    // Every action is an rc admin line sent through the panel, so the server checks it as it would a typed rc.
    public sealed class BansPresenter
    {
        public const int MaxMatches = 8;
        private const string BansTab = "Bans";
        public const string WarningsKey = "w";

        private readonly PanelPresenter _panel;
        private readonly HashSet<BansChip> _chips = new() { BansChip.Xui, BansChip.GameList };
        private readonly HashSet<RecordCategory> _categories = new((RecordCategory[])Enum.GetValues(typeof(RecordCategory)));
        private readonly StagedChanges _staged = new();
        private string _readData;

        public BansPresenter(PanelPresenter panel)
        {
            _panel = panel;
        }

        public BansData Data { get; private set; } = new();

        public BansMode Mode { get; private set; }

        public string Search { get; private set; } = string.Empty;

        // A row's key from Rows, Warnings or Record; empty when none is picked.
        public string Picked { get; private set; } = string.Empty;

        // Null while closed.
        public BansForm Form { get; private set; }

        public IReadOnlyDictionary<string, string> Staged => _staged.All;

        public DateTime Now => DateTime.UnixEpoch.AddSeconds(Data.Now);

        public bool MayAct => Data.May.Warn || Data.May.Kick || Data.May.Mute || Data.May.Ban;

        // Read again only when the server sent new data, so picks survive a redraw.
        public void Show(PanelPage page)
        {
            if (page.Data == _readData) return;

            _readData = page.Data;
            Data = BansCodec.Read(page.Data);
            if (Mode == BansMode.Rules && !Data.May.Rules) Mode = BansMode.Bans;
            if (Mode == BansMode.Record && !Data.May.Record) Mode = BansMode.Bans;
            if (Picked.Length > 0 && !StillThere(Picked)) Picked = string.Empty;
            if (Form?.Player != null) Form.Player = Current(Form.Player);
            _staged.Settle((rule, value) => value == RuleNow(rule));
        }

        // Player ids are reused, so a form left open while its player goes would otherwise land on whoever joins next.
        private FormPlayer Current(FormPlayer player)
        {
            if (player.BackendId.Length == 0) return Data.Players.Find(p => p.PlayerId == player.PlayerId && p.Name == player.Name) ?? player;

            List<FormPlayer> same = Data.Players.FindAll(p => p.BackendId == player.BackendId);
            if (same.Count == 0) return new FormPlayer { BackendId = player.BackendId, Name = player.Name, Above = player.Above };
            return same.Find(p => p.PlayerId == player.PlayerId) ?? same[0];
        }

        // Rows are picked by what they are, not their place, so a page that adds or drops rows never moves the pick.
        public static string KeyOf(BanRow row) => $"r{(int)row.Kind}|{row.BackendId}|{row.At}|{row.Scope}|{row.Number}";

        public static string KeyOf(RecordRow row) => $"c{row.At}|{row.BackendId}|{row.Actor}|{row.Action}";

        public BanRow PickedRow() => Data.Rows.Find(row => KeyOf(row) == Picked);

        public RecordRow PickedRecord() => Data.Record.Find(row => KeyOf(row) == Picked);

        private bool StillThere(string key) =>
            key.StartsWith(WarningsKey, StringComparison.Ordinal) ? Data.Rows.Exists(r => r.Kind == BanRowKind.Warning && WarningsKey + r.BackendId == key) : PickedRow() != null || PickedRecord() != null;

        public int CountIn(BansMode mode) => mode switch
        {
            BansMode.Bans => Data.Rows.FindAll(r => (r.Kind == BanRowKind.Ban || r.Kind == BanRowKind.GameList) && r.IsActive).Count,
            BansMode.Mutes => Data.Rows.FindAll(r => r.Kind == BanRowKind.Mute && r.IsActive).Count,
            BansMode.Warnings => WarningGroups().FindAll(g => g.Active > 0).Count,
            _ => -1,
        };

        public List<BansMode> Modes()
        {
            var modes = new List<BansMode> { BansMode.Bans, BansMode.Mutes, BansMode.Warnings };
            if (Data.May.Record) modes.Add(BansMode.Record);
            if (Data.May.Rules) modes.Add(BansMode.Rules);
            return modes;
        }

        // Newest first.
        public List<BanRow> Shown(BanRowKind kind)
        {
            var shown = new List<BanRow>();
            for (int i = Data.Rows.Count - 1; i >= 0; i--)
            {
                BanRow row = Data.Rows[i];
                if (InList(row, kind) && Matches(row.Name, row.BackendId, row.SteamId)) shown.Add(row);
            }
            return shown;
        }

        public List<WarningGroup> WarningGroups()
        {
            var groups = new List<WarningGroup>();
            foreach (BanRow row in Data.Rows)
            {
                if (row.Kind != BanRowKind.Warning || !Matches(row.Name, row.BackendId, row.SteamId)) continue;

                WarningGroup group = groups.Find(g => g.BackendId == row.BackendId);
                if (group == null) groups.Add(group = new WarningGroup(row.BackendId, row.Name));
                group.Warnings.Add(row);
            }
            groups.Sort((a, b) => b.Last.At.CompareTo(a.Last.At));
            return groups;
        }

        public List<RecordRow> ShownRecord()
        {
            var shown = new List<RecordRow>();
            for (int i = Data.Record.Count - 1; i >= 0; i--)
            {
                RecordRow row = Data.Record[i];
                if (_categories.Contains(row.Category) && (Matches(row.Name, row.BackendId, string.Empty) || Has(row.Actor) || Has(row.Action))) shown.Add(row);
            }
            return shown;
        }

        public List<RecordRow> RecordOf(string backendId) => Data.Record.FindAll(r => r.BackendId == backendId);

        public bool Has(BansChip chip) => _chips.Contains(chip);

        public bool Has(RecordCategory category) => _categories.Contains(category);

        public void SetMode(BansMode mode) => Change(() =>
        {
            Mode = mode;
            Picked = string.Empty;
            Form = null;
        });

        public void SetSearch(string text) => Change(() => Search = text?.Trim() ?? string.Empty);

        public void ToggleChip(BansChip chip) => Change(() => Flip(_chips, chip));

        public void ToggleCategory(RecordCategory category) => Change(() => Flip(_categories, category));

        public void Pick(string key) => Change(() =>
        {
            Picked = Picked == key ? string.Empty : key;
            Form = null;
        });

        public void ShowRecordOf(string name) => Change(() =>
        {
            Mode = BansMode.Record;
            Search = name;
            Picked = string.Empty;
        });

        public void OpenForm(OrderKind kind, FormPlayer player) => Change(() =>
        {
            Picked = string.Empty;
            Form = new BansForm { Kind = kind, Player = player, Length = DefaultLength(kind) };
        });

        public void OpenFromPlayers(string word, int playerId, string name)
        {
            if (!Enum.TryParse(word, true, out OrderKind kind)) return;

            OpenForm(kind, Data.Players.Find(p => p.PlayerId == playerId) ?? new FormPlayer { PlayerId = playerId, Name = name });
            PanelTab bans = _panel.Book.Visible().Find(tab => tab.Name == BansTab);
            if (bans != null) _panel.SelectTab(bans);
        }

        public void ChangeLength(BanRow ban) => Change(() =>
        {
            Picked = string.Empty;
            Form = new BansForm { Kind = OrderKind.Ban, Player = PlayerOf(ban), Length = DefaultLength(OrderKind.Ban), Reason = ban.Reason, Details = ban.Details, ChangesBan = true };
        });

        public void CloseForm() => Change(() => Form = null);

        public void EditForm(Action<BansForm> edit) => Change(() =>
        {
            if (Form != null) edit(Form);
        });

        public void SetKind(OrderKind kind) => EditForm(form =>
        {
            form.Kind = kind;
            if (!LengthsFor(kind).Contains(form.Length)) form.Length = DefaultLength(kind);
        });

        public List<FormPlayer> Matches(string text)
        {
            string folded = TextFold.Fold(text);
            if (folded.Length == 0) return new List<FormPlayer>();

            List<FormPlayer> found = Data.Players.FindAll(p => TextFold.Fold(p.Name).Contains(folded) || p.PlayerId.ToString() == text.Trim() || p.BackendId.StartsWith(text.Trim(), StringComparison.OrdinalIgnoreCase));
            return found.GetRange(0, Math.Min(MaxMatches, found.Count));
        }

        public List<string> LengthsFor(OrderKind kind) => kind == OrderKind.Mute ? Data.May.MuteLengths : kind == OrderKind.Ban ? Data.May.BanLengths : new List<string>();

        public List<OrderKind> Kinds()
        {
            var kinds = new List<OrderKind>();
            if (Data.May.Warn) kinds.Add(OrderKind.Warn);
            if (Data.May.Kick) kinds.Add(OrderKind.Kick);
            if (Data.May.Mute) kinds.Add(OrderKind.Mute);
            if (Data.May.Ban) kinds.Add(OrderKind.Ban);
            return kinds;
        }

        // Empty when the form is ready to send, else what is missing.
        public string Missing()
        {
            if (Form?.Player == null) return "Pick a player first. Type a name in Player.";
            if (Form.Reason.Length == 0) return "Pick a reason. The player sees it.";

            return Form.Player.Above ? $"{Form.Player.Name} is at or above your rank, so you can't act on them." : string.Empty;
        }

        public void Submit()
        {
            string missing = Missing();
            if (missing.Length > 0)
            {
                _panel.ShowRefusal(missing);
                return;
            }
            string text = BansRunText.Order(Form);
            Form = null;
            _panel.RunAction(new PanelAction { Text = text });
        }

        // A ban or kick asks twice once the form is complete; an incomplete one is refused on the first press, never armed.
        public string SubmitConfirmKey => (Form?.Kind == OrderKind.Ban || Form?.Kind == OrderKind.Kick) && Missing().Length == 0 ? FormKey : string.Empty;

        // The view asks twice.
        public void Lift(BanRow row) => _panel.RunAction(new PanelAction { Text = BansRunText.Lift(row) });

        // A rule as the server holds it, written as rc admin bans set takes it.
        public string RuleNow(string rule) => rule switch
        {
            RuleLines.KickAt => NumberText.Of(Data.Rules.KickAt),
            RuleLines.BanAt => NumberText.Of(Data.Rules.BanAt),
            RuleLines.WarningDays => NumberText.Of(Data.Rules.WarningDays),
            RuleLines.LadderBan => Data.Rules.LadderBan,
            RuleLines.Mirror => Data.Rules.Mirror ? "on" : "off",
            RuleLines.Appeal => Data.Rules.Appeal,
            RuleLines.GameList => Data.Rules.GameList,
            RuleLines.Reasons => string.Join(", ", Data.Rules.Reasons),
            _ => string.Empty,
        };

        public void Stage(string rule, string value, string current) => Change(() =>
        {
            if (value == current) _staged.Remove(rule);
            else _staged.Set(rule, value);
        });

        public void ApplyRules()
        {
            if (_staged.Count == 0) return;

            List<KeyValuePair<string, string>> sent = _staged.Take();
            _panel.RunStaged(BansRunText.Rules(sent), () => _staged.PutBack(sent));
        }

        public void RevertRules() => Change(_staged.Clear);

        // One account can be on twice (two local clients share an AGS id), so the copy the viewer may act on comes first.
        public FormPlayer PlayerOf(BanRow row) =>
            Data.Players.Find(p => p.BackendId == row.BackendId && !p.Above)
            ?? Data.Players.Find(p => p.BackendId == row.BackendId)
            ?? new FormPlayer { BackendId = row.BackendId, Name = row.Name };

        private string FormKey => $"bans/form/{Form?.Kind}";

        private string DefaultLength(OrderKind kind)
        {
            List<string> lengths = LengthsFor(kind);
            string usual = kind == OrderKind.Mute ? "1h" : "1d";
            return lengths.Contains(usual) ? usual : lengths.Count > 0 ? lengths[lengths.Count - 1] : string.Empty;
        }

        private bool InList(BanRow row, BanRowKind kind)
        {
            if (kind == BanRowKind.Mute) return row.Kind == BanRowKind.Mute && (row.IsActive || Has(BansChip.Ended));
            if (row.Kind == BanRowKind.GameList) return Has(BansChip.GameList);
            if (row.Kind != BanRowKind.Ban) return false;

            return row.IsActive ? Has(BansChip.Xui) || (row.InGameList && Has(BansChip.GameList)) : Has(BansChip.Ended);
        }

        private bool Matches(string name, string backendId, string steamId)
        {
            if (Search.Length == 0) return true;

            return Has(name) || backendId.StartsWith(Search, StringComparison.OrdinalIgnoreCase) || (steamId.Length > 0 && steamId.StartsWith(Search, StringComparison.Ordinal));
        }

        private bool Has(string text) => TextFold.Fold(text).Contains(TextFold.Fold(Search));

        private static void Flip<T>(HashSet<T> set, T item)
        {
            if (!set.Remove(item)) set.Add(item);
        }

        private void Change(Action change)
        {
            change();
            _panel.Refresh();
        }
    }
}
