using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Kit
{
    // Where a staged form's rules live: what is staged, what the server holds for a rule, and how a change is staged.
    public readonly struct StagedRules
    {
        public StagedRules(IReadOnlyDictionary<string, string> staged, Func<string, string> current, Action<string, string, string> stage)
        {
            Staged = staged;
            Current = current;
            Stage = stage;
        }

        public IReadOnlyDictionary<string, string> Staged { get; }
        public Func<string, string> Current { get; }

        // rule, new value, the value the server holds.
        public Action<string, string, string> Stage { get; }
    }

    // One row of a staged form: its label, the rule it sets, and its unit or placeholder.
    public readonly struct FormRow
    {
        public FormRow(string label, string rule, string hint = "")
        {
            Label = label;
            Rule = rule;
            Hint = hint ?? string.Empty;
        }

        public string Label { get; }
        public string Rule { get; }
        public string Hint { get; }
    }

    // The rows of a staged settings screen (Bans' Rules, Logs' Setup): each labeled at the form width, Gold while staged, staging its rule on a change.
    public sealed class StagedForm
    {
        private const string On = "on";
        private const string Off = "off";

        private readonly UiKit _kit;
        private readonly StagedRules _rules;

        public StagedForm(UiKit kit, StagedRules rules)
        {
            _kit = kit;
            _rules = rules;
        }

        public string Value(string rule) => _rules.Staged.TryGetValue(rule, out string staged) ? staged : _rules.Current(rule);

        public Transform Labeled(Transform column, FormRow row) =>
            _kit.Frames.Labeled(column, new LabelSpec(row.Label, Sizes.FormLabel, _rules.Staged.ContainsKey(row.Rule)));

        // A whole count from 0 to max, the row's hint as its unit; the server keeps each number in its range and says so on Apply.
        public void Count(Transform column, FormRow row, int max)
        {
            int value = int.TryParse(Value(row.Rule), out int number) ? number : 0;
            var range = new NumberRange(0, max, max, 1);
            _kit.Numbers.Count(Labeled(column, row), new CountSpec(range, value, counted => Stage(row.Rule, NumberText.Of(counted)), row.Hint));
        }

        // Free text, the row's hint as its placeholder.
        public void Text(Transform column, FormRow row) =>
            _kit.Fields.Text(Labeled(column, row), new FieldSpec(Value(row.Rule), row.Hint), text => Stage(row.Rule, (text ?? string.Empty).Trim()));

        // An on/off rule, written "on" or "off".
        public void Switch(Transform column, FormRow row) =>
            _kit.Choices.Switch(Labeled(column, row), Value(row.Rule) == On, now => Stage(row.Rule, now ? On : Off));

        public void Choice(Transform column, FormRow row, List<PanelChoice> choices) =>
            _kit.Choices.Dropdown(Labeled(column, row), new PopupRequest { Choices = choices, Current = Value(row.Rule), Picked = picked => Stage(row.Rule, picked) });

        private void Stage(string rule, string value) => _rules.Stage(rule, value, _rules.Current(rule));
    }
}
