using System;
using System.Collections.Generic;

namespace Xui.Features.Maps
{
    // The map OnRoundDetails names is the MapNames word, or the mod's name for a ModMap (Legacy MapVotingManager.GetMapName).
    // XUI's own change wins when it matches; otherwise the game went on from the last rotation, skipping any its player count rules out, so the first match after it is taken.
    public static class CurrentRotation
    {
        // expected is the rotation XUI itself last asked for, and last the one it saw playing before this map; 0 for neither.
        public static int Find(IReadOnlyList<MapRotation> rotations, (string Map, string Mode) loaded, (int Expected, int Last) known)
        {
            if (rotations.Count == 0) return 0;
            if (IsIn(rotations, known.Expected) && Matches(rotations[known.Expected - 1], loaded.Map, loaded.Mode)) return known.Expected;

            int start = IsIn(rotations, known.Last) ? known.Last : 0;
            for (int step = 1; step <= rotations.Count; step++)
            {
                int number = (start + step - 1) % rotations.Count + 1;
                if (Matches(rotations[number - 1], loaded.Map, loaded.Mode)) return number;
            }
            return 0;
        }

        public static int After(int current, int count) => count == 0 ? 0 : current % count + 1;

        public static bool Matches(MapRotation rotation, string loadedMap, string loadedMode)
        {
            if (rotation.Mode.Length > 0 && !Same(rotation.Mode, loadedMode)) return false;

            string map = MapNames.Resolve(rotation.Map);
            if (Same(map, MapNames.ModMap)) return IsModMapName(MapNames.Resolve(loadedMap));

            return map.Length > 0 && Same(map, MapNames.Resolve(loadedMap));
        }

        // A mod map's round details name the mod, which the game doesn't know; ModMap itself is taken too, in case HBox names it so.
        private static bool IsModMapName(string resolved) => resolved.Length == 0 || Same(resolved, MapNames.ModMap);

        private static bool IsIn(IReadOnlyList<MapRotation> rotations, int number) => number >= 1 && number <= rotations.Count;

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
