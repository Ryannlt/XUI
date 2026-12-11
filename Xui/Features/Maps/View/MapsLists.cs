using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Maps.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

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
        private const float ChipFlowWidth = 700f;
        private const float ModeFilterWidth = 200f;
        private const string AnyMode = "Any mode";

        private readonly MapFaces _cells;
        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly MapsPresenter _presenter;

        public MapsLists(MapFaces cells, MapsPresenter presenter)
        {
            _cells = cells;
            _kit = cells.Kit;
            _w = cells.Kit.Parts;
            _presenter = presenter;
        }

        public ScrollRect Build(Transform list)
        {
            if (_presenter.Mode == MapsMode.AllMaps) Chips(list);
            GameObject area = _w.Node("Rows", list);
            KitParts.Size(area, 0f, 0f).flexibleHeight = 1f;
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
            GameObject row = _kit.Tables.Line(content, RowHeight, "Rotation");
            _kit.Tables.Pickable(row, _presenter.Picked == rotation.Number, () => _presenter.PickRotation(rotation.Number));
            Thumb(row.transform, rotation);
            _kit.Tables.Cell(row.transform, new CellSpec(rotation.Number.ToString(), NumberWidth, TextStyle.SmallDim));
            _kit.Tables.Cell(row.transform, new CellSpec(MapsRules.TitleOf(rotation), 0f, TextStyle.Small));
            if (rotation.Number == data.Current) _cells.Mark(row.transform, "Now", Palette.Accent);
            if (rotation.Number == data.Queued.Number) _cells.Mark(row.transform, "Queued", Palette.Gold);
            if (MapNames.Resolve(rotation.Map).Length == 0) _cells.Mark(row.transform, "Unknown map", Palette.Refused);
            _kit.Tables.Cell(row.transform, new CellSpec(MapsTexts.Words(rotation.Mode), ModeWidth, TextStyle.SmallDim));
            _cells.Sides(row.transform, MapsRules.SidesOf(rotation, data.IsFrontlines), SidesWidth);
        }

        private void Thumb(Transform row, MapRotation rotation)
        {
            GameObject frame = _w.Node("Thumb", row);
            KitParts.Size(frame, ThumbWidth, ThumbHeight);
            _cells.Pictures.Draw(_w, (frame, ThumbHeight), MapsTexts.PictureOf(rotation));
        }

        private void Chips(Transform list)
        {
            var chips = new List<ButtonSpec>();
            foreach (MapGroup group in MapTiles.Groups())
            {
                int count = _presenter.CountIn(group);
                if (count == 0 && group != MapGroup.Modded) continue;

                chips.Add(new ButtonSpec($"{MapTiles.Label(group)}  {count}", () => _presenter.SetGroup(group), _presenter.Group == group));
            }
            _kit.Frames.ChipBand(list, chips, (ChipFlowWidth, string.Empty, ModeFilter));
        }

        private GameObject ModeFilter(Transform parent)
        {
            GameObject holder = _w.Node("Mode filter", parent);
            KitParts.Size(holder, ModeFilterWidth, Sizes.Chip);
            _w.Row(holder, 0f);
            var request = new PopupRequest { Current = _presenter.ModeFilter, Picked = _presenter.SetModeFilter, Height = Sizes.Chip };
            request.Choices.Add(new PanelChoice { Value = string.Empty, Label = AnyMode });
            foreach (string mode in MapModes.Modes) request.Choices.Add(new PanelChoice { Value = mode, Label = MapsTexts.Words(mode) });
            _kit.Choices.Dropdown(holder.transform, request);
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
            _w.Row(row, Sizes.CellGap, new RectOffset((int)Sizes.Pad - TilePad, (int)Sizes.Pad - TilePad, 0, (int)Sizes.Gap)).childForceExpandWidth = true;
            for (int i = 0; i < TilesPerRow; i++)
            {
                GameObject cell = _w.Node(i < tiles.Count ? "Tile" : "Spacer", row.transform);
                LayoutElement size = KitParts.Size(cell, 0f, TileHeight);
                size.preferredWidth = size.minWidth = 0f;
                size.flexibleWidth = 1f;
                if (i < tiles.Count) Tile(cell, tiles[i]);
            }
        }

        private void Tile(GameObject cell, MapTile tile)
        {
            _w.Column(cell, TilePad, KitParts.Even(TilePad));
            _kit.Tables.Pickable(cell, _presenter.PickedMap == tile.Key, () => _presenter.PickMap(tile.Key));
            GameObject frame = _w.Node("Thumb", cell.transform);
            KitParts.Size(frame, 0f, TileThumbHeight);
            _cells.Pictures.Draw(_w, (frame, TileThumbHeight), (tile.IsMod ? string.Empty : tile.Key, tile.Title, string.Empty));
            _kit.Tables.Cell(cell.transform, new CellSpec(tile.Title, 0f, TextStyle.Small));
        }

        private void Empty(Transform content, string text) => _kit.Frames.Empty(content, text);
    }
}
