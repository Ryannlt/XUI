using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Bans.View
{
    // The right column of the Bans tab: a picked row's details with its lift and record, or the Act on a player form.
    public sealed class BansSide
    {
        private const int RecordLines = 6;
        private const string LiftConfirmKey = "bans/lift/";

        private readonly BansCells _cells;
        private readonly Widgets _w;
        private readonly BansForms _form;
        private readonly BansPresenter _presenter;

        public BansSide(BansCells cells, BansPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _presenter = presenter;
            _form = new BansForms(cells, presenter);
        }

        public void Build(Transform column)
        {
            if (_presenter.Form != null) _form.Build(column);
            else if (_presenter.PickedRow() is BanRow row) Sanction(column, row);
            else if (_presenter.Picked.StartsWith(BansPresenter.WarningsKey, StringComparison.Ordinal)) Warnings(column, _presenter.Picked.Substring(BansPresenter.WarningsKey.Length));
            else if (_presenter.PickedRecord() is RecordRow record) Record(column, record);
        }

        private void Sanction(Transform column, BanRow row)
        {
            Heading(column, row.Name, Status(row));
            Facts(column, row.BackendId, SanctionFacts(row));
            if (row.IsActive && row.Kind == BanRowKind.Ban) _cells.Seen(column, "What they see when they try to join", BansPreview.Banned(row, _presenter.Data.Rules));
            if (row.IsActive) LiftOrLock(column, row);
            History(column, row.BackendId, row.Name);
        }

        private void Warnings(Transform column, string backendId)
        {
            WarningGroup group = _presenter.WarningGroups().Find(g => g.BackendId == backendId);
            if (group == null) return;

            BansRulesData rules = _presenter.Data.Rules;
            Heading(column, group.Name, $"{group.Active} active warnings{(rules.KickAt > 0 ? $" of {rules.KickAt} before a kick" : string.Empty)}");
            Facts(column, backendId, new List<(string, string)>());
            foreach (BanRow warning in group.Warnings) WarningLine(column, warning);
            if (_presenter.Data.May.Warn) Buttons(column, new ButtonSpec("Warn again", () => _presenter.OpenForm(OrderKind.Warn, _presenter.PlayerOf(group.Last)), true));
            History(column, backendId, group.Name);
        }

        private void Record(Transform column, RecordRow row)
        {
            Heading(column, $"{row.Action}: {row.Name}", $"{BansTime.Date(row.At)}, by {row.Actor} ({row.ActorGroup})");
            if (row.Detail.Length > 0) _cells.Note(column, row.Detail, TextStyle.Small);
            Facts(column, row.BackendId, new List<(string, string)>());
            History(column, row.BackendId, row.Name);
        }

        private void WarningLine(Transform column, BanRow warning)
        {
            GameObject line = _cells.Line(column, "Warning", Sizes.Control);
            string state = warning.IsActive ? string.Empty : warning.LiftedBy.Length > 0 ? " (taken back)" : " (expired)";
            _cells.Cell(line.transform, new CellSpec($"{warning.Reason}, by {warning.By}, {BansTime.Ago(_presenter.Now, warning.At)}{state}", 0f), TextStyle.SmallDim);
            if (warning.IsActive && warning.MayLift) LiftButton(line.transform, warning, "Remove");
        }

        private void LiftOrLock(Transform column, BanRow row)
        {
            if (!row.MayLift)
            {
                _cells.Note(column, Locked(row), TextStyle.Small.Colored(Palette.Gold));
                return;
            }
            GameObject buttons = ButtonRow(column);
            LiftButton(buttons.transform, row, row.Kind == BanRowKind.Mute ? "Unmute" : "Unban");
            if (row.Kind == BanRowKind.Ban && _presenter.Data.May.Ban) _w.Press(buttons.transform, new ButtonSpec("Change length", () => _presenter.ChangeLength(row)));
            if (row.InGameList) _cells.Note(column, "Unban also takes the line out of the game's ban list, which the game reads again within 5 seconds.", TextStyle.SmallDim);
        }

        private void LiftButton(Transform parent, BanRow row, string label)
        {
            string key = LiftConfirmKey + row.Kind + row.BackendId + row.At + row.Number;
            var spec = new ButtonSpec(label, () => _presenter.Lift(row, key));
            Widgets.Arm(_w.Press(parent, spec), spec, _presenter.IsArmed(key));
        }

        private void History(Transform column, string backendId, string name)
        {
            if (!_presenter.Data.May.Record) return;

            List<RecordRow> rows = _presenter.RecordOf(backendId);
            _cells.Note(column, rows.Count == 0 ? "Nothing on record." : $"Record, last {Math.Min(RecordLines, rows.Count)} of {rows.Count}", TextStyle.SmallDim);
            for (int i = rows.Count - 1; i >= Math.Max(0, rows.Count - RecordLines); i--)
            {
                RecordRow r = rows[i];
                _cells.Note(column, $"{BansTime.Short(_presenter.Now - BansTime.At(r.At))}  {r.Action}, {r.Actor}{(r.Detail.Length > 0 ? ": " + r.Detail : string.Empty)}", TextStyle.Small);
            }
            if (rows.Count > 0) Buttons(column, new ButtonSpec("Whole record", () => _presenter.ShowRecordOf(name)));
        }

        private void Heading(Transform column, string name, string status)
        {
            TextMeshProUGUI title = _w.Text(column, BansCells.Tagged(name), TextStyle.Heading);
            title.richText = true;
            Widgets.Size(title.gameObject, 0f, Sizes.Control);
            _cells.Note(column, status, TextStyle.SmallDim);
        }

        private void Facts(Transform column, string backendId, List<(string Key, string Value)> facts)
        {
            FormPlayer online = _presenter.Data.Players.Find(p => p.BackendId == backendId && p.PlayerId >= 0);
            facts.Insert(0, ("AGS id", backendId));
            facts.Add(("Now", online != null ? $"On the server, id {online.PlayerId}" : "Not on the server"));
            foreach ((string key, string value) in facts) _cells.Note(column, $"{key}: {value}", TextStyle.Small);
        }

        private List<(string, string)> SanctionFacts(BanRow row)
        {
            var facts = new List<(string, string)>();
            if (row.SteamId.Length > 0) facts.Add(("Steam id", row.SteamId));
            if (row.Kind == BanRowKind.GameList) return facts;

            facts.Add(("Reason", row.Details.Length > 0 ? $"{row.Reason}: {row.Details}" : row.Reason));
            facts.Add(("By", $"{row.By} ({row.ByGroup})"));
            facts.Add(("Given", BansTime.Date(row.At)));
            if (row.Kind != BanRowKind.Warning) facts.Add(("Length", row.Length <= 0 ? "Permanent" : SanctionLength.Text(TimeSpan.FromSeconds(row.Length))));
            if (row.Kind == BanRowKind.Ban) facts.Add(("Game list", row.InGameList ? "Yes, so the game refuses them at connect" : "No, XUI kicks them at each join"));
            if (!row.IsActive && row.LiftedBy.Length > 0) facts.Add(("Lifted by", row.LiftedBy));
            return facts;
        }

        private string Status(BanRow row)
        {
            if (row.Kind == BanRowKind.GameList) return "In the game's ban list only";
            if (!row.IsActive) return BansTime.Ends(_presenter.Now, row);

            string what = row.Kind == BanRowKind.Mute ? $"{BansPreview.Scope(row.Scope)} muted" : "Banned";
            return row.Length <= 0 ? $"{what} for good" : $"{what}, ends {BansTime.Ends(_presenter.Now, row)}";
        }

        private static string Locked(BanRow row) =>
            row.Kind == BanRowKind.GameList ? "Only superadmins edit the game's ban list." : $"Given by {row.By}, a {row.ByGroup}. Only a higher rank can lift it.";

        private void Buttons(Transform column, ButtonSpec spec) => _w.Press(ButtonRow(column).transform, spec);

        private GameObject ButtonRow(Transform column)
        {
            GameObject row = _w.Node("Buttons", column);
            _w.Row(row, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }
    }
}
