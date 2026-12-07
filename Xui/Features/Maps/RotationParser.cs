using System;
using System.Collections.Generic;

namespace Xui.Features.Maps
{
    // Reads the rotations out of a server config the way ServerConfigurationFileManager does (Legacy decompile 24023731).
    // A global line outside a block is replayed into every rotation started after it, never into earlier ones.
    // An import is followed only from the main file, and a rotation left open at a new start or at the end is dropped.
    public static class RotationParser
    {
        private const string Import = "import";
        private const string LoadMod = "load_mod";
        private static readonly string[] GlobalKeys = { "round_time_minutes", "game_type" };

        public static List<string> ImportsOf(string text)
        {
            var imports = new List<string>();
            foreach (string raw in Lines(text))
            {
                ConfigLine line = ConfigLine.Read(raw);
                if (line.Is(Import) && line.Value.Length > 0) imports.Add(line.Value);
            }
            return imports;
        }

        // imported holds each import's text by the name the config gave it; a missing one is reported and skipped.
        public static RotationConfig Parse(string text, IReadOnlyDictionary<string, string> imported)
        {
            var state = new ParseState();
            foreach (string raw in Lines(text))
            {
                ConfigLine line = ConfigLine.Read(raw);
                if (line.Is(Import)) ReadImport(line.Value, imported, state);
                else state.Take(line);
            }
            return state.Config;
        }

        private static void ReadImport(string name, IReadOnlyDictionary<string, string> imported, ParseState state)
        {
            if (imported == null || !imported.TryGetValue(name, out string text) || text == null)
            {
                state.Config.MissingImports.Add(name);
                return;
            }
            foreach (string raw in Lines(text))
            {
                ConfigLine line = ConfigLine.Read(raw);
                if (!line.Is(Import)) state.Take(line);
            }
        }

        private static string[] Lines(string text) => (text ?? string.Empty).Replace("\r", string.Empty).Split('\n');

        private sealed class ParseState
        {
            private readonly List<ConfigLine> _globals = new();
            private MapRotation _open;

            public RotationConfig Config { get; } = new();

            public void Take(ConfigLine line)
            {
                if (line.IsEmpty) return;
                if (IsText(line, ConfigLine.RotationStart)) Start();
                else if (IsText(line, ConfigLine.RotationEnd)) End();
                else if (line.Is("map_voting_enabled")) Config.HasMapVoting = IsTrue(line.Value);
                else if (line.Is("map_rotation_start_randomise")) Config.HasRandomStart = IsTrue(line.Value);
                else if (line.Is("frontlines_mode")) Config.IsFrontlines = IsTrue(line.Value);
                else if (_open != null) Apply(_open, line);
                else if (Array.Exists(GlobalKeys, line.Is)) _globals.Add(line);
            }

            private void Start()
            {
                _open = new MapRotation();
                foreach (ConfigLine global in _globals) Apply(_open, global);
            }

            private void End()
            {
                if (_open == null) return;

                _open.Number = Config.Rotations.Count + 1;
                Config.Rotations.Add(_open);
                _open = null;
            }

            private static bool IsText(ConfigLine line, string text) => string.Equals(line.Text, text, StringComparison.OrdinalIgnoreCase);

            private static bool IsTrue(string value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static void Apply(MapRotation rotation, ConfigLine line)
        {
            string value = line.Value;
            switch (line.Key.ToLowerInvariant())
            {
                case "map_name": rotation.Map = value; break;
                case "map_name_override": rotation.Title = SecretText.IsSecret(value) ? string.Empty : value; break;
                case "game_mode": rotation.Mode = value; break;
                case "faction_attacking": rotation.Attacking = value; break;
                case "faction_defending": rotation.Defending = value; break;
                case "round_time_minutes": rotation.RoundMinutes = value; break;
                case "nature_preset": rotation.Weather = value; break;
                case "game_type": rotation.GameType = value; break;
                case LoadMod: AddMod(rotation, value); break;
            }
        }

        private static void AddMod(MapRotation rotation, string value)
        {
            string id = value.Split(' ')[0];
            if (ulong.TryParse(id, out _)) rotation.Mods.Add(id);
        }
    }
}
