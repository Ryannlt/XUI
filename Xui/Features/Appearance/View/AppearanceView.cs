using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Appearance.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Appearance.View
{
    // Every pick redraws the whole window through the new look, so nothing here holds a value of its own.
    public sealed class AppearanceView : ILayoutView
    {
        public const string Layout = "appearance";
        public const string ThemeRow = "Theme";
        public const string AccentRow = "Accent";
        public const string TextRow = "Text size";
        public const string WeightRow = "Text weight";
        public const string GrayRow = "Gray text";
        public const string FontRow = "Font";
        public const string HeadingRow = "Heading font";
        public const string CompactRow = "Compact";
        public const string HintRow = "Key hint";
        public const string SpotRow = "Window position";
        public const string ResetRow = "Reset";
        private const float OptionsWidth = 560f;
        private const float SpotsHeight = 122f;

        private static readonly LookOption XuiFace = new(string.Empty, "LiberationSans", "The default.");
        private static readonly LookOption SameFace = new(string.Empty, "Same as text", "Headings use the text font.");

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly AppearancePresenter _presenter;
        private readonly AppearanceSide _side;
        private readonly ScrollMemory _scrolls = new();

        public AppearanceView(UiKit kit, AppearancePresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
            _side = new AppearanceSide(kit, presenter);
            presenter.FocusChanged += _side.RefreshHelp;
        }

        public void Build(Transform body, PanelPage page)
        {
            _scrolls.Begin(page.Tab + "/" + Layout);
            Transform split = _kit.Frames.Split(_kit.Frames.Screen(body, "Appearance"));
            ScrollRect options = _scrolls.Keep("Options", _kit.Frames.Column(split, new ColumnSpec("Options", OptionsWidth)));
            Options(options.content);
            _side.Build(_scrolls.Keep("Side", _kit.Frames.Column(split, new ColumnSpec("Side", 0f))).content);
            _scrolls.Restore();
        }

        private void Options(Transform column)
        {
            LookChoice choice = _presenter.Choice;
            Dropdown(Row(column, ThemeRow), ThemeRequest(choice));
            Accent(Row(column, AccentRow), choice);
            Gap(column);
            _kit.Choices.Segments(Row(column, TextRow), Segments(LookPresets.TextSizes, choice.Text, _presenter.SetText));
            _kit.Choices.Segments(Row(column, WeightRow), Segments(LookPresets.Weights, choice.Weight, _presenter.SetWeight));
            _kit.Choices.Segments(Row(column, GrayRow), Segments(LookPresets.Grays, choice.Gray, _presenter.SetGray));
            Dropdown(Row(column, FontRow), FaceRequest((choice.Font, _presenter.SetFont), XuiFace));
            Dropdown(Row(column, HeadingRow), FaceRequest((choice.Heading, _presenter.SetHeading), SameFace));
            _kit.Choices.Switch(Row(column, CompactRow), choice.Compact, _presenter.SetCompact);
            _kit.Choices.Switch(Row(column, HintRow), choice.KeyHint, _presenter.SetKeyHint);
            Spots(column, choice.Spot);
        }

        private Transform Row(Transform column, string label)
        {
            Transform control = _kit.Frames.Labeled(column, new LabelSpec(label, Sizes.FormLabel));
            KitParts.OnHover(control.parent.gameObject, () => _presenter.SetFocus(label));
            return control;
        }

        private void Gap(Transform column) => KitParts.Size(_w.Node("Gap", column), 0f, Sizes.Group);

        private void Dropdown(Transform row, PopupRequest request) => _kit.Choices.Dropdown(row, request);

        private PopupRequest ThemeRequest(LookChoice choice)
        {
            var request = new PopupRequest { Current = choice.Theme, Picked = _presenter.SetTheme, Opened = () => _presenter.SetFocus(ThemeRow) };
            foreach (ThemePreset preset in LookPresets.Themes)
            {
                Add(request, preset.Option);
                request.Strips[preset.Option.Key] = StripOf(preset.Theme, LookPresets.AccentOf(preset.Accent));
            }
            Add(request, LookPresets.CustomOption);
            if (choice.Custom != null) request.Strips[LookPresets.Custom] = StripOf(choice.Custom, choice.Custom.Accent);
            return request;
        }

        private static Color[] StripOf(Theme theme, Color accent) => new[] { theme.Line, theme.Dim, theme.Ink, accent };

        private void Accent(Transform row, LookChoice choice)
        {
            if (choice.IsCustom)
            {
                _w.Text(row, "Set under Custom colors, on the right.", TextStyle.BodyDim);
                return;
            }
            var request = new PopupRequest { Current = choice.Accent, Picked = _presenter.SetAccent, Opened = () => _presenter.SetFocus(AccentRow) };
            foreach ((LookOption option, Color color) in LookPresets.Accents)
            {
                Add(request, option);
                request.Colors[option.Key] = color;
            }
            Dropdown(row, request);
        }

        private static List<ButtonSpec> Segments(IReadOnlyList<LookOption> options, string current, Action<string> picked)
        {
            var specs = new List<ButtonSpec>();
            foreach (LookOption option in options) specs.Add(new ButtonSpec(option.Label, () => picked(option.Key), option.Key == current));
            return specs;
        }

        // Every font the game has loaded, after the default; a saved one not loaded yet stays listed so the pick still reads.
        private PopupRequest FaceRequest((string Current, Action<string> Picked) pick, LookOption first)
        {
            var request = new PopupRequest { Current = pick.Current, Picked = pick.Picked };
            Add(request, first);
            foreach (string family in _w.Fonts.Families())
            {
                if (family != Fonts.Liberation) Add(request, new LookOption(family, family, string.Empty));
            }
            if (!request.Choices.Exists(c => c.Value == pick.Current)) Add(request, new LookOption(pick.Current, pick.Current, "Not loaded yet."));
            return request;
        }

        private void Spots(Transform column, int spot)
        {
            Transform control = Row(column, SpotRow);
            KitParts.Size(control.parent.gameObject, 0f, SpotsHeight);
            KitParts.Size(control.gameObject, 0f, SpotsHeight);
            _kit.Pickers.Spots(control, spot, _presenter.SetSpot);
            _w.Text(control, spot >= 0 ? Pickers.SpotName(spot) : "Dragged", TextStyle.BodyDim);
        }

        private static void Add(PopupRequest request, LookOption option) =>
            request.Choices.Add(new PanelChoice { Value = option.Key, Label = option.Label, Description = option.Description });
    }
}
