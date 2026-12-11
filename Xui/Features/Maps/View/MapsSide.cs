using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Maps.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Maps.View
{
    public sealed class MapsSide
    {
        private const float PictureShare = 9f / 16f;

        private readonly MapFaces _cells;
        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly MapsPresenter _presenter;
        private readonly MapsMapSide _map;
        private float _width;

        public MapsSide(MapFaces cells, MapsPresenter presenter)
        {
            _cells = cells;
            _kit = cells.Kit;
            _w = cells.Kit.Parts;
            _presenter = presenter;
            _map = new MapsMapSide(cells, presenter);
        }

        public void Build(Transform column, float width)
        {
            _width = width;
            if (_presenter.Mode == MapsMode.AllMaps) _map.Build(column, this);
            else if (_presenter.Data.Status == ConfigStatus.Found && _presenter.PickedRotation() is MapRotation rotation) Rotation(column, rotation);
            else _kit.Frames.Note(column, "Pick a rotation.", TextStyle.SmallDim);
        }

        public void Picture(Transform column, (string Map, string Title, string Weather) map)
        {
            GameObject frame = _w.Node("Picture", column);
            float height = _width * PictureShare;
            KitParts.Size(frame, 0f, height);
            _cells.Pictures.Draw(_w, (frame, height), map);
        }

        private void Rotation(Transform column, MapRotation rotation)
        {
            Picture(column, MapsTexts.PictureOf(rotation));
            _kit.Frames.Title(column, MapsRules.TitleOf(rotation), TextStyle.Heading);
            foreach (string line in Subtitles(rotation)) _kit.Frames.Note(column, line, TextStyle.SmallDim);
            _kit.Frames.Facts(column, Facts(rotation));
            if (MapNames.Resolve(rotation.Map).Length == 0)
            {
                _kit.Frames.Note(column, "The game doesn't know this map name, so going to this rotation would fail.", TextStyle.Small.Colored(Palette.Refused));
                return;
            }
            if (rotation.Mode.Length > 0 && (_presenter.Data.May.Go || _presenter.Data.May.Queue)) SidePicks(column, rotation);
            Buttons(column, rotation);
        }

        private static List<string> Subtitles(MapRotation rotation)
        {
            var lines = new List<string>();
            string real = MapNames.Resolve(rotation.Map);
            if (MapTiles.IsModMap(rotation)) lines.Add("A mod map, loaded with this rotation's mods.");
            else if (rotation.Title.Length > 0 && real.Length > 0) lines.Add(MapNames.TitleOf(real));
            if (real.Length > 0 && !string.Equals(real, rotation.Map, StringComparison.OrdinalIgnoreCase)) lines.Add($"The config says {rotation.Map}, which the game loads as {MapNames.TitleOf(real)}.");
            return lines;
        }

        private static List<(string, string)> Facts(MapRotation rotation) => new()
        {
            ("Mode", rotation.Mode.Length > 0 ? MapsTexts.Words(rotation.Mode) : "The game's default"), ("Round time", MapsTexts.Clock(rotation.RoundMinutes)),
            ("Weather", rotation.Weather.Length > 0 ? MapsTexts.Words(rotation.Weather) : "The game's pick"), ("Game type", rotation.GameType.Length > 0 ? rotation.GameType : "Standard"),
            ("Mods", rotation.Mods.Count > 0 ? string.Join(", ", rotation.Mods) : "None"),
        };

        private void SidePicks(Transform column, MapRotation rotation)
        {
            (string attacking, string defending) = _presenter.SidePicks;
            bool frontlines = _presenter.Data.IsFrontlines;
            (string Attacking, string Defending) config = MapsRules.SidesOf(rotation, _presenter.Data.IsFrontlines);
            SideDropdown(column, (true, config.Attacking, attacking), MapLoadRules.Choices(rotation.Mode, true, (frontlines, defending.Length > 0 ? defending : config.Defending)));
            SideDropdown(column, (false, config.Defending, defending), MapLoadRules.Choices(rotation.Mode, false, (frontlines, attacking.Length > 0 ? attacking : config.Attacking)));
        }

        private void SideDropdown(Transform column, (bool Attacking, string Config, string Picked) side, List<string> factions)
        {
            List<string> others = factions.FindAll(f => !string.Equals(f, side.Config, StringComparison.OrdinalIgnoreCase));
            _cells.SideDropdown(column, (side.Attacking, side.Picked, $"{side.Config} (config)"), (others, f => _presenter.PickSide(side.Attacking, f)));
        }

        private void Buttons(Transform column, MapRotation rotation)
        {
            MapsData data = _presenter.Data;
            bool isNow = rotation.Number == data.Current;
            Transform row = _kit.Frames.ButtonRow(column);
            if (data.May.Go)
            {
                string label = isNow ? "Restart round" : $"Go to {rotation.Number}";
                _kit.Buttons.Press(row.transform, new ButtonSpec(label, () => _presenter.Go(rotation), true, MapsPresenter.GoKeyOf(rotation.Number)));
            }
            if (data.May.Queue && !data.HasMapVoting)
            {
                bool isQueued = rotation.Number == data.Queued.Number;
                _kit.Buttons.Press(row.transform, isQueued ? new ButtonSpec("Unqueue", _presenter.Unqueue) : new ButtonSpec("Queue next", () => _presenter.Queue(rotation)));
            }
            string restart = isNow && data.May.Go ? "Restart round loads this rotation again, as the game does at a new round. " : string.Empty;
            string queue = data.May.Queue && !data.HasMapVoting ? "Queue next plays this rotation when the round ends, instead of the next one. XUI changes the map near the end of the results screen." : string.Empty;
            if (restart.Length + queue.Length > 0) _kit.Frames.Note(column, restart + queue, TextStyle.SmallDim);
        }

    }
}
