using System;
using System.Collections.Generic;

namespace Xui.Features.Maps.Client
{
    public enum MapGroup
    {
        All,
        InRotation,
        Land,
        Naval,
        Coastal,
        Arena,
        Frontlines,
        AmericanRevolution,
        Modded,
    }

    public sealed class MapTile
    {
        // The game's map name, or ModPrefix and the rotation number for a mod map.
        public string Key { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        // The rotation that loads a mod map; 0 for the game's own maps.
        public int ModRotation { get; set; }

        public IReadOnlyList<string> Modes { get; set; } = Array.Empty<string>();

        public bool IsMod => ModRotation > 0;
    }

    // All maps: every map the game can load with a mode, plus each ModMap rotation, in rotation first and then by title (Ryan, 2026-12-06).
    public static class MapTiles
    {
        public const string ModPrefix = "mod:";

        private static readonly (MapGroup Group, string Label)[] Labels =
        {
            (MapGroup.All, "All"), (MapGroup.InRotation, "In rotation"), (MapGroup.Land, "Land"), (MapGroup.Naval, "Naval"), (MapGroup.Coastal, "Coastal"), (MapGroup.Arena, "Arena"),
            (MapGroup.Frontlines, "Frontlines"), (MapGroup.AmericanRevolution, "American Revolution"), (MapGroup.Modded, "Modded"),
        };

        public static List<MapTile> All(MapsData data)
        {
            HashSet<string> inRotation = InRotation(data);
            var tiles = new List<MapTile>();
            foreach (MapName map in MapNames.All)
            {
                IReadOnlyList<string> modes = MapModes.Of(map.Name);
                if (modes.Count > 0) tiles.Add(new MapTile { Key = map.Name, Title = map.Title, Modes = modes });
            }
            foreach (MapRotation rotation in data.Rotations)
            {
                if (IsModMap(rotation)) tiles.Add(new MapTile { Key = ModPrefix + rotation.Number, Title = ModTitle(rotation), ModRotation = rotation.Number });
            }
            tiles.Sort((a, b) => Order(a, b, inRotation));
            return tiles;
        }

        private static int Order(MapTile a, MapTile b, HashSet<string> inRotation)
        {
            int rotationFirst = inRotation.Contains(b.Key).CompareTo(inRotation.Contains(a.Key));
            return rotationFirst != 0 ? rotationFirst : string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
        }

        public static HashSet<string> InRotation(MapsData data)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (MapRotation rotation in data.Rotations) keys.Add(IsModMap(rotation) ? ModPrefix + rotation.Number : MapNames.Resolve(rotation.Map));
            return keys;
        }

        public static bool IsIn(MapGroup group, MapTile tile, HashSet<string> inRotation) => group switch
        {
            MapGroup.InRotation => inRotation.Contains(tile.Key),
            MapGroup.Land => Has(tile, mode => mode.StartsWith("Army", StringComparison.Ordinal)),
            MapGroup.Naval => Has(tile, mode => mode.StartsWith("Naval", StringComparison.Ordinal)),
            MapGroup.Coastal => Has(tile, mode => mode == "CoastalSiege"),
            MapGroup.Arena => Has(tile, mode => mode == MapsRules.ArenaMode),
            MapGroup.Frontlines => Has(tile, mode => mode == "Offensive" || mode == "Invasion"),
            MapGroup.AmericanRevolution => Has(tile, mode => mode.StartsWith("AR", StringComparison.Ordinal)),
            MapGroup.Modded => tile.IsMod,
            _ => true,
        };

        public static string Label(MapGroup group) => Array.Find(Labels, l => l.Group == group).Label;

        public static IEnumerable<MapGroup> Groups() => (MapGroup[])Enum.GetValues(typeof(MapGroup));

        public static bool IsModMap(MapRotation rotation) => string.Equals(MapNames.Resolve(rotation.Map), MapNames.ModMap, StringComparison.Ordinal);

        public static string ModTitle(MapRotation rotation) => rotation.Title.Length > 0 ? rotation.Title : $"Mod map, rotation {rotation.Number}";

        private static bool Has(MapTile tile, Predicate<string> test)
        {
            foreach (string mode in tile.Modes)
            {
                if (test(mode)) return true;
            }
            return false;
        }
    }
}
