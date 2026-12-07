using System.Collections.Generic;

namespace Xui.Features.Maps.Client
{
    public static class MapsNotes
    {
        public static List<(string Text, bool IsWarning)> Of(MapsData data)
        {
            var notes = new List<(string, bool)>();
            if (data.Status != ConfigStatus.Found) return notes;

            if (data.Current == 0 && data.LoadedMap.Length > 0 && !data.HasMapVoting) notes.Add((ByGame(data), false));
            if (data.HasMapVoting) notes.Add(("Map voting is on, so the players pick the next map when the round ends. Go to and Restart round still work; Queue is off.", false));
            MapRotation unknown = data.Rotations.Find(r => MapNames.Resolve(r.Map).Length == 0);
            if (unknown != null) notes.Add(($"Rotation {unknown.Number} names a map the game doesn't know ({unknown.Map}). The game stops reading the config there, so the rotations after it never load. Fix its map_name line.", true));
            foreach (string missing in data.MissingImports) notes.Add(($"The config imports {missing}, which XUI couldn't read, so the list may be short.", true));
            return notes;
        }

        private static string ByGame(MapsData data)
        {
            string next = data.Next >= 1 && data.Next <= data.Rotations.Count ? $" When this round ends, rotation {data.Next} plays." : string.Empty;
            return $"{MapNames.TitleOf(data.LoadedMap)} was loaded with game, so no rotation is playing.{next}";
        }
    }
}
