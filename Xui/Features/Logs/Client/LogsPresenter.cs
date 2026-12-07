using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Logs.Client
{
    // The Logs tab's state on the client: the mode, round, search, chips, the picked row and Live or Paused, read from the page the server sent.
    // Every action is an rc line sent through the panel, so the server checks it as it would a typed rc.
    public sealed class LogsPresenter
    {
        private readonly PanelPresenter _panel;
        private readonly Action<string, int, string> _askForm;
        private readonly HashSet<LogChip> _off = new() { LogChip.TeamkillsOnly, LogChip.Bots, LogChip.FlaggedOnly };
        private readonly Dictionary<string, string> _staged = new(StringComparer.OrdinalIgnoreCase);
        private string _readData;
        private string _heldData;

        public LogsPresenter(PanelPresenter panel, Action<string, int, string> askForm)
        {
            _panel = panel;
            _askForm = askForm;
        }

        public LogsData Data { get; private set; } = new();

        public LogMode Mode => Data.Mode;

        public string Search { get; private set; } = string.Empty;

        public string Picked { get; private set; } = string.Empty;

        public bool IsLive { get; private set; } = true;

        public IReadOnlyDictionary<string, string> Staged => _staged;

        public DateTime Now => LogsCodec.FromUnix(Data.Now);

        // While Paused, new rows wait until Live again, unless the viewer asked for another mode or round.
        public void Show(PanelPage page)
        {
            if (page.Data == _readData) return;

            LogsData data = LogsCodec.Read(page.Data);
            if (!IsLive && data.Mode == Data.Mode && data.Scope == Data.Scope && data.Mode != LogMode.Files)
            {
                _heldData = page.Data;
                return;
            }
            Apply(page.Data, data);
        }

        public List<LogMode> Modes()
        {
            var modes = new List<LogMode>();
            if (Data.May.Logs) modes.Add(LogMode.Kills);
            if (Data.May.Logs) modes.Add(LogMode.Damage);
            if (Data.May.Chat) modes.Add(LogMode.Chat);
            if (Data.May.Logs) modes.AddRange(new[] { LogMode.Joins, LogMode.Admin, LogMode.Rounds });
            if (Data.May.Files) modes.Add(LogMode.Files);
            if (Data.May.Setup) modes.Add(LogMode.Setup);
            return modes;
        }

        // Rows the chips and search let through, newest first as the server sent them.
        public List<LogRow> Shown() => Data.Rows.FindAll(row => LogFilters.Passes(row, Mode, _off) && LogFilters.Matches(row, Search));

        public bool Has(LogChip chip) => !_off.Contains(chip);

        public static string KeyOf(LogRow row) => $"{(int)row.Kind}|{LogsCodec.Unix(row.At)}|{row.Actor.Id}|{row.Target.Id}|{row.Text}";

        public LogRow PickedRow() => Picked.Length == 0 ? null : Data.Rows.Find(row => KeyOf(row) == Picked);

        public bool May(LogPerson person, LogAction action) =>
            person.Id >= 0 && Data.Targets.Exists(t => t.PlayerId == person.Id && t.BackendId == person.BackendId && t.May(action));

        public bool IsArmed(string key) => _panel.IsArmed(key);

        public void SetMode(LogMode mode) => Ask($"admin logs view {mode.ToString().ToLowerInvariant()} {ScopeWord(Data.Scope)}");

        public void SetScope(string scope) => Ask($"admin logs view {Mode.ToString().ToLowerInvariant()} {ScopeWord(scope)}");

        public void ReadFile(string source, int page) => Ask($"admin logfiles {source} {page + 1}");

        public void SetSearch(string text) => Change(() => Search = text?.Trim() ?? string.Empty);

        public void ToggleChip(LogChip chip) => Change(() =>
        {
            if (!_off.Remove(chip)) _off.Add(chip);
            Picked = string.Empty;
        });

        public void ToggleLive() => Change(() =>
        {
            IsLive = !IsLive;
            if (IsLive && _heldData != null) Apply(_heldData, LogsCodec.Read(_heldData));
        });

        public void Pick(string key) => Change(() =>
        {
            Picked = Picked == key ? string.Empty : key;
        });

        // A button on a row: runs at once, or asks twice first.
        public void Run(string key, string text, bool confirm)
        {
            if (confirm && !_panel.PressConfirm(key)) _panel.Refresh();
            else _panel.RunAction(new PanelAction { Text = text });
        }

        public void OpenBanForm(LogPerson person) => _askForm("ban", person.Id, person.Name);

        public void Stage(string rule, string value, string current) => Change(() =>
        {
            if (value == current) _staged.Remove(rule);
            else _staged[rule] = value;
        });

        public void Revert() => Change(_staged.Clear);

        // Every staged rule in one run, one rc line per rule, so the rate cap sees a single message.
        public void Apply()
        {
            if (_staged.Count == 0) return;

            var parts = new List<string>();
            foreach (KeyValuePair<string, string> rule in _staged) parts.Add($"admin logs set {rule.Key} {rule.Value}");
            _staged.Clear();
            _panel.RunAction(new PanelAction { Text = string.Join("; ", parts) });
        }

        public void Refresh() => _panel.Refresh();

        private void Apply(string text, LogsData data)
        {
            _readData = text;
            _heldData = null;
            Data = data;
            if (PickedRow() == null) Picked = string.Empty;
        }

        private void Ask(string text)
        {
            Picked = string.Empty;
            _heldData = null;
            _panel.RunAction(new PanelAction { Text = text });
        }

        private static string ScopeWord(string scope) => string.IsNullOrEmpty(scope) ? "now" : scope;

        private void Change(Action change)
        {
            change();
            _panel.Refresh();
        }
    }
}
