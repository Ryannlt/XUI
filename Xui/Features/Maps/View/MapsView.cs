using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Maps.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Maps.View
{
    // The Maps tab (mockup Mockups\XUI\maps.html): a mode bar of Rotations and All maps with the next rotation on the right, then the list and the picked rotation's or map's side column.
    // It draws what the presenter holds and sends every click back to it; the list keeps its scroll through a redraw of the same mode.
    public sealed class MapsView : ILayoutView
    {
        private const float SideWidth = 360f;
        private static float SideInner => SideWidth - Sizes.Pad - Sizes.Pad;
        private const float SearchWidth = 220f;
        private const float NoteSpace = 10f;

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly MapsPresenter _presenter;
        private readonly MapsLists _lists;
        private readonly MapsSide _side;
        private readonly ScrollMemory _scrolls = new();

        public MapsView(UiKit kit, MapPictures pictures, MapsPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
            var faces = new MapFaces(kit, pictures);
            _lists = new MapsLists(faces, presenter);
            _side = new MapsSide(faces, presenter);
        }

        public void Build(Transform body, PanelPage page)
        {
            _presenter.Show(page);
            _scrolls.Begin(_presenter.Mode.ToString());
            Transform screen = _kit.Frames.Screen(body, "Maps");
            Bar(screen);
            foreach ((string text, bool isWarning) in MapsNotes.Of(_presenter.Data)) Note(screen, text, isWarning);
            Content(screen);
            _scrolls.Restore();
        }

        private void Bar(Transform screen)
        {
            Transform bar = _kit.Frames.Bar(screen, KitNames.ModeBar);
            var modes = new List<ButtonSpec> { new("Rotations", () => _presenter.SetMode(MapsMode.Rotations), _presenter.Mode == MapsMode.Rotations) };
            if (_presenter.Data.May.Load) modes.Add(new ButtonSpec("All maps", () => _presenter.SetMode(MapsMode.AllMaps), _presenter.Mode == MapsMode.AllMaps));
            _kit.Choices.Sections(bar, modes);
            if (_presenter.Mode == MapsMode.AllMaps) _kit.Fields.Search(bar, new FieldSpec(_presenter.Search, "Find a map, Enter", SearchWidth), _presenter.SetSearch);
            _kit.Frames.Spacer(bar);
            Next(bar);
        }

        // One line, so the label and the map's name share a baseline; Gold while the next rotation is one somebody queued, a change still to come (Ryan, 2026-12-07).
        private void Next(Transform bar)
        {
            (string label, string title) = MapsTexts.NextOf(_presenter.Data);
            if (label.Length == 0) return;

            bool queued = _presenter.Data.Queued.Number > 0;
            string text = $"{RichName.Colored(RichName.Plain(label), Palette.Dim)}  {RichName.Colored(RichName.Plain(title), queued ? Palette.Gold : Palette.Ink)}";
            _w.Fitted(bar, text, (TextStyle.Small.Aligned(TextAlignmentOptions.Right).Rich(), Sizes.Segment));
        }

        // A warning (Accent) says what will fail; any other note reads Ink.
        private void Note(Transform screen, string text, bool isWarning)
        {
            GameObject strip = _w.Node("Note", screen);
            _w.Column(strip, 0f, KitParts.Sides(Sizes.Pad, NoteSpace));
            _w.Edge(strip.transform, Palette.Line, Side.Bottom);
            _kit.Frames.Note(strip.transform, text, TextStyle.Small.Colored(isWarning ? Palette.Refused : Palette.Ink));
        }

        private void Content(Transform screen)
        {
            Transform split = _kit.Frames.Split(screen);
            _scrolls.Keep("List", _lists.Build(_kit.Frames.Pane(split, "List")));
            ScrollRect side = _kit.Frames.Column(split, new ColumnSpec("Side", SideWidth));
            _side.Build(side.content, SideInner);
        }
    }
}
