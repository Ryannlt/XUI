using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Appearance.Client;
using Xui.Shared;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Appearance.View
{
    public sealed class AppearanceSide
    {
        private static readonly Dictionary<string, string> Help = new()
        {
            [AppearanceView.ThemeRow] = "The panel's colors. Gold always marks the pad selection and staged changes, and refused answers are always red.",
            [AppearanceView.AccentRow] = "The color of the current tab, the primary button and checked controls.",
            [AppearanceView.TextRow] = "Large adds 2 to every text size and Largest adds 4, with taller rows.",
            [AppearanceView.WeightRow] = "How thick the letters are drawn. Medium or Heavy helps thin fonts and small screens.",
            [AppearanceView.GrayRow] = "Bright makes labels, notes and other gray text easier to read.",
            [AppearanceView.FontRow] = "The font for every label. XUI's own and the ones the game has loaded.",
            [AppearanceView.HeadingRow] = "The font for headings and group names.",
            [AppearanceView.CompactRow] = "Smaller rows, controls and spacing, so more fits. Text keeps its size.",
            [AppearanceView.HintRow] = "The line beside the compass that says which key opens XUI. It also goes with the game's own General Hints setting.",
            [AppearanceView.SpotRow] = "Where the panel opens. Dragging the tab bar or the wire strip still moves it. On a pad, left and right step through the spots, or A grabs the grid so the d-pad moves around it.",
            [AppearanceView.ResetRow] = "Puts every Appearance pick back to its default.",
        };

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly AppearancePresenter _presenter;
        private Transform _help;

        public AppearanceSide(UiKit kit, AppearancePresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
        }

        public void Build(Transform column)
        {
            _help = _w.Node("About", column).transform;
            _w.Column(_help.gameObject, Sizes.Gap);
            About();
            if (_presenter.IsCustom) Custom(column);
            Sample(column);
            KitParts.Size(_w.Node("Gap", column), 0f, Sizes.Group);
            Button reset = _kit.Buttons.Press(_kit.Frames.ButtonRow(column), new ButtonSpec("Reset to defaults", _presenter.Reset));
            KitParts.OnHover(reset.gameObject, () => _presenter.SetFocus(AppearanceView.ResetRow));
            _kit.Frames.Note(column, $"XUI {XuiVersion.Text}", TextStyle.SmallDim);
        }

        public void RefreshHelp()
        {
            if (_help == null) return;
            KitParts.Clear(_help);
            About();
        }

        private void About()
        {
            string row = Help.ContainsKey(_presenter.Focus) ? _presenter.Focus : AppearanceView.ThemeRow;
            _kit.Frames.Title(_help, row, TextStyle.Heading);
            _kit.Frames.Note(_help, Help[row], TextStyle.BodyDim);
            _kit.Frames.Note(_help, "Saved on this PC only, and shown only to you.", TextStyle.SmallDim);
        }

        private void Custom(Transform column)
        {
            _kit.Frames.Title(column, "Custom colors", TextStyle.Heading);
            _kit.Frames.Note(column, "Pick a color, then set how strong and bright it is on the square and its hue on the strip, or type its hex.", TextStyle.BodyDim);
            var colors = new List<(string Name, Color Color)>();
            foreach (ThemeRole role in ThemeRoles.All) colors.Add((role.Name, role.Get(_presenter.Choice.Custom)));
            _kit.Pickers.ColorChoices(column, colors, (_presenter.Role, _presenter.PickRole));
            _kit.Pickers.Color(column, new ColorSpec(_presenter.Editing, _presenter.Was, (_presenter.EditColor, _presenter.Allows)));
            Problems(column);
        }

        private void Problems(Transform column)
        {
            List<string> problems = _presenter.Problems;
            if (problems.Count == 0) _kit.Frames.Note(column, "Hatched parts would be too hard to read with your other colors, so the picker stays out of them.", TextStyle.SmallDim);
            else _kit.Frames.Note(column, $"These colors are too hard to read, so your last readable set is used: {problems[0]}.", TextStyle.Small.Colored(Palette.Refused));
        }

        private void Sample(Transform column)
        {
            _kit.Frames.Title(column, "Sample", TextStyle.Heading);
            SamplePill(column);
            SampleRow(column, ("Melee damage", "1.5 staged", Palette.Gold), true);
            SampleRow(column, ("Block stamina", "30", Palette.Ink), false);
            Transform buttons = _kit.Frames.ButtonRow(column);
            _kit.Buttons.Press(buttons, new ButtonSpec("Apply 1", null, true));
            _kit.Buttons.Press(buttons, new ButtonSpec("Revert", null));
            _kit.Frames.Note(column, "Refused: arena 3 isn't set. Set its corners in the Arenas tab.", TextStyle.Small.Colored(Palette.Refused));
            _kit.Frames.Note(column, "set success: meleeDamage => 1.5", TextStyle.Small.Colored(Palette.Ok));
        }

        // Drawn, not a real group pill, so the pad's group fence never takes the sample for a group.
        private void SamplePill(Transform column)
        {
            GameObject pill = _w.Node("SamplePill", column);
            KitParts.Size(pill, 0f, Sizes.PillRow);
            _w.Fill(pill, _w.Shapes.Pill, Palette.AccentFill).pixelsPerUnitMultiplier = Sizes.PillCornerScale;
            _w.Row(pill, Sizes.Gap, KitParts.Sides(Sizes.Pad, 0f));
            KitParts.Grow(_w.Text(pill.transform, "Melee", TextStyle.Body.Strong()).gameObject, Sizes.PillRow);
        }

        private void SampleRow(Transform column, (string Label, string Value, Color ValueColor) text, bool picked)
        {
            GameObject row = _w.Node("Sample", column);
            KitParts.Size(row, 0f, Sizes.Row);
            _w.Box(row, picked ? Palette.Raised : Color.clear, Color.clear);
            if (!picked) _w.Ring(row.transform, Palette.Gold);
            _w.Row(row, Sizes.Gap, KitParts.Sides(Sizes.Pad, 0f));
            KitParts.Grow(_w.Text(row.transform, text.Label, TextStyle.Body).gameObject, Sizes.Row);
            _w.Fitted(row.transform, text.Value, (TextStyle.Body.Colored(text.ValueColor), Sizes.Row));
        }
    }
}
