using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Features.Maps.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Maps.View
{
    // A mod map loads with the rotation that names it, since game ModMap takes that rotation's mods.
    public sealed class MapsMapSide
    {
        private readonly MapsCells _cells;
        private readonly Widgets _w;
        private readonly MapsPresenter _presenter;

        public MapsMapSide(MapsCells cells, MapsPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _presenter = presenter;
        }

        public void Build(Transform column, MapsSide side)
        {
            MapTile tile = _presenter.PickedTile();
            if (tile == null) _cells.Note(column, "Pick a map to load it now, any map the game has, in or out of the rotation.", TextStyle.SmallDim);
            else if (tile.IsMod) ModMap(column, side, tile);
            else StockMap(column, side, tile);
        }

        private void StockMap(Transform column, MapsSide side, MapTile tile)
        {
            MapsData data = _presenter.Data;
            MapLoad load = _presenter.Load;
            int from = MapLoadRules.SettingsFrom(data, load);
            string rotationMode = MapLoadRules.RotationMode(data, tile.Key, from);
            string mode = MapLoadRules.Mode(data, tile.Key, load);
            side.Picture(column, (tile.Key, tile.Title, string.Empty));
            side.Heading(column, tile.Title);
            if (data.Status == ConfigStatus.Found) Settings(column, from);
            Mode(column, tile, rotationMode);
            Faction(column, (true, mode));
            Faction(column, (false, mode));
            LoadButton(side.ButtonRow(column).transform, tile);
            _cells.Note(column, $"Modes: {string.Join(", ", new List<string>(tile.Modes).ConvertAll(MapsTexts.Words))}", TextStyle.Small);
            _cells.Note(column, Help(load), TextStyle.SmallDim);
        }

        private void ModMap(Transform column, MapsSide side, MapTile tile)
        {
            MapRotation rotation = _presenter.Data.Rotations[tile.ModRotation - 1];
            side.Picture(column, (string.Empty, tile.Title, rotation.Weather));
            side.Heading(column, tile.Title);
            _cells.Note(column, $"Rotation: {rotation.Number}", TextStyle.Small);
            _cells.Note(column, $"Mode: {(rotation.Mode.Length > 0 ? MapsTexts.Words(rotation.Mode) : "The game's default")}", TextStyle.Small);
            _cells.Note(column, $"Mods: {string.Join(", ", rotation.Mods)}", TextStyle.Small);
            LoadButton(side.ButtonRow(column).transform, tile);
            _cells.Note(column, $"A mod map loads with the mods of the rotation that names it, so this runs game ModMap {rotation.Number}. The game can't tell which modes a mod map has, so it keeps that rotation's mode.", TextStyle.SmallDim);
        }

        private void Settings(Transform column, int from)
        {
            var request = new PopupRequest { Current = from.ToString(), Picked = v => _presenter.EditLoad(l => l.SettingsFrom = int.Parse(v)) };
            foreach (MapRotation rotation in _presenter.Data.Rotations)
            {
                if (!MapTiles.IsModMap(rotation)) request.Choices.Add(new PanelChoice { Value = rotation.Number.ToString(), Label = $"From rotation {rotation.Number}, {MapsRules.TitleOf(rotation)}" });
            }
            if (request.Choices.Count > 0) _cells.Dropdown(_cells.Labeled(column, "Settings", _presenter.Load.SettingsFrom > 0), request);
        }

        private void Mode(Transform column, MapTile tile, string rotationMode)
        {
            var request = new PopupRequest { Current = _presenter.Load.Mode, Picked = m => _presenter.EditLoad(l => SetMode(l, m)) };
            request.Choices.Add(new PanelChoice { Value = string.Empty, Label = $"{MapsTexts.Words(rotationMode)} (rotation's)" });
            foreach (string mode in tile.Modes)
            {
                if (!string.Equals(mode, rotationMode, StringComparison.OrdinalIgnoreCase)) request.Choices.Add(new PanelChoice { Value = mode, Label = MapsTexts.Words(mode) });
            }
            _cells.Dropdown(_cells.Labeled(column, "Mode", _presenter.Load.Mode.Length > 0), request);
        }

        // A new mode can rule out the factions already picked, so they go back to the rotation's.
        private static void SetMode(MapLoad load, string mode)
        {
            load.Mode = mode;
            load.Attacking = load.Defending = string.Empty;
        }

        private void Faction(Transform column, (bool Attacking, string Mode) side)
        {
            MapLoad load = _presenter.Load;
            string picked = side.Attacking ? load.Attacking : load.Defending;
            string other = side.Attacking ? load.Defending : load.Attacking;
            var request = new PopupRequest { Current = picked, Picked = f => _presenter.EditLoad(l => Pick(l, side.Attacking, f)) };
            request.Choices.Add(new PanelChoice { Value = string.Empty, Label = "The rotation's" });
            foreach (string faction in MapLoadRules.Choices(side.Mode, side.Attacking, (_presenter.Data.IsFrontlines, other)))
            {
                request.Choices.Add(new PanelChoice { Value = faction, Label = faction });
                request.Colors[faction] = MapsCells.FactionColor(faction);
            }
            _cells.Dropdown(_cells.Labeled(column, side.Attacking ? "Attacking" : "Defending", picked.Length > 0), request);
        }

        private static void Pick(MapLoad load, bool attacking, string faction)
        {
            if (attacking) load.Attacking = faction;
            else load.Defending = faction;
        }

        private void LoadButton(Transform row, MapTile tile)
        {
            var spec = new ButtonSpec($"Load {tile.Title}", () => _presenter.LoadMap(tile), true);
            Widgets.Arm(_w.Press(row, spec), spec, _presenter.IsArmed(MapsPresenter.LoadKeyOf(tile.Key)));
        }

        private static string Help(MapLoad load)
        {
            bool onlyOne = (load.Attacking.Length > 0) != (load.Defending.Length > 0);
            return onlyOne
                ? "Pick both sides, or neither: the game ignores one on its own."
                : "Only this map's modes are offered, and only the factions each mode allows. Everything else comes from the rotation picked in Settings. The server then goes on from the rotation it last played.";
        }
    }
}
