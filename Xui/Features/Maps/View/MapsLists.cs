using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Maps.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Maps.View
{
    public sealed class MapsLists
    {
        private const float RowHeight = 56f;
        private const float ThumbWidth = 80f;
        private const float ThumbHeight = 45f;
        private const float NumberWidth = 24f;
        private const float ModeWidth = 150f;
        private const float SidesWidth = 200f;
        private const int TilesPerRow = 4;
        private const float TileThumbHeight = 90f;
        private const float TileNameHeight = 24f;
        private const int TilePad = 4;
        private const float TileHeight = TileThumbHeight + TileNameHeight + TilePad + TilePad;
        private const int ChipTop = 12;
        private const float ChipHeight = 30f;
        private const float ChipFlowWidth = 700f;
        private const float ModeFilterWidth = 200f;
        private const string AnyMode = "Any mode";

        private readonly MapsCells _cells;
        private readonly Widgets _w;
        private readonly MapsPresenter _presenter;

        public MapsLists(MapsCells cells, MapsPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _presenter = presenter;
        }

        public ScrollRect Build(Transform list)
        {
            if (_presenter.Mode == MapsMode.AllMaps) Chips(list);
            GameObject area = _w.Node("Rows", list);
            Widgets.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _w.Scroll(area, 0f);
            _w.Column(scroll.content.gameObject, 0f, new RectOffset(0, 0, (int)Sizes.Gap, (int)Sizes.Gap));
            if (_presenter.Mode == MapsMode.AllMaps) Grid(scroll.content);
            else Rotations(scroll.content);
            return scroll;
        }

        private void Rotations(Transform content)
        {
            MapsData data = _presenter.Data;
            if (data.Status != ConfigStatus.Found)
            {
                Empty(content, MapsTexts.NoConfig(data));
                return;
            }
            foreach (MapRotation rotation in data.Rotations) RotationRow(content, rotation);
        }

        private void RotationRow(Transform content, MapRotation rotation)
        {
            MapsData data = _presenter.Data;
            GameObject row = _cells.Line(content, "Rotation", RowHeight);
            _w.Clickable(row, _presenter.Picked == rotation.Number ? Palette.AccentFill : Color.clear, () => _presenter.PickRotation(rotation.Number));
            Thumb(row.transform, rotation);
            _cells.Cell(row.transform, (rotation.Number.ToString(), NumberWidth), TextStyle.SmallDim);
            _cells.Cell(row.transform, (MapsRules.TitleOf(rotation), 0f), TextStyle.Small);
            if (rotation.Number == data.Current) _cells.Mark(row.transform, "Now", Palette.Accent);
            if (rotation.Number == data.Queued.Number) _cells.Mark(row.transform, "Queued", Palette.Gold);
            if (MapNames.Resolve(rotation.Map).Length == 0) _cells.Mark(row.transform, "Unknown map", Palette.Accent);
            _cells.Cell(row.transform, (MapsTexts.Words(rotation.Mode), ModeWidth), TextStyle.SmallDim);
            _cells.Sides(row.transform, MapsRules.SidesOf(rotation, data.IsFrontlines), SidesWidth);
        }

        private void Thumb(Transform row, MapRotation rotation)
        {
            GameObject frame = _w.Node("Thumb", row);
            Widgets.Size(frame, ThumbWidth, ThumbHeight);
            _cells.Pictures.Draw(_w, (frame, ThumbHeight), MapsTexts.PictureOf(rotation));
        }

        private void Chips(Transform list)
        {
            GameObject bar = _w.Node("Chips", list);
            _w.Column(bar, 0f, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, ChipTop, (int)Sizes.Gap));
            var flow = new Flow(_w, bar.transform, ChipFlowWidth) { LineHeight = ChipHeight };
            foreach (MapGroup group in MapTiles.Groups())
            {
                int count = _presenter.CountIn(group);
                if (count == 0 && group != MapGroup.Modded) continue;

                _w.Chip(flow.Box, new ButtonSpec($"{MapTiles.Label(group)}  {count}", () => _presenter.SetGroup(group), _presenter.Group == group), ChipHeight);
                flow.Add(flow.Box.GetChild(flow.Box.childCount - 1).gameObject);
            }
            flow.Add(ModeFilter(flow.Box));
        }

        private GameObject ModeFilter(Transform parent)
        {
            GameObject holder = _w.Node("Mode filter", parent);
            Widgets.Size(holder, ModeFilterWidth, ChipHeight);
            _w.Row(holder, 0f);
            var request = new PopupRequest { Current = _presenter.ModeFilter, Picked = _presenter.SetModeFilter };
            request.Choices.Add(new PanelChoice { Value = string.Empty, Label = AnyMode });
            foreach (string mode in MapModes.Modes) request.Choices.Add(new PanelChoice { Value = mode, Label = MapsTexts.Words(mode) });
            _cells.Dropdown(holder.transform, request, ChipHeight);
            return holder;
        }

        private void Grid(Transform content)
        {
            List<MapTile> tiles = _presenter.Shown();
            if (tiles.Count == 0)
            {
                Empty(content, _presenter.Group == MapGroup.Modded ? MapsTexts.NoModMaps : "No map matches. Clear the search or pick All.");
                return;
            }
            for (int start = 0; start < tiles.Count; start += TilesPerRow) TileRow(content, tiles.GetRange(start, System.Math.Min(TilesPerRow, tiles.Count - start)));
        }

        // Every tile takes an equal share of the row, and a short last row is padded, so all tiles are one size.
        private void TileRow(Transform content, List<MapTile> tiles)
        {
            GameObject row = _w.Node("Tiles", content);
            _w.Row(row, MapsCells.Spacing, new RectOffset(MapsCells.Inset - TilePad, MapsCells.Inset - TilePad, 0, (int)Sizes.Gap)).childForceExpandWidth = true;
            for (int i = 0; i < TilesPerRow; i++)
            {
                GameObject cell = _w.Node(i < tiles.Count ? "Tile" : "Spacer", row.transform);
                LayoutElement size = Widgets.Size(cell, 0f, TileHeight);
                size.preferredWidth = size.minWidth = 0f;
                size.flexibleWidth = 1f;
                if (i < tiles.Count) Tile(cell, tiles[i]);
            }
        }

        private void Tile(GameObject cell, MapTile tile)
        {
            _w.Column(cell, TilePad, Widgets.Even(TilePad));
            _w.Clickable(cell, _presenter.PickedMap == tile.Key ? Palette.AccentFill : Color.clear, () => _presenter.PickMap(tile.Key));
            GameObject frame = _w.Node("Thumb", cell.transform);
            Widgets.Size(frame, 0f, TileThumbHeight);
            _cells.Pictures.Draw(_w, (frame, TileThumbHeight), (tile.IsMod ? string.Empty : tile.Key, tile.Title, string.Empty));
            _cells.Cell(cell.transform, (tile.Title, 0f), TextStyle.Small);
        }

        private void Empty(Transform content, string text)
        {
            GameObject box = _w.Node("Empty", content);
            _w.Column(box, 0f, Widgets.Even(Sizes.Pad));
            _cells.Note(box.transform, text, TextStyle.SmallDim);
        }
    }
}
