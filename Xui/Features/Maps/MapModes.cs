using System;
using System.Collections.Generic;

namespace Xui.Features.Maps
{
    public sealed class ModeFactions
    {
        public ModeFactions(string[] allowed, string[] attackersOnly)
        {
            Allowed = allowed;
            AttackersOnly = attackersOnly;
        }

        public string[] Allowed { get; }

        public string[] AttackersOnly { get; }
    }

    // mapRotation and game refuse a mode the map doesn't support, but swap a refused faction pair for British vs French with no error, so the tab checks factions before it sends.
    // Allied and Central are the Frontlines factions, allowed only on a frontlines_mode server and then the only ones (GameplayModeInfoRepository.AllowedFactionInGameMode).
    public static partial class MapModes
    {
        private static readonly string[] FrontlinesFactions = { "Allied", "Central" };

        // Only modes some map supports: HBox's Custom mode has faction rules for mod maps but no map of the game's own.
        public static IEnumerable<string> Modes
        {
            get
            {
                var modes = new List<string>(Factions.Keys);
                modes.RemoveAll(mode => !IsSupportedAnywhere(mode));
                modes.Sort(StringComparer.Ordinal);
                return modes;
            }
        }

        private static bool IsSupportedAnywhere(string mode)
        {
            foreach (string map in Supported.Keys)
            {
                if (Supports(map, mode)) return true;
            }
            return false;
        }

        // Empty for a map the game can't load; a ModMap is never checked by the game, so it is empty too.
        public static IReadOnlyList<string> Of(string map) => Supported.TryGetValue(map ?? string.Empty, out string[] modes) ? modes : Array.Empty<string>();

        public static bool Supports(string map, string mode)
        {
            foreach (string supported in Of(map))
            {
                if (Same(supported, mode)) return true;
            }
            return false;
        }

        public static List<string> FactionsFor(string mode, bool attacking, bool frontlines)
        {
            var factions = new List<string>();
            if (!Factions.TryGetValue(mode ?? string.Empty, out ModeFactions rules)) return factions;

            AddAllowed(factions, rules.Allowed, frontlines);
            if (attacking) AddAllowed(factions, rules.AttackersOnly, frontlines);
            return factions;
        }

        public static bool IsValidPair(string mode, (string Attacking, string Defending) pair, bool frontlines)
        {
            if (Same(pair.Attacking, pair.Defending)) return false;

            return FactionsFor(mode, true, frontlines).Exists(f => Same(f, pair.Attacking)) && FactionsFor(mode, false, frontlines).Exists(f => Same(f, pair.Defending));
        }

        private static void AddAllowed(List<string> factions, string[] from, bool frontlines)
        {
            foreach (string faction in from)
            {
                if (Array.Exists(FrontlinesFactions, f => Same(f, faction)) == frontlines && !factions.Contains(faction)) factions.Add(faction);
            }
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
