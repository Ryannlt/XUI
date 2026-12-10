using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Bans.View
{
    // Act on a player: who, warn, kick, mute or ban, how long, the reason and its details, then a preview of what the player sees.
    public sealed class BansForms
    {
        private const float LabelWidth = 96f;

        private static readonly (OrderKind Kind, string Label)[] KindLabels = { (OrderKind.Warn, "Warn"), (OrderKind.Kick, "Kick"), (OrderKind.Mute, "Mute"), (OrderKind.Ban, "Ban") };
        private static readonly string[] Scopes = { "chat", "voice", "both" };

        private readonly UiKit _kit;
        private readonly BansPresenter _presenter;

        public BansForms(UiKit kit, BansPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
        }

        private BansForm Form => _presenter.Form;

        public void Build(Transform column)
        {
            TextMeshProUGUI title = _kit.Parts.Text(column, Form.ChangesBan ? "Change ban length" : "Act on a player", TextStyle.Heading);
            KitParts.Size(title.gameObject, 0f, Sizes.Control);
            Player(column);
            if (!Form.ChangesBan) _kit.Choices.Segments(Labeled(column, "Action"), KindSpecs());
            if (Form.Kind == OrderKind.Mute) _kit.Choices.Segments(Labeled(column, "Mutes"), ScopeSpecs());
            if (Form.Kind == OrderKind.Mute || Form.Kind == OrderKind.Ban) Length(column);
            Reason(column);
            Details(column);
            if (Form.Player?.Above == true)
            {
                _kit.Frames.Note(column, $"{Form.Player.Name} is at or above your rank, so you can't act on them.", TextStyle.Small);
                return;
            }
            _kit.Frames.Panel(column, Form.Player != null ? $"What {Form.Player.Name} sees" : "What the player sees", BansPreview.Of(Form, _presenter.Data.Rules, _presenter.Now));
            Notes(column);
            Actions(column);
        }

        private void Player(Transform column)
        {
            Transform control = Labeled(column, "Player");
            if (Form.Player != null)
            {
                Action drop = Form.ChangesBan ? null : () => _presenter.EditForm(f => f.Player = null);
                if (drop != null) _kit.Choices.Taken(control, Form.Player.Name, drop);
                else _kit.Parts.Text(control, Form.Player.Name, TextStyle.Body);
                return;
            }
            _kit.Fields.Text(control, new FieldSpec(Form.Find, "Name, id or AGS id, Enter"), text => _presenter.EditForm(f => f.Find = text ?? string.Empty));
            foreach (FormPlayer match in _presenter.Matches(Form.Find)) Match(column, match);
            if (Form.Find.Length > 0 && _presenter.Matches(Form.Find).Count == 0) _kit.Frames.Note(column, "No one on the server or who left in the last 2 hours matches.", TextStyle.SmallDim);
        }

        private void Match(Transform column, FormPlayer player)
        {
            GameObject row = _kit.Tables.Line(column, Sizes.Row, "Match");
            _kit.Tables.Pickable(row, false, () => _presenter.EditForm(f =>
            {
                f.Player = player;
                f.Find = string.Empty;
            }));
            _kit.Tables.Name(row.transform, new CellSpec(player.Name, 0f, TextStyle.Small));
            _kit.Tables.Cell(row.transform, new CellSpec(player.PlayerId >= 0 ? $"id {player.PlayerId}" : "left", LabelWidth, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Right)));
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
            _kit.Choices.Dropdown(Labeled(column, "Length"), new PopupRequest { Choices = choices, Current = Form.Length, Picked = word => _presenter.EditForm(f => f.Length = word) });
            if (!lengths.Contains(SanctionLength.Forever) && lengths.Count > 0) _kit.Frames.Note(column, $"Your group can give up to {LengthLabel(lengths[lengths.Count - 1]).ToLowerInvariant()}. Longer needs a higher rank.", TextStyle.SmallDim);
        }

        private void Reason(Transform column)
        {
            var choices = _presenter.Data.Rules.Reasons.ConvertAll(reason => new PanelChoice { Value = reason, Label = reason });
            if (Form.Reason.Length > 0 && !_presenter.Data.Rules.Reasons.Contains(Form.Reason)) choices.Insert(0, new PanelChoice { Value = Form.Reason, Label = Form.Reason });
            _kit.Choices.Dropdown(Labeled(column, "Reason"), new PopupRequest { Choices = choices, Current = Form.Reason, Picked = reason => _presenter.EditForm(f => f.Reason = reason) });
        }

        private void Details(Transform column) =>
            _kit.Fields.Text(Labeled(column, "Details"), new FieldSpec(Form.Details, "Details for the player (optional)"), text => _presenter.EditForm(f => f.Details = (text ?? string.Empty).Trim()));

        private void Notes(Transform column)
        {
            if (Form.Kind == OrderKind.Ban && Form.Length == SanctionLength.Forever && _presenter.Data.Rules.Mirror) _kit.Frames.Note(column, "A permanent ban also goes in the game's ban list, so it holds even without XUI.", TextStyle.SmallDim);
            if (Form.Kind == OrderKind.Ban && Form.Player != null && Form.Player.PlayerId < 0) _kit.Frames.Note(column, $"{Form.Player.Name} left. The ban waits for them at their next join.", TextStyle.SmallDim);
            if (Form.Kind == OrderKind.Kick && Form.Player != null && Form.Player.PlayerId < 0) _kit.Frames.Note(column, $"{Form.Player.Name} left, so there is nobody to kick.", TextStyle.Small);
        }

        private void Actions(Transform column)
        {
            Transform row = _kit.Frames.ButtonRow(column);
            string label = Form.ChangesBan ? "Change" : Label(Form.Kind);
            _kit.Buttons.Press(row, new ButtonSpec(label, _presenter.Submit, true, _presenter.SubmitConfirmKey));
            _kit.Buttons.Press(row, new ButtonSpec("Cancel", _presenter.CloseForm));
        }

        private Transform Labeled(Transform column, string label) => _kit.Frames.Labeled(column, new LabelSpec(label, LabelWidth));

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
