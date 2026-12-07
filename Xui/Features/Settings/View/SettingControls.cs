using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Settings.View
{
    // One setter per kind, as the mockup draws them: a switch, a dropdown, a slider with a number box and unit, or a stepper where -1 reads No limit.
    // The caps get a stepper per side, and the class lists a chip per class per side.
    public sealed class SettingControls
    {
        private const float ChoiceWidth = 220f;
        private const float NumberWidth = 84f;
        private const float StepperBox = 70f;
        private const float UnitWidth = 26f;
        private const float SideLabel = 86f;
        private const float ChipHeight = 26f;
        private const float ClassFlowWidth = 330f;
        private const double Percent = 100;
        private const double NoLimit = -1;

        private readonly Popup _popup;
        private readonly SettingsPresenter _presenter;
        private readonly SettingChoice[] _classes = SettingsCatalog.Classes();

        public SettingControls(Widgets widgets, Popup popup, SettingsPresenter presenter)
        {
            W = widgets;
            _popup = popup;
            _presenter = presenter;
        }

        public Widgets W { get; }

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
            W.Switch(control, on, now => _presenter.Stage(setting, now ? SettingValues.True : SettingValues.False));
        }

        private void Choice(Transform control, SettingSpec setting)
        {
            string value = _presenter.ValueOf(setting);
            var request = new PopupRequest { Current = value, Picked = picked => _presenter.Stage(setting, picked) };
            foreach (SettingChoice choice in setting.Choices) request.Choices.Add(new PanelChoice { Value = choice.Value, Label = choice.Label });
            Dropdown(control, (ChoiceWidth, Sizes.Control), request);
        }

        // A dropdown face showing the current choice's label, opening the shared popup.
        public void Dropdown(Transform parent, (float Width, float Height) size, PopupRequest request)
        {
            GameObject face = W.Node("Dropdown", parent);
            Widgets.Size(face, size.Width, size.Height);
            PanelChoice shown = request.Choices.Find(c => string.Equals(c.Value, request.Current, StringComparison.OrdinalIgnoreCase));
            W.DropdownFace(face, () => _popup.Open((RectTransform)face.transform, request)).Show(shown?.Label ?? request.Current, false, null);
        }

        private void Text(Transform control, SettingSpec setting)
        {
            TMP_InputField field = W.Field(control, "Not set this map", text => _presenter.Stage(setting, (text ?? string.Empty).Trim()));
            field.SetTextWithoutNotify(_presenter.ValueOf(setting));
        }

        // The slider covers the usual range; the box takes any number, and a % setting shows its fraction times 100.
        private void Range(Transform control, SettingSpec setting)
        {
            double value = Number(_presenter.ValueOf(setting));
            double scale = setting.IsPercent ? Percent : 1;
            var range = new NumberRange(Math.Min(setting.Min, value), Math.Max(setting.Max, value), Math.Max(setting.Max, value), setting.Step);
            TMP_InputField box = null;
            W.PlainSlider(control, new SliderSpec(range, (float)value, null, slid =>
            {
                box?.SetTextWithoutNotify(Shown(slid * scale, setting.Step * scale));
                _presenter.StageQuietly(setting, SettingValues.Write(slid));
            }));
            box = NumberBox(control, Shown(value * scale, setting.Step * scale), typed => _presenter.Stage(setting, SettingValues.Write(typed / scale)));
            Widgets.Size(W.Text(control, setting.Unit, TextStyle.SmallDim).gameObject, UnitWidth, Sizes.Control);
        }

        private void Stepper(Transform control, SettingSpec setting)
        {
            double value = Number(_presenter.ValueOf(setting));
            double step = setting.Step > 0 ? setting.Step : 1;
            double floor = setting.Kind == SettingKind.Count ? NoLimit : double.MinValue;
            Steps(control, (value, step), next => _presenter.Stage(setting, SettingValues.Write(Math.Max(floor, next))));
            if (setting.Kind == SettingKind.Count && setting.Min <= NoLimit && value <= NoLimit) W.Text(control, "No limit", TextStyle.SmallDim);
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
                if (cap <= 0) W.Text(line, "No cap", TextStyle.SmallDim);
            }
        }

        // A chip per class, on while that class is open; every class open is sent as that side's reset.
        private void Classes(Transform control, SettingSpec setting)
        {
            if (setting.IsReadOnly)
            {
                W.Text(control, "Set from Open classes", TextStyle.SmallDim);
                return;
            }
            Transform column = Column(control);
            foreach (string side in SettingsState.SideNames) ClassLine(SideLine(column, side), setting, side);
        }

        private void ClassLine(Transform line, SettingSpec setting, string side)
        {
            List<string> open = OpenClasses(_presenter.ValueOfSide(setting, side));
            var flow = new Flow(W, line, ClassFlowWidth) { LineHeight = ChipHeight };
            foreach (SettingChoice choice in _classes)
            {
                string value = choice.Value;
                W.Chip(flow.Box, new ButtonSpec(choice.Label, () => _presenter.StageSide(setting, side, ClassText(Toggled(open, value))), open.Contains(value)), ChipHeight);
                flow.Add(flow.Box.GetChild(flow.Box.childCount - 1).gameObject);
            }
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

        // A stepper: minus, the number box, plus.
        private void Steps(Transform parent, (double Value, double Step) at, Action<double> set)
        {
            double value = at.Value, step = at.Step;
            W.Step(parent, "-", () => set(value - step));
            Widgets.Size(NumberBox(parent, SettingValues.Write(value), set).gameObject, StepperBox, Sizes.Control);
            W.Step(parent, "+", () => set(value + step));
        }

        private TMP_InputField NumberBox(Transform parent, string text, Action<double> typed)
        {
            TMP_InputField box = W.Field(parent, string.Empty, entered =>
            {
                if (SettingValues.TryRead(entered, out double number)) typed(number);
            });
            box.SetTextWithoutNotify(text);
            box.textComponent.alignment = TextAlignmentOptions.Center;
            Widgets.Size(box.gameObject, NumberWidth, Sizes.Control).flexibleWidth = 0f;
            return box;
        }

        private Transform Column(Transform control)
        {
            GameObject column = W.Node("Sides", control);
            Widgets.Size(column, 0f, 0f).flexibleWidth = 1f;
            W.Column(column, Sizes.Gap);
            return column.transform;
        }

        private Transform SideLine(Transform column, string side)
        {
            GameObject line = W.Node(side, column);
            W.Row(line, Sizes.Gap).childAlignment = TextAnchor.UpperLeft;
            TextMeshProUGUI label = W.Text(line.transform, side == SettingsState.SideNames[0] ? "Attackers" : "Defenders", TextStyle.SmallDim);
            Widgets.Size(label.gameObject, SideLabel, Sizes.Control);
            return line.transform;
        }

        private static double Number(string text) => SettingValues.TryRead(text, out double value) ? value : 0;

        private static string Shown(double value, double step) => NumberText.Of(value, step);
    }
}
