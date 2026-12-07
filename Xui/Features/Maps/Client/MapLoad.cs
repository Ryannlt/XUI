using System;
using System.Collections.Generic;

namespace Xui.Features.Maps.Client
{
    public sealed class MapLoad
    {
        public int SettingsFrom { get; set; }

        public string Mode { get; set; } = string.Empty;

        public string Attacking { get; set; } = string.Empty;

        public string Defending { get; set; } = string.Empty;
    }

    public static class MapLoadRules
    {
        private const int FirstRotation = 1;

        // The rotation picked, else the first that isn't a mod map, else 1, since game needs one even when XUI can't read the config.
        public static int SettingsFrom(MapsData data, MapLoad load)
        {
            if (load.SettingsFrom > 0) return load.SettingsFrom;

            MapRotation stock = data.Rotations.Find(r => !MapTiles.IsModMap(r));
            return stock?.Number ?? FirstRotation;
        }

        // The settings rotation's mode when the map has it; otherwise the map's first, which then has to be sent.
        public static string RotationMode(MapsData data, string map, int settingsFrom)
        {
            IReadOnlyList<string> modes = MapModes.Of(map);
            string mode = settingsFrom >= 1 && settingsFrom <= data.Rotations.Count ? data.Rotations[settingsFrom - 1].Mode : string.Empty;
            if (MapModes.Supports(map, mode)) return mode;

            return modes.Count > 0 ? modes[0] : string.Empty;
        }

        public static string Mode(MapsData data, string map, MapLoad load) => load.Mode.Length > 0 ? load.Mode : RotationMode(data, map, SettingsFrom(data, load));

        // The pair is sent only when both are picked; one alone would be dropped by the game.
        public static (string Attacking, string Defending) Sides(MapLoad load) => MapsRunText.HasSides((load.Attacking, load.Defending)) ? (load.Attacking, load.Defending) : (string.Empty, string.Empty);

        public static string RunText(MapsData data, string map, MapLoad load)
        {
            int from = SettingsFrom(data, load);
            string rotationMode = from >= 1 && from <= data.Rotations.Count ? data.Rotations[from - 1].Mode : string.Empty;
            return MapsRunText.Load((map, from), (Mode(data, map, load), rotationMode), Sides(load));
        }

        public static List<string> Choices(string mode, bool attacking, (bool Frontlines, string Other) context)
        {
            List<string> factions = MapModes.FactionsFor(mode, attacking, context.Frontlines);
            factions.RemoveAll(f => string.Equals(f, context.Other, StringComparison.OrdinalIgnoreCase));
            return factions;
        }
    }
}
