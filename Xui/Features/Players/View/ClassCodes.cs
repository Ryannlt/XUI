using System.Collections.Generic;
using Holdfast.Modding;

namespace Xui.Features.Players.View
{
    // Two letters per class, standing in until the row shows the game's own class sprite from Hud.TryGetPlayerSprites.
    public static class ClassCodes
    {
        private const string None = "-";

        private static readonly Dictionary<PlayerClass, string> Codes = new()
        {
            { PlayerClass.ArmyLineInfantry, "LI" },
            { PlayerClass.LightInfantry, "LT" },
            { PlayerClass.Grenadier, "GR" },
            { PlayerClass.Guard, "GD" },
            { PlayerClass.ArmyInfantryOfficer, "OF" },
            { PlayerClass.Sergeant, "SG" },
            { PlayerClass.Rifleman, "RF" },
            { PlayerClass.Surgeon, "SU" },
            { PlayerClass.Musician, "MU" },
            { PlayerClass.FlagBearer, "FB" },
            { PlayerClass.Hussar, "HU" },
            { PlayerClass.Dragoon, "DR" },
            { PlayerClass.Cannoneer, "CA" },
            { PlayerClass.Sapper, "SA" },
            { PlayerClass.NavalMarine, "MA" },
            { PlayerClass.NavalCaptain, "CP" },
            { PlayerClass.NavalSailor, "SL" },
            { PlayerClass.NavalSailor2, "SL" },
            { PlayerClass.CoastGuard, "CG" },
            { PlayerClass.Carpenter, "CR" },
            { PlayerClass.Customs, "CU" },
        };

        public static string Of(RosterPlayer player) => player.Spawn != null && Codes.TryGetValue(player.Spawn.PlayerClass, out string code) ? code : None;
    }
}
