using System;
using System.Collections.Generic;

namespace Xui.Features.Maps
{
    public static class MapsRules
    {
        public const string ArenaMode = "MeleeArena";
        private static readonly (string Attacking, string Defending) Defaults = ("British", "French");
        private static readonly (string Attacking, string Defending) FrontlinesDefaults = ("Allied", "Central");

        // The results screen lasts TimeBetweenRounds, 17 s, or 5 s in MeleeArena, before the game loads the next rotation itself (Legacy decompile 24023731).
        // A mapRotation run inside that window replaces the game's own change, so the queue runs 3 s before it ends.
        private const float ResultsSeconds = 17f;
        private const float ArenaResultsSeconds = 5f;
        private const float QueueMargin = 3f;

        public static string TitleOf(MapRotation rotation)
        {
            if (rotation.Title.Length > 0) return rotation.Title;

            string real = MapNames.Resolve(rotation.Map);
            return real.Length > 0 ? MapNames.TitleOf(real) : rotation.Map;
        }

        // A side the config doesn't name plays the game's default: British against French, or Allied against Central on a frontlines_mode server (Ryan, 2026-12-07).
        public static (string Attacking, string Defending) SidesOf(MapRotation rotation, bool frontlines)
        {
            (string Attacking, string Defending) defaults = frontlines ? FrontlinesDefaults : Defaults;
            return (rotation.Attacking.Length > 0 ? rotation.Attacking : defaults.Attacking, rotation.Defending.Length > 0 ? rotation.Defending : defaults.Defending);
        }

        public static float QueueDelay(string mode) => (Same(mode, ArenaMode) ? ArenaResultsSeconds : ResultsSeconds) - QueueMargin;

        // Empty when the pair is one the game keeps, with sides holding the game's spelling; a rotation with no game_mode line is left to the game.
        public static string CheckSides((string Mode, bool Frontlines) rules, (string Attacking, string Defending) asked, out (string Attacking, string Defending) sides)
        {
            sides = asked;
            if (rules.Mode.Length == 0) return string.Empty;

            string attacking = Find(MapModes.FactionsFor(rules.Mode, true, rules.Frontlines), asked.Attacking);
            string defending = Find(MapModes.FactionsFor(rules.Mode, false, rules.Frontlines), asked.Defending);
            if (attacking.Length == 0) return $"{asked.Attacking} can't attack in {rules.Mode}.";
            if (defending.Length == 0) return $"{asked.Defending} can't defend in {rules.Mode}.";
            if (Same(attacking, defending)) return "A faction can't fight itself.";

            sides = (attacking, defending);
            return string.Empty;
        }

        private static string Find(List<string> factions, string asked) => factions.Find(f => Same(f, asked)) ?? string.Empty;

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
