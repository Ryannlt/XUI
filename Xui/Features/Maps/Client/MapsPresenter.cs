using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Maps.Client
{
    public enum MapsMode
    {
        Rotations,
        AllMaps,
    }

    // Every button sends the rc it shows, so the server checks it as it would a typed one; Go, Restart and Load ask twice.
    public sealed class MapsPresenter
    {
        private const string GoKey = "maps/go/";
        private const string LoadKey = "maps/load/";

        private readonly PanelPresenter _panel;
        private string _readData;
        private bool _hasPicked;

        public MapsPresenter(PanelPresenter panel)
        {
            _panel = panel;
        }

        public MapsData Data { get; private set; } = new();

        public MapsMode Mode { get; private set; }

        public int Picked { get; private set; }

        public (string Attacking, string Defending) SidePicks { get; private set; } = (string.Empty, string.Empty);

        public string PickedMap { get; private set; } = string.Empty;

        public MapLoad Load { get; private set; } = new();

        public MapGroup Group { get; private set; }

        public string ModeFilter { get; private set; } = string.Empty;

        public string Search { get; private set; } = string.Empty;

        public void Show(PanelPage page)
        {
            if (page.Data == _readData) return;

            _readData = page.Data;
            Data = MapsCodec.Read(page.Data);
            if (!_hasPicked && Data.Rotations.Count > 0) Picked = Data.Current > 0 ? Data.Current : 1;
            if (!Data.May.Load) Mode = MapsMode.Rotations;
        }

        public MapRotation PickedRotation() => Picked >= 1 && Picked <= Data.Rotations.Count ? Data.Rotations[Picked - 1] : null;

        public MapTile PickedTile() => PickedMap.Length == 0 ? null : MapTiles.All(Data).Find(t => t.Key == PickedMap);

        public List<MapTile> Shown()
        {
            HashSet<string> inRotation = MapTiles.InRotation(Data);
            return MapTiles.All(Data).FindAll(t => MapTiles.IsIn(Group, t, inRotation) && Passes(t));
        }

        public int CountIn(MapGroup group)
        {
            HashSet<string> inRotation = MapTiles.InRotation(Data);
            return MapTiles.All(Data).FindAll(t => MapTiles.IsIn(group, t, inRotation)).Count;
        }

        public (string Attacking, string Defending) SidesToSend(MapRotation rotation)
        {
            if (SidePicks.Attacking.Length == 0 && SidePicks.Defending.Length == 0) return (string.Empty, string.Empty);

            (string Attacking, string Defending) config = MapsRules.SidesOf(rotation, Data.IsFrontlines);
            return (SidePicks.Attacking.Length > 0 ? SidePicks.Attacking : config.Attacking, SidePicks.Defending.Length > 0 ? SidePicks.Defending : config.Defending);
        }

        public bool IsArmed(string key) => _panel.IsArmed(key);

        public static string GoKeyOf(int number) => GoKey + number;

        public static string LoadKeyOf(string map) => LoadKey + map;

        public void SetMode(MapsMode mode) => Change(() => Mode = mode);

        public void PickRotation(int number) => Change(() =>
        {
            _hasPicked = true;
            Picked = number;
            SidePicks = (string.Empty, string.Empty);
        });

        public void PickSide(bool attacking, string faction) => Change(() => SidePicks = attacking ? (faction, SidePicks.Defending) : (SidePicks.Attacking, faction));

        public void PickMap(string key) => Change(() =>
        {
            PickedMap = key;
            Load = new MapLoad();
        });

        public void EditLoad(Action<MapLoad> edit) => Change(() => edit(Load));

        public void SetGroup(MapGroup group) => Change(() => Group = group);

        public void SetModeFilter(string mode) => Change(() => ModeFilter = mode ?? string.Empty);

        public void SetSearch(string text) => Change(() => Search = text?.Trim() ?? string.Empty);

        public void Go(MapRotation rotation) => Confirmed(GoKeyOf(rotation.Number), MapsRunText.Go(rotation.Number, SidesToSend(rotation)));

        public void Queue(MapRotation rotation) => _panel.RunAction(new PanelAction { Text = MapsRunText.Queue(rotation.Number, SidesToSend(rotation)) });

        public void Unqueue() => _panel.RunAction(new PanelAction { Text = MapsRunText.Unqueue() });

        public void LoadMap(MapTile tile)
        {
            string text = tile.IsMod ? MapsRunText.LoadMod(tile.ModRotation) : MapLoadRules.RunText(Data, tile.Key, Load);
            Confirmed(LoadKeyOf(tile.Key), text);
        }

        private void Confirmed(string key, string text)
        {
            if (!_panel.PressConfirm(key)) _panel.Refresh();
            else _panel.RunAction(new PanelAction { Text = text });
        }

        private bool Passes(MapTile tile)
        {
            if (ModeFilter.Length > 0 && !MapModes.Supports(tile.Key, ModeFilter)) return false;

            return Search.Length == 0 || tile.Title.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0 || tile.Key.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void Change(Action change)
        {
            change();
            _panel.Refresh();
        }
    }
}
