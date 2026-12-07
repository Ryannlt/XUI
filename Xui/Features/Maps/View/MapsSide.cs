using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Maps.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Maps.View
{
    public sealed class MapsSide
    {
        private const float PictureShare = 9f / 16f;

        private readonly MapsCells _cells;
        private readonly Widgets _w;
        private readonly MapsPresenter _presenter;
        private readonly MapsMapSide _map;
        private float _width;

        public MapsSide(MapsCells cells, MapsPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _presenter = presenter;
            _map = new MapsMapSide(cells, presenter);
        }

        public void Build(Transform column, float width)
        {
            _width = width;
            if (_presenter.Mode == MapsMode.AllMaps) _map.Build(column, this);
            else if (_presenter.Data.Status == ConfigStatus.Found && _presenter.PickedRotation() is MapRotation rotation) Rotation(column, rotation);
            else _cells.Note(column, "Pick a rotation.", TextStyle.SmallDim);
        }

        public void Picture(Transform column, (string Map, string Title, string Weather) map)
        {
            GameObject frame = _w.Node("Picture", column);
            float height = _width * PictureShare;
            Widgets.Size(frame, 0f, height);
            _cells.Pictures.Draw(_w, (frame, height), map);
        }

        private void Rotation(Transform column, MapRotation rotation)
        {
            Picture(column, MapsTexts.PictureOf(rotation));
            Heading(column, MapsRules.TitleOf(rotation));
            foreach (string line in Subtitles(rotation)) _cells.Note(column, line, TextStyle.SmallDim);
            foreach ((string key, string value) in Facts(rotation)) _cells.Note(column, $"{key}: {value}", TextStyle.Small);
            if (MapNames.Resolve(rotation.Map).Length == 0)
            {
                _cells.Note(column, "The game doesn't know this map name, so going to this rotation would fail.", TextStyle.Small.Colored(Palette.Accent));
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
            var request = new PopupRequest { Current = side.Picked, Picked = f => _presenter.PickSide(side.Attacking, f) };
            request.Choices.Add(new PanelChoice { Value = string.Empty, Label = $"{side.Config} (config)" });
            foreach (string faction in factions)
            {
                if (string.Equals(faction, side.Config, StringComparison.OrdinalIgnoreCase)) continue;

                request.Choices.Add(new PanelChoice { Value = faction, Label = faction });
                request.Colors[faction] = MapsCells.FactionColor(faction);
            }
            _cells.Dropdown(_cells.Labeled(column, side.Attacking ? "Attacking" : "Defending", side.Picked.Length > 0), request);
        }

        private void Buttons(Transform column, MapRotation rotation)
        {
            MapsData data = _presenter.Data;
            bool isNow = rotation.Number == data.Current;
            GameObject row = ButtonRow(column);
            if (data.May.Go)
            {
                var go = new ButtonSpec(isNow ? "Restart round" : $"Go to {rotation.Number}", () => _presenter.Go(rotation), true);
                Widgets.Arm(_w.Press(row.transform, go), go, _presenter.IsArmed(MapsPresenter.GoKeyOf(rotation.Number)));
            }
            if (data.May.Queue && !data.HasMapVoting)
            {
                bool isQueued = rotation.Number == data.Queued.Number;
                _w.Press(row.transform, isQueued ? new ButtonSpec("Unqueue", _presenter.Unqueue) : new ButtonSpec("Queue next", () => _presenter.Queue(rotation)));
            }
            string restart = isNow && data.May.Go ? "Restart round loads this rotation again, as the game does at a new round. " : string.Empty;
            string queue = data.May.Queue && !data.HasMapVoting ? "Queue next plays this rotation when the round ends, instead of the next one. XUI changes the map near the end of the results screen." : string.Empty;
            if (restart.Length + queue.Length > 0) _cells.Note(column, restart + queue, TextStyle.SmallDim);
        }

        public void Heading(Transform column, string title)
        {
            TextMeshProUGUI heading = _w.Text(column, title, TextStyle.Heading);
            Widgets.Size(heading.gameObject, 0f, Sizes.Control);
        }

        public GameObject ButtonRow(Transform column)
        {
            GameObject row = _w.Node("Buttons", column);
            Widgets.Size(row, 0f, Sizes.Control);
            _w.Row(row, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }
    }
}
