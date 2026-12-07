using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Maps.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Maps.View
{
    public sealed class MapsView : ILayoutView
    {
        private const float BarHeight = 54f;
        private const float SideWidth = 360f;
        private const float SideInner = SideWidth - Sizes.Pad - Sizes.Pad;
        private const float SearchWidth = 220f;
        private const int BarPadding = 10;
        // Palette's Dim, Ink and Gold as rich text colors, since IL2CPP may strip ColorUtility.
        private const string DimHex = "#9A8F96";
        private const string InkHex = "#F2ECEF";
        private const string GoldHex = "#D9B365";

        private readonly MapsCells _cells;
        private readonly Widgets _w;
        private readonly MapsPresenter _presenter;
        private readonly MapsLists _lists;
        private readonly MapsSide _side;
        private ScrollRect _scroll;
        private MapsMode _keptMode;

        public MapsView(MapsCells cells, MapsPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _presenter = presenter;
            _lists = new MapsLists(_cells, presenter);
            _side = new MapsSide(_cells, presenter);
        }

        public void Build(Transform body, PanelPage page)
        {
            float kept = _scroll != null && _keptMode == _presenter.Mode ? _scroll.content.anchoredPosition.y : 0f;
            _presenter.Show(page);
            GameObject screen = _w.Node("Maps", body);
            Widgets.Size(screen, 0f, 0f).flexibleWidth = 1f;
            _w.Column(screen, 0f).childForceExpandHeight = false;
            Bar(screen.transform);
            foreach ((string text, bool isWarning) in MapsNotes.Of(_presenter.Data)) Note(screen.transform, text, isWarning ? Palette.Accent : Palette.Gold);
            Content(screen.transform);
            _keptMode = _presenter.Mode;
            _scroll.content.anchoredPosition = new Vector2(0f, kept);
        }

        private void Bar(Transform screen)
        {
            GameObject bar = _w.Node("Bar", screen);
            Widgets.Size(bar, 0f, BarHeight);
            bar.AddComponent<Image>().color = Palette.Rail;
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            _w.Row(bar, MapsCells.Spacing, new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Sizes.Gap + Sizes.Group), BarPadding, BarPadding)).childAlignment = TextAnchor.MiddleLeft;
            var modes = new List<ButtonSpec> { new("Rotations", () => _presenter.SetMode(MapsMode.Rotations), _presenter.Mode == MapsMode.Rotations) };
            if (_presenter.Data.May.Load) modes.Add(new ButtonSpec("All maps", () => _presenter.SetMode(MapsMode.AllMaps), _presenter.Mode == MapsMode.AllMaps));
            _cells.Segments.Row(bar.transform, modes);
            if (_presenter.Mode == MapsMode.AllMaps) Search(bar.transform);
            Widgets.Size(_w.Node("Gap", bar.transform), 0f, 1f).flexibleWidth = 1f;
            Next(bar.transform);
        }

        private void Search(Transform bar)
        {
            TMP_InputField search = _w.Field(bar, "Find a map, Enter", _presenter.SetSearch);
            search.SetTextWithoutNotify(_presenter.Search);
            Widgets.Size(search.gameObject, SearchWidth, Segments.Height).flexibleWidth = 0f;
        }

        // One line, so the label and the map's name share a baseline; Gold while the next rotation is one somebody queued (Ryan, 2026-12-07).
        private void Next(Transform bar)
        {
            (string label, string title) = MapsTexts.NextOf(_presenter.Data);
            if (label.Length == 0) return;

            bool queued = _presenter.Data.Queued.Number > 0;
            string text = $"<color={DimHex}>{label}</color>  <color={(queued ? GoldHex : InkHex)}><noparse>{title}</noparse></color>";
            TextMeshProUGUI line = _w.Text(bar, text, TextStyle.Small.Aligned(TextAlignmentOptions.MidlineRight));
            line.richText = true;
            Widgets.Size(line.gameObject, line.GetPreferredValues(text).x, Segments.Height);
        }

        private void Note(Transform screen, string text, Color color)
        {
            GameObject strip = _w.Node("Note", screen);
            _w.Column(strip, 0f, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, BarPadding, BarPadding));
            _w.Edge(strip.transform, Palette.Line, Side.Bottom);
            _cells.Note(strip.transform, text, TextStyle.Small.Colored(color));
        }

        private void Content(Transform screen)
        {
            GameObject split = _w.Node("Split", screen);
            Widgets.Size(split, 0f, 0f).flexibleHeight = 1f;
            _w.Row(split, 0f).childForceExpandHeight = true;
            GameObject list = _w.Node("List", split.transform);
            LayoutElement size = Widgets.Size(list, 0f, 0f);
            size.flexibleWidth = 1f;
            size.flexibleHeight = 1f;
            _w.Column(list, 0f).childForceExpandHeight = false;
            _scroll = _lists.Build(list.transform);
            SideColumn(split.transform);
        }

        private void SideColumn(Transform split)
        {
            GameObject side = _w.Node("Side", split);
            Widgets.Size(side, SideWidth, 0f).flexibleHeight = 1f;
            _w.Edge(side.transform, Palette.Line, Side.Left);
            GameObject area = _w.Node("Scroll", side.transform);
            Widgets.Stretch((RectTransform)area.transform, 0f);
            ScrollRect scroll = _w.Scroll(area, 0f);
            _w.Column(scroll.content.gameObject, Sizes.Gap, Widgets.Even(Sizes.Pad)).childForceExpandHeight = false;
            _side.Build(scroll.content, SideInner);
        }
    }
}
