using System;
using System.Collections.Generic;

namespace Xui.Features.Maps
{
    public readonly struct MapName
    {
        public MapName(string name, string title)
        {
            Name = name;
            Title = title;
        }

        public string Name { get; }

        public string Title { get; }
    }

    // A config may still use a map's old name, which the game reads as the map that replaced it, so the tab shows the new one.
    public static partial class MapNames
    {
        public const string ModMap = "ModMap";

        public static IReadOnlyList<MapName> All => Playable;

        // The real map a config's map_name loads, by alias first as the game does, then by name ignoring case; empty when the game knows neither.
        public static string Resolve(string configName)
        {
            string name = (configName ?? string.Empty).Trim();
            if (Aliases.TryGetValue(name, out string real)) return real;
            if (string.Equals(name, ModMap, StringComparison.OrdinalIgnoreCase)) return ModMap;

            foreach (MapName map in Playable)
            {
                if (string.Equals(map.Name, name, StringComparison.OrdinalIgnoreCase)) return map.Name;
            }
            return string.Empty;
        }

        public static string TitleOf(string name)
        {
            foreach (MapName map in Playable)
            {
                if (string.Equals(map.Name, name, StringComparison.OrdinalIgnoreCase)) return map.Title;
            }
            return name ?? string.Empty;
        }
    }
}
