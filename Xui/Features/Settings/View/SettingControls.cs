using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Settings.View
{
    // One setter per kind, as the mockup draws them: a switch, a dropdown, a slider with a number box and unit, or a stepper where -1 reads No limit.
    // The caps get a stepper per side, and the class lists a chip per class per side.
    public sealed class SettingControls
    {
        private const float ChoiceWidth = 220f;
        private const float SideLabel = 86f;
        private const float ClassFlowWidth = 330f;
        private const double Percent = 100;
        private const double NoLimit = -1;

        private readonly UiKit _kit;
        private readonly SettingsPresenter _presenter;
        private readonly SettingChoice[] _classes = SettingsCatalog.Classes();

        public SettingControls(UiKit kit, SettingsPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
        }

        public void Build(Transform control, SettingSpec setting)
        {
            switch (setting.Kind)
            {
                case SettingKind.Switch: Switch(control, setting); break;
                case SettingKind.Choice: Choice(control, setting); break;
                case SettingKind.Range: Range(control, setting); break;
                case SettingKind.Count:
                case SettingKind.Free: Stepper(control, setting); break;
                case SettingKind.Sides: Sides(control, setting); break;
                case SettingKind.Classes: Classes(control, setting); break;
                default: Text(control, setting); break;
            }
        }

        private void Switch(Transform control, SettingSpec setting)
        {
            bool on = string.Equals(_presenter.ValueOf(setting), SettingValues.True, StringComparison.OrdinalIgnoreCase);
            _kit.Choices.Switch(control, on, now => _presenter.Stage(setting, now ? SettingValues.True : SettingValues.False));
        }

        private void Choice(Transform control, SettingSpec setting)
        {
            var request = new PopupRequest { Current = _presenter.ValueOf(setting), Width = ChoiceWidth, Picked = picked => _presenter.Stage(setting, picked) };
            foreach (SettingChoice choice in setting.Choices) request.Choices.Add(new PanelChoice { Value = choice.Value, Label = choice.Label });
            _kit.Choices.Dropdown(control, request);
        }

        private void Text(Transform control, SettingSpec setting) =>
            _kit.Fields.Text(control, new FieldSpec(_presenter.ValueOf(setting), "Not set this map"), text => _presenter.Stage(setting, (text ?? string.Empty).Trim()));

        // The slider covers the usual range; the box takes any number, and a % setting shows its fraction times 100.
        private void Range(Transform control, SettingSpec setting)
        {
            double value = Number(_presenter.ValueOf(setting));
            double scale = setting.IsPercent ? Percent : 1;
            var range = new NumberRange(Math.Min(setting.Min, value), Math.Max(setting.Max, value), Math.Max(setting.Max, value), setting.Step);
            string Shown(float slid) => NumberText.Of(slid * scale, setting.Step * scale);
            var slider = new SliderSpec(range, (float)value, Shown, slid => _presenter.StageQuietly(setting, SettingValues.Write(slid)));
            var box = new BoxSpec(Shown((float)value), string.Empty, typed => StageTyped(setting, typed, scale), setting.Unit);
            _kit.Numbers.Boxed(control, slider, box);
        }

        private void StageTyped(SettingSpec setting, string typed, double scale)
        {
            if (SettingValues.TryRead(typed, out double number)) _presenter.Stage(setting, SettingValues.Write(number / scale));
        }

        private void Stepper(Transform control, SettingSpec setting)
        {
            double value = Number(_presenter.ValueOf(setting));
            double step = setting.Step > 0 ? setting.Step : 1;
            double floor = setting.Kind == SettingKind.Count ? NoLimit : double.MinValue;
            Steps(control, (value, step), next => _presenter.Stage(setting, SettingValues.Write(Math.Max(floor, next))));
            if (setting.Kind == SettingKind.Count && setting.Min <= NoLimit && value <= NoLimit) _kit.Parts.Text(control, "No limit", TextStyle.SmallDim);
        }

        // A cap per side; 0 is no cap, sent as that side's reset.
        private void Sides(Transform control, SettingSpec setting)
        {
            Transform column = Column(control);
            foreach (string side in SettingsState.SideNames)
            {
                Transform line = SideLine(column, side);
                double cap = Number(_presenter.ValueOfSide(setting, side));
                Steps(line, (cap, 1), next => _presenter.StageSide(setting, side, next <= 0 ? string.Empty : SettingValues.Write(next)));
                if (cap <= 0) _kit.Parts.Text(line, "No cap", TextStyle.SmallDim);
            }
        }

        // A chip per class, on while that class is open; every class open is sent as that side's reset.
        private void Classes(Transform control, SettingSpec setting)
        {
            if (setting.IsReadOnly)
            {
                _kit.Parts.Text(control, "Set from Open classes", TextStyle.SmallDim);
                return;
            }
            Transform column = Column(control);
            foreach (string side in SettingsState.SideNames) ClassLine(SideLine(column, side), setting, side);
        }

        private void ClassLine(Transform line, SettingSpec setting, string side)
        {
            List<string> open = OpenClasses(_presenter.ValueOfSide(setting, side));
            var chips = new List<ButtonSpec>();
            foreach (SettingChoice choice in _classes)
            {
                string value = choice.Value;
                chips.Add(new ButtonSpec(choice.Label, () => _presenter.StageSide(setting, side, ClassText(Toggled(open, value))), open.Contains(value)));
            }
            _kit.Choices.Chips(line, chips, ClassFlowWidth);
        }

        // The last open class can't be closed, since a side with none would have nothing to spawn as.
        private static List<string> Toggled(List<string> open, string value)
        {
            var next = new List<string>(open);
            if (!next.Remove(value)) next.Add(value);
            return next.Count == 0 ? open : next;
        }

        private List<string> OpenClasses(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return new List<string>(Array.ConvertAll(_classes, c => c.Value));

            return new List<string>(value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        // Empty while every class is open, so the side goes back to the game's own list.
        private string ClassText(List<string> open)
        {
            if (Array.TrueForAll(_classes, c => open.Contains(c.Value))) return string.Empty;

            var ordered = new List<string>();
            foreach (SettingChoice choice in _classes)
            {
                if (open.Contains(choice.Value)) ordered.Add(choice.Value);
            }
            return string.Join(" ", ordered);
        }

        // The kit's joined stepper; a typed number sets the value directly.
        private void Steps(Transform parent, (double Value, double Step) at, Action<double> set)
        {
            var box = new BoxSpec(SettingValues.Write(at.Value), string.Empty, typed =>
            {
                if (SettingValues.TryRead(typed, out double number)) set(number);
            });
            string Next(string now, int direction) => SettingValues.Write(Number(now) + direction * at.Step);
            _kit.Numbers.Stepper(parent, new StepperSpec(box, Next, stepped => set(Number(stepped))));
        }

        private Transform Column(Transform control)
        {
            GameObject column = _kit.Parts.Node("Sides", control);
            KitParts.Grow(column);
            _kit.Parts.Column(column, Sizes.Gap);
            return column.transform;
        }

        private Transform SideLine(Transform column, string side)
        {
            GameObject line = _kit.Parts.Node(side, column);
            _kit.Parts.Row(line, Sizes.Gap).childAlignment = TextAnchor.UpperLeft;
            var label = side == SettingsState.SideNames[0] ? "Attackers" : "Defenders";
            KitParts.Size(_kit.Parts.Text(line.transform, label, TextStyle.SmallDim).gameObject, SideLabel, Sizes.Control);
            return line.transform;
        }

        private static double Number(string text) => SettingValues.TryRead(text, out double value) ? value : 0;
    }
}
