using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Bans.View
{
    // Act on a player: who, warn, kick, mute or ban, how long, the reason and its details, then a preview of what the player sees.
    public sealed class BansForms
    {
        private const float LabelWidth = 96f;

        private static readonly (OrderKind Kind, string Label)[] KindLabels = { (OrderKind.Warn, "Warn"), (OrderKind.Kick, "Kick"), (OrderKind.Mute, "Mute"), (OrderKind.Ban, "Ban") };
        private static readonly string[] Scopes = { "chat", "voice", "both" };

        private readonly BansCells _cells;
        private readonly Widgets _w;
        private readonly Segments _segments;
        private readonly BansPresenter _presenter;

        public BansForms(BansCells cells, BansPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _segments = cells.Segments;
            _presenter = presenter;
        }

        private BansForm Form => _presenter.Form;

        public void Build(Transform column)
        {
            TextMeshProUGUI title = _w.Text(column, Form.ChangesBan ? "Change ban length" : "Act on a player", TextStyle.Heading);
            Widgets.Size(title.gameObject, 0f, Sizes.Control);
            Player(column);
            if (!Form.ChangesBan) _segments.Row(Labeled(column, "Action"), KindSpecs());
            if (Form.Kind == OrderKind.Mute) _segments.Row(Labeled(column, "Mutes"), ScopeSpecs());
            if (Form.Kind == OrderKind.Mute || Form.Kind == OrderKind.Ban) Length(column);
            Reason(column);
            Details(column);
            if (Form.Player?.Above == true)
            {
                _cells.Note(column, $"{Form.Player.Name} is at or above your rank, so you can't act on them.", TextStyle.Small.Colored(Palette.Gold));
                return;
            }
            _cells.Seen(column, Form.Player != null ? $"What {Form.Player.Name} sees" : "What the player sees", BansPreview.Of(Form, _presenter.Data.Rules, _presenter.Now));
            Notes(column);
            Actions(column);
        }

        private void Player(Transform column)
        {
            Transform control = Labeled(column, "Player");
            if (Form.Player != null)
            {
                _w.Chip(control, new ButtonSpec(Form.ChangesBan ? Form.Player.Name : $"{Form.Player.Name}  X", () => _presenter.EditForm(f => f.Player = f.ChangesBan ? f.Player : null), true), Segments.Height);
                return;
            }
            TMP_InputField find = _w.Field(control, "Name, id or AGS id, Enter", text => _presenter.EditForm(f => f.Find = text ?? string.Empty));
            find.SetTextWithoutNotify(Form.Find);
            foreach (FormPlayer match in _presenter.Matches(Form.Find)) Match(column, match);
            if (Form.Find.Length > 0 && _presenter.Matches(Form.Find).Count == 0) _cells.Note(column, "No one on the server or who left in the last 2 hours matches.", TextStyle.SmallDim);
        }

        private void Match(Transform column, FormPlayer player)
        {
            GameObject row = _cells.Line(column, "Match", Sizes.Row);
            _w.Clickable(row, Palette.Raised, () => _presenter.EditForm(f =>
            {
                f.Player = player;
                f.Find = string.Empty;
            }));
            _cells.Name(row.transform, new CellSpec(player.Name, 0f));
            _cells.Cell(row.transform, new CellSpec(player.PlayerId >= 0 ? $"id {player.PlayerId}" : "left", LabelWidth), TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight));
        }

        private List<ButtonSpec> KindSpecs()
        {
            var specs = new List<ButtonSpec>();
            foreach ((OrderKind kind, string label) in KindLabels)
            {
                if (_presenter.Kinds().Contains(kind)) specs.Add(new ButtonSpec(label, () => _presenter.SetKind(kind), Form.Kind == kind));
            }
            return specs;
        }

        private List<ButtonSpec> ScopeSpecs()
        {
            var specs = new List<ButtonSpec>();
            foreach (string scope in Scopes) specs.Add(new ButtonSpec(char.ToUpperInvariant(scope[0]) + scope.Substring(1), () => _presenter.EditForm(f => f.Scope = scope), Form.Scope == scope));
            return specs;
        }

        private void Length(Transform column)
        {
            List<string> lengths = _presenter.LengthsFor(Form.Kind);
            var choices = lengths.ConvertAll(word => new PanelChoice { Value = word, Label = LengthLabel(word) });
            _cells.Dropdown(Labeled(column, "Length"), new PopupRequest { Choices = choices, Current = Form.Length, Picked = word => _presenter.EditForm(f => f.Length = word) });
            if (!lengths.Contains(SanctionLength.Forever) && lengths.Count > 0) _cells.Note(column, $"Your group can give up to {LengthLabel(lengths[lengths.Count - 1]).ToLowerInvariant()}. Longer needs a higher rank.", TextStyle.SmallDim);
        }

        private void Reason(Transform column)
        {
            var choices = _presenter.Data.Rules.Reasons.ConvertAll(reason => new PanelChoice { Value = reason, Label = reason });
            if (Form.Reason.Length > 0 && !_presenter.Data.Rules.Reasons.Contains(Form.Reason)) choices.Insert(0, new PanelChoice { Value = Form.Reason, Label = Form.Reason });
            _cells.Dropdown(Labeled(column, "Reason"), new PopupRequest { Choices = choices, Current = Form.Reason, Picked = reason => _presenter.EditForm(f => f.Reason = reason) });
        }

        private void Details(Transform column)
        {
            TMP_InputField details = _w.Field(Labeled(column, "Details"), "Details for the player (optional)", text => _presenter.EditForm(f => f.Details = (text ?? string.Empty).Trim()));
            details.SetTextWithoutNotify(Form.Details);
        }

        private void Notes(Transform column)
        {
            if (Form.Kind == OrderKind.Ban && Form.Length == SanctionLength.Forever && _presenter.Data.Rules.Mirror) _cells.Note(column, "A permanent ban also goes in the game's ban list, so it holds even without XUI.", TextStyle.SmallDim);
            if (Form.Kind == OrderKind.Ban && Form.Player != null && Form.Player.PlayerId < 0) _cells.Note(column, $"{Form.Player.Name} left. The ban waits for them at their next join.", TextStyle.SmallDim);
            if (Form.Kind == OrderKind.Kick && Form.Player != null && Form.Player.PlayerId < 0) _cells.Note(column, $"{Form.Player.Name} left, so there is nobody to kick.", TextStyle.Small.Colored(Palette.Gold));
        }

        private void Actions(Transform column)
        {
            GameObject row = _w.Node("Buttons", column);
            _w.Row(row, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            string label = Form.ChangesBan ? "Change" : Label(Form.Kind);
            var go = new ButtonSpec(label, _presenter.Submit, true);
            Widgets.Arm(_w.Press(row.transform, go), go, _presenter.IsFormArmed);
            _w.Press(row.transform, new ButtonSpec("Cancel", _presenter.CloseForm));
        }

        private Transform Labeled(Transform column, string label) => _cells.Labeled(column, new CellSpec(label, LabelWidth), false);

        private static string LengthLabel(string word) => SanctionLength.TryParse(word, out TimeSpan length) ? SanctionLength.Text(length) : word;

        private static string Label(OrderKind kind)
        {
            foreach ((OrderKind k, string label) in KindLabels)
            {
                if (k == kind) return label;
            }
            return kind.ToString();
        }
    }
}
