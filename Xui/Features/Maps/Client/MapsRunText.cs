using System;

namespace Xui.Features.Maps.Client
{
    // mapRotation and game take both factions or neither, and game takes its mode before them, so the mode goes in whenever the sides do.
    public static class MapsRunText
    {
        private const string QueueHead = "admin " + MapsCommands.Word + " " + MapsCommands.QueueWord + " ";

        public static string Go(int number, (string Attacking, string Defending) sides) => With($"{MapChangeText.RotationWord} {number}", sides);

        public static string Queue(int number, (string Attacking, string Defending) sides) => With(QueueHead + number, sides);

        public static string Unqueue() => QueueHead + MapsCommands.ClearWord;

        public static string Load((string Map, int SettingsFrom) target, (string Picked, string Rotation) mode, (string Attacking, string Defending) sides)
        {
            string text = $"{MapChangeText.GameWord} {target.Map} {target.SettingsFrom}";
            bool hasSides = HasSides(sides);
            if (hasSides || !string.Equals(mode.Picked, mode.Rotation, StringComparison.OrdinalIgnoreCase)) text += " " + mode.Picked;
            return hasSides ? With(text, sides) : text;
        }

        public static string LoadMod(int rotation) => $"{MapChangeText.GameWord} {MapNames.ModMap} {rotation}";

        public static bool HasSides((string Attacking, string Defending) sides) => sides.Attacking.Length > 0 && sides.Defending.Length > 0;

        private static string With(string text, (string Attacking, string Defending) sides) => HasSides(sides) ? $"{text} {sides.Attacking} {sides.Defending}" : text;
    }
}
