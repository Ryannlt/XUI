using System;
using System.Globalization;

namespace Xui.Features.Maps
{
    public enum MapChange
    {
        None,
        Rotation,
        Game,
    }

    public static class MapChangeText
    {
        public const string RotationWord = "mapRotation";
        public const string GameWord = "game";
        private const string RcPrefix = "rc ";
        private const int ShortestChange = 2;

        // number is the rotation a mapRotation loads, 0 for anything else.
        public static MapChange Read(string input, out int number)
        {
            number = 0;
            string text = (input ?? string.Empty).Trim();
            if (text.StartsWith(RcPrefix, StringComparison.OrdinalIgnoreCase)) text = text.Substring(RcPrefix.Length).TrimStart();
            string[] words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < ShortestChange) return MapChange.None;
            if (Same(words[0], GameWord)) return MapChange.Game;
            if (!Same(words[0], RotationWord) || !int.TryParse(words[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) return MapChange.None;

            return MapChange.Rotation;
        }

        public static string Rotation(QueuedRotation queued) =>
            queued.HasSides ? $"{RotationWord} {queued.Number} {queued.Attacking} {queued.Defending}" : $"{RotationWord} {queued.Number}";

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
