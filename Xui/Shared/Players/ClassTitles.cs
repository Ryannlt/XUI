using System.Collections.Generic;
using Holdfast.Modding;

namespace Xui.Shared.Players
{
    public static class ClassTitles
    {
        private const string NotSpawned = "Not spawned";

        private static readonly Dictionary<PlayerClass, string> Titles = new()
        {
            { PlayerClass.ArmyLineInfantry, "Line infantry" },
            { PlayerClass.NavalMarine, "Marine" },
            { PlayerClass.NavalCaptain, "Captain" },
            { PlayerClass.NavalSailor, "Sailor" },
            { PlayerClass.NavalSailor2, "Sailor" },
            { PlayerClass.ArmyInfantryOfficer, "Officer" },
            { PlayerClass.CoastGuard, "Coast guard" },
            { PlayerClass.Carpenter, "Carpenter" },
            { PlayerClass.Surgeon, "Surgeon" },
            { PlayerClass.Rifleman, "Rifleman" },
            { PlayerClass.LightInfantry, "Light infantry" },
            { PlayerClass.FlagBearer, "Flag bearer" },
            { PlayerClass.Customs, "Customs" },
            { PlayerClass.Guard, "Guard" },
            { PlayerClass.Grenadier, "Grenadier" },
            { PlayerClass.Musician, "Musician" },
            { PlayerClass.Sergeant, "Sergeant" },
            { PlayerClass.Cannoneer, "Cannoneer" },
            { PlayerClass.Sapper, "Sapper" },
            { PlayerClass.Hussar, "Hussar" },
            { PlayerClass.Dragoon, "Dragoon" },
        };

        public static IReadOnlyDictionary<PlayerClass, string> All => Titles;

        // A class the game adds later shows under its own name.
        public static string Of(PlayerClass playerClass) => Titles.TryGetValue(playerClass, out string title) ? title : playerClass.ToString();

        public static string Of(IPlayer player) => player.Spawn != null ? Of(player.Spawn.PlayerClass) : NotSpawned;
    }
}
