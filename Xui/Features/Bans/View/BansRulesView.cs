using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Bans.View
{
    // Rules, for superadmins: the warning steps, the game's ban list, the appeal line and the form's reasons, staged and sent on Apply.
    public sealed class BansRulesView
    {
        private const float LabelWidth = 170f;
        // The mockup's gap between its two columns of rules.
        private const float PairGap = 28f;
        private const float NumberWidth = 60f;
        private const float BarHeight = 54f;
        private const int MaxWarnings = 20;
        private const int MaxDays = 365;

        private readonly BansCells _cells;
        private readonly Widgets _w;
        private readonly BansPresenter _presenter;

        public BansRulesView(BansCells cells, BansPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _presenter = presenter;
        }

        private BansRulesData Rules => _presenter.Data.Rules;

        public void Build(Transform screen)
        {
            GameObject area = _w.Node("Rules", screen);
            Widgets.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _w.Scroll(area, 0f);
            Transform column = scroll.content;
            _w.Column(column.gameObject, Sizes.Gap, Widgets.Even(Sizes.Pad));
            Warnings(column);
            Bans(column);
            Group(column, "Reasons shown in the form");
            Text(column, new RuleField("Reasons", RuleLines.Reasons, string.Join(", ", Rules.Reasons), "Teamkilling, Toxic chat, Mic spam"));
            _cells.Note(column, "Who may warn, kick, mute, ban, lift and see the tab and record is set per group in the Groups tab, under Bans. A restriction on Length caps how long a group may ban or mute.", TextStyle.SmallDim);
            Bar(screen);
        }

        private void Warnings(Transform column)
        {
            Group(column, "Warnings");
            Pair(column, half => Count(half, new RuleField("Kick at", RuleLines.KickAt, Number(Rules.KickAt), "warnings, 0 never", MaxWarnings)),
                half => Count(half, new RuleField("Ban at", RuleLines.BanAt, Number(Rules.BanAt), "warnings, 0 never", MaxWarnings)));
            Pair(column, Ladder, half => Count(half, new RuleField("Warnings last", RuleLines.WarningDays, Number(Rules.WarningDays), "days", MaxDays)));
        }

        private void Bans(Transform column)
        {
            Group(column, "Bans");
            Pair(column, Mirror, half => Text(half, new RuleField("Appeal line", RuleLines.Appeal, Rules.Appeal, "Appeal on our Discord, #appeals.")));
            Text(column, new RuleField("Game ban list file", RuleLines.GameList, Rules.GameList, "The -bannedPlayersFilePath the server starts with"));
        }

        private void Mirror(Transform half)
        {
            string current = Rules.Mirror ? "on" : "off";
            var mirror = new RuleField("Permanent to game list", RuleLines.Mirror, current, string.Empty);
            _w.Switch(Labeled(half, mirror), Value(mirror) == "on", on => _presenter.Stage(RuleLines.Mirror, on ? "on" : "off", current));
        }

        // Two rules side by side, as the mockup's grid has them.
        private void Pair(Transform column, Action<Transform> left, Action<Transform> right)
        {
            GameObject row = _w.Node("Pair", column);
            _w.Row(row, PairGap).childForceExpandHeight = false;
            left(Half(row.transform));
            right(Half(row.transform));
        }

        private Transform Half(Transform row)
        {
            GameObject half = _w.Node("Half", row);
            // Min and preferred widths of 0 over the contents' own, since a layout group gives each child at least its min before sharing the rest.
            // With both at 0 the halves split the row evenly whatever they hold, as the mockup's grid does.
            LayoutElement size = Widgets.Size(half, 0f, 0f);
            size.minWidth = 0f;
            size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
            _w.Column(half, 0f);
            return half.transform;
        }

        private void Count(Transform column, RuleField field)
        {
            Transform control = Labeled(column, field);
            Stepper(control, field);
            _cells.Cell(control, new CellSpec(field.Hint, 0f), TextStyle.SmallDim);
        }

        // The mockup's stepper: minus, a number box you can also type in, and plus, joined edge to edge.
        private void Stepper(Transform control, RuleField field)
        {
            int value = int.TryParse(Value(field), out int staged) ? staged : 0;
            GameObject stepper = _w.Node("Stepper", control);
            _w.Row(stepper, 0f);
            _w.Step(stepper.transform, "-", () => Stage(field, value - 1));
            TMP_InputField box = _w.Field(stepper.transform, string.Empty, text => Stage(field, int.TryParse(text, out int typed) ? typed : value));
            box.SetTextWithoutNotify(Number(value));
            box.contentType = TMP_InputField.ContentType.IntegerNumber;
            box.textComponent.alignment = TextAlignmentOptions.Center;
            Widgets.Size(box.gameObject, NumberWidth, Sizes.Control).flexibleWidth = 0f;
            _w.Step(stepper.transform, "+", () => Stage(field, value + 1));
        }

        private void Stage(RuleField field, int value) => _presenter.Stage(field.Rule, Number(Math.Max(0, Math.Min(field.Max, value))), field.Current);

        private void Ladder(Transform column)
        {
            var choices = new List<PanelChoice>();
            foreach (string word in SanctionLength.Common) choices.Add(new PanelChoice { Value = word, Label = SanctionLength.TryParse(word, out TimeSpan length) ? SanctionLength.Text(length) : word });
            var field = new RuleField("Warning ban length", RuleLines.LadderBan, Rules.LadderBan, string.Empty);
            _cells.Dropdown(Labeled(column, field), new PopupRequest { Choices = choices, Current = Value(field), Picked = word => _presenter.Stage(field.Rule, word, field.Current) });
        }

        private void Text(Transform column, RuleField field)
        {
            TMP_InputField input = _w.Field(Labeled(column, field), field.Hint, text => _presenter.Stage(field.Rule, (text ?? string.Empty).Trim(), field.Current));
            input.SetTextWithoutNotify(Value(field));
        }

        private void Bar(Transform screen)
        {
            GameObject bar = _cells.Line(screen, "Apply", BarHeight);
            _w.Edge(bar.transform, Palette.Line, Side.Top);
            int count = _presenter.Staged.Count;
            string waiting = count == 0 ? "No changes. Changes wait here until Apply." : $"{count} change{(count == 1 ? string.Empty : "s")} waiting";
            _cells.Cell(bar.transform, new CellSpec(waiting, 0f), TextStyle.SmallDim);
            _w.Press(bar.transform, new ButtonSpec(count == 0 ? "Apply" : $"Apply {count}", _presenter.ApplyRules, true));
            _w.Press(bar.transform, new ButtonSpec("Revert", _presenter.RevertRules));
        }

        private void Group(Transform column, string name)
        {
            TextMeshProUGUI title = _w.Text(column, name.ToUpperInvariant(), TextStyle.SmallDim.Strong());
            Widgets.Size(title.gameObject, 0f, Sizes.Row);
        }

        private Transform Labeled(Transform column, RuleField field) => _cells.Labeled(column, new CellSpec(field.Label, LabelWidth), _presenter.Staged.ContainsKey(field.Rule));

        private string Value(RuleField field) => _presenter.Staged.TryGetValue(field.Rule, out string staged) ? staged : field.Current;

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        // One rule's row: its label, rc rule name, the value the server holds, a placeholder or unit, and a count's highest value.
        private readonly struct RuleField
        {
            public RuleField(string label, string rule, string current, string hint, int max = 0)
            {
                Label = label;
                Rule = rule;
                Current = current;
                Hint = hint;
                Max = max;
            }

            public string Label { get; }
            public string Rule { get; }
            public string Current { get; }
            public string Hint { get; }
            public int Max { get; }
        }
    }
}
