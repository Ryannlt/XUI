using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Logs.View
{
    // Setup, for superadmins: what the panel keeps, what goes in XUI's day files, the marks, the chat echo and the game's own log files, staged and sent on Apply.
    public sealed class LogsSetupView
    {
        private const float LabelWidth = 170f;
        private const float PairGap = 28f;
        private const int PerLine = 2;
        private const float NumberWidth = 64f;
        private const float BarHeight = 54f;
        private const int Pad = 16;

        private readonly LogsKit _kit;
        private readonly Widgets _w;
        private readonly LogsPresenter _presenter;

        public LogsSetupView(LogsKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _w = kit.W;
            _presenter = presenter;
        }

        public ScrollRect Build(Transform screen)
        {
            GameObject area = _w.Node("Setup", screen);
            Widgets.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _w.Scroll(area, 0f);
            Transform column = scroll.content;
            _w.Column(column.gameObject, Sizes.Gap, Widgets.Even(Pad));
            Kept(column);
            Written(column);
            Marks(column);
            Files(column);
            _kit.Note(column, "Groups get each log in the Groups tab, under Logs: see logs (kills, damage, joins, admin and rounds), chat log and log files. By default moderators see every log but the server's files. IPs never show in the panel.", TextStyle.SmallDim);
            Bar(screen);
            return scroll;
        }

        private void Kept(Transform column)
        {
            Group(column, "Kept for the panel");
            Pairs(column, new List<Action<Transform>>
            {
                half => Count(half, new SetupRow("Rounds kept", LogRules.RoundsKept, "rounds")),
                half => Count(half, new SetupRow("Damage kept", LogRules.DamageMinutes, "minutes")),
            });
        }

        private void Written(Transform column)
        {
            Group(column, "XUI's day files, in XUI/logs");
            var writes = new List<Action<Transform>>();
            foreach (LogKind kind in LogRules.WrittenKinds) writes.Add(half => Switch(half, $"Write {Name(kind)}", LogRules.WritePrefix + kind.ToString().ToLowerInvariant()));
            writes.Add(half => Count(half, new SetupRow("Keep day files", LogRules.KeepDays, "days")));
            Pairs(column, writes);
            _kit.Note(column, "Chat and admin use skip XUI's file while the game's own chat or admin file is set below, so nothing is written twice. Day files older than Keep day files are deleted at each map load, and 0 keeps them all.", TextStyle.SmallDim);
        }

        private void Marks(Transform column)
        {
            Group(column, "Marks");
            Pairs(column, new List<Action<Transform>>
            {
                half => Count(half, new SetupRow("Melee window", LogRules.MeleeWindow, "seconds")),
                half => Count(half, new SetupRow("Melee chain", LogRules.MeleeChain, "meters")),
                half => Switch(half, "Multicharge check", LogRules.Multicharge),
                half => Count(half, new SetupRow("Riders needed", LogRules.Riders, "riders")),
                half => Count(half, new SetupRow("Compass range", LogRules.Compass, "meters")),
            });
        }

        private void Files(Transform column)
        {
            Group(column, "The game's own log files, as the server's launch line names them");
            Text(column, new SetupRow("Host config name", LogRules.HostConfig, "As in output_<name>.txt; XUI then finds holdfastnaw-dedicated's logs"));
            foreach (GameLog log in (GameLog[])Enum.GetValues(typeof(GameLog))) Path(column, log);
        }

        // Rules two to a line, as the mockup's grid has them; an odd one out takes the left half.
        private void Pairs(Transform column, List<Action<Transform>> rules)
        {
            for (int i = 0; i < rules.Count; i += PerLine)
            {
                GameObject row = _w.Node("Pair", column);
                _w.Row(row, PairGap).childForceExpandHeight = false;
                rules[i](Half(row.transform));
                Transform right = Half(row.transform);
                if (i + 1 < rules.Count) rules[i + 1](right);
            }
        }

        // Min and preferred widths of 0, so the halves split the line evenly whatever they hold.
        private Transform Half(Transform row)
        {
            GameObject half = _w.Node("Half", row);
            LayoutElement size = Widgets.Size(half, 0f, 0f);
            size.minWidth = 0f;
            size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
            _w.Column(half, 0f);
            return half.transform;
        }

        private void Count(Transform column, SetupRow setup)
        {
            string rule = setup.Rule;
            Transform control = Labeled(column, setup.Label, rule);
            int value = int.TryParse(Value(rule), out int number) ? number : 0;
            GameObject stepper = _w.Node("Stepper", control);
            _w.Row(stepper, 0f);
            _w.Step(stepper.transform, "-", () => Stage(rule, value - 1));
            TMP_InputField box = _w.Field(stepper.transform, string.Empty, text => Stage(rule, int.TryParse(text, out int typed) ? typed : value));
            box.SetTextWithoutNotify(value.ToString(CultureInfo.InvariantCulture));
            box.contentType = TMP_InputField.ContentType.IntegerNumber;
            box.textComponent.alignment = TextAlignmentOptions.Center;
            Widgets.Size(box.gameObject, NumberWidth, Sizes.Control).flexibleWidth = 0f;
            _w.Step(stepper.transform, "+", () => Stage(rule, value + 1));
            _kit.Cell(control, setup.Unit, 0f, TextStyle.SmallDim);
        }

        // The server keeps each number in its range and says so on Apply.
        private void Stage(string rule, int value) => _presenter.Stage(rule, Math.Max(0, value).ToString(CultureInfo.InvariantCulture), Current(rule));

        private void Switch(Transform column, string label, string rule)
        {
            bool on = Value(rule) == "on";
            _w.Switch(Labeled(column, label, rule), on, now => _presenter.Stage(rule, now ? "on" : "off", Current(rule)));
        }

        private void Path(Transform column, GameLog log) =>
            Text(column, new SetupRow($"{log} log", LogRules.FilePrefix + log.ToString().ToLowerInvariant(), $"The server's {Argument(log)} path"));

        // A text rule; the row's Unit is the field's placeholder.
        private void Text(Transform column, SetupRow setup)
        {
            string rule = setup.Rule;
            TMP_InputField input = _w.Field(Labeled(column, setup.Label, rule), setup.Unit, text => _presenter.Stage(rule, (text ?? string.Empty).Trim(), Current(rule)));
            input.SetTextWithoutNotify(Value(rule));
        }

        public static string Argument(GameLog log) => log switch
        {
            GameLog.Output => "-logFile",
            GameLog.Chat => "-chatLogFilePath",
            GameLog.Admin => "-adminCommandsLogFilePath",
            GameLog.Players => "-playersLogFilePath",
            _ => "-scoreboardLogFilePath",
        };

        private void Bar(Transform screen)
        {
            GameObject bar = _kit.Line(screen, "Apply", BarHeight);
            _w.Edge(bar.transform, Palette.Line, Side.Top);
            int count = _presenter.Staged.Count;
            _kit.Cell(bar.transform, count == 0 ? "No changes. Changes wait here until Apply." : $"{count} change{(count == 1 ? string.Empty : "s")} waiting", 0f, TextStyle.SmallDim);
            _w.Press(bar.transform, new ButtonSpec(count == 0 ? "Apply" : $"Apply {count}", _presenter.Apply, true));
            _w.Press(bar.transform, new ButtonSpec("Revert", _presenter.Revert));
        }

        private void Group(Transform column, string name)
        {
            TextMeshProUGUI title = _w.Text(column, name.ToUpperInvariant(), TextStyle.SmallDim.Strong());
            Widgets.Size(title.gameObject, 0f, Sizes.Row);
        }

        private Transform Labeled(Transform column, string label, string rule)
        {
            GameObject row = _w.Node(label, column);
            Widgets.Size(row, 0f, Sizes.Control);
            _w.Row(row, LogsKit.Spacing).childAlignment = TextAnchor.MiddleLeft;
            bool staged = _presenter.Staged.ContainsKey(rule);
            _kit.Cell(row.transform, label, LabelWidth, staged ? TextStyle.Small.Colored(Palette.Gold) : TextStyle.SmallDim);
            GameObject control = _w.Node("Control", row.transform);
            LogsKit.Fit(control, 0f, 1f);
            _w.Row(control, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return control.transform;
        }

        private string Value(string rule) => _presenter.Staged.TryGetValue(rule, out string staged) ? staged : Current(rule);

        private string Current(string rule)
        {
            foreach (var pair in _presenter.Data.Rules)
            {
                if (string.Equals(pair.Key, rule, StringComparison.OrdinalIgnoreCase)) return pair.Value;
            }
            return string.Empty;
        }

        private readonly struct SetupRow
        {
            public SetupRow(string label, string rule, string unit)
            {
                Label = label;
                Rule = rule;
                Unit = unit;
            }

            public string Label { get; }

            public string Rule { get; }

            public string Unit { get; }
        }

        private static string Name(LogKind kind) => kind switch
        {
            LogKind.Kill => "kills",
            LogKind.Hurt => "damage",
            LogKind.Join => "joins and leaves",
            LogKind.Admin => "admin use",
            LogKind.Round => "rounds",
            _ => "chat",
        };
    }
}
