using System;
using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Shared.Players;

namespace Xui.Features.Players
{
    // The words a search knows besides names, after the shorthand admins use in game.
    // A word of four letters or more also matches the start of a class or faction name, and a plural matches its singular.
    public static class SearchWords
    {
        private const int MinPrefix = 4;

        private static readonly Dictionary<PlayerClass, string> ClassNames = new()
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

        private static readonly PlayerClass[] Cavalry = { PlayerClass.Hussar, PlayerClass.Dragoon };
        private static readonly PlayerClass[] Skirmishers = { PlayerClass.Rifleman, PlayerClass.LightInfantry };
        private static readonly PlayerClass[] Infantry =
        {
            PlayerClass.ArmyLineInfantry, PlayerClass.LightInfantry, PlayerClass.Grenadier, PlayerClass.Guard, PlayerClass.Rifleman,
        };
        private static readonly PlayerClass[] Officers = { PlayerClass.ArmyInfantryOfficer, PlayerClass.NavalCaptain };
        private static readonly PlayerClass[] Artillery = { PlayerClass.Cannoneer, PlayerClass.Sapper };
        private static readonly PlayerClass[] Support = { PlayerClass.Surgeon, PlayerClass.Musician, PlayerClass.FlagBearer, PlayerClass.Sapper, PlayerClass.Carpenter };
        private static readonly PlayerClass[] Naval =
        {
            PlayerClass.NavalMarine, PlayerClass.NavalCaptain, PlayerClass.NavalSailor, PlayerClass.NavalSailor2, PlayerClass.CoastGuard,
            PlayerClass.Customs, PlayerClass.Carpenter,
        };
        private static readonly PlayerClass[] Sailors = { PlayerClass.NavalSailor, PlayerClass.NavalSailor2 };

        private static readonly Dictionary<string, PlayerClass[]> ClassWords = new()
        {
            { "line", new[] { PlayerClass.ArmyLineInfantry } },
            { "li", new[] { PlayerClass.LightInfantry } },
            { "officer", Officers },
            { "sgt", new[] { PlayerClass.Sergeant } },
            { "nco", new[] { PlayerClass.Sergeant } },
            { "medic", new[] { PlayerClass.Surgeon } },
            { "doc", new[] { PlayerClass.Surgeon } },
            { "flag", new[] { PlayerClass.FlagBearer } },
            { "drummer", new[] { PlayerClass.Musician } },
            { "drum", new[] { PlayerClass.Musician } },
            { "fifer", new[] { PlayerClass.Musician } },
            { "piper", new[] { PlayerClass.Musician } },
            { "gunner", new[] { PlayerClass.Cannoneer } },
            { "engineer", new[] { PlayerClass.Sapper } },
            { "cav", Cavalry },
            { "cavalry", Cavalry },
            { "horse", Cavalry },
            { "skirm", Skirmishers },
            { "skirmisher", Skirmishers },
            { "infantry", Infantry },
            { "arty", Artillery },
            { "artillery", Artillery },
            { "support", Support },
            { "naval", Naval },
            { "navy", Naval },
            { "sailor", Sailors },
        };

        private static readonly FactionCountry[] Britain = { FactionCountry.British, FactionResolver.ArBritish };
        private static readonly FactionCountry[] America = { FactionResolver.ArAmerican };

        private static readonly Dictionary<string, FactionCountry[]> FactionWords = new()
        {
            { "british", Britain },
            { "brit", Britain },
            { "britain", Britain },
            { "england", Britain },
            { "english", Britain },
            { "uk", Britain },
            { "american", America },
            { "america", America },
            { "usa", America },
            { "continental", America },
            { "france", new[] { FactionCountry.French } },
            { "prussia", new[] { FactionCountry.Prussian } },
            { "russia", new[] { FactionCountry.Russian } },
            { "italy", new[] { FactionCountry.Italian } },
            { "austria", new[] { FactionCountry.Austrian } },
            { "spain", new[] { FactionCountry.Spanish } },
            { "pirate", new[] { FactionCountry.Privateer } },
        };

        private static readonly FactionCountry[] Factions =
        {
            FactionCountry.British, FactionCountry.French, FactionCountry.Prussian, FactionCountry.Russian, FactionCountry.Italian,
            FactionCountry.Allied, FactionCountry.Central, FactionCountry.Austrian, FactionCountry.Privateer, FactionCountry.Spanish,
            FactionResolver.ArBritish, FactionResolver.ArAmerican,
        };

        private static readonly Dictionary<string, PlayerSide> Sides = new()
        {
            { "att", PlayerSide.Attacking },
            { "attack", PlayerSide.Attacking },
            { "attacker", PlayerSide.Attacking },
            { "attacking", PlayerSide.Attacking },
            { "def", PlayerSide.Defending },
            { "defend", PlayerSide.Defending },
            { "defender", PlayerSide.Defending },
            { "defending", PlayerSide.Defending },
            { "spec", PlayerSide.None },
            { "spectator", PlayerSide.None },
            { "spectating", PlayerSide.None },
        };

        private static readonly Dictionary<string, PlayerState> States = new()
        {
            { "alive", PlayerState.Alive },
            { "living", PlayerState.Alive },
            { "dead", PlayerState.Dead },
            { "bot", PlayerState.Bot },
            { "human", PlayerState.Human },
        };

        public static string ClassName(PlayerClass playerClass) => ClassNames.TryGetValue(playerClass, out string name) ? name : playerClass.ToString();

        // The word is folded already; false leaves it for the name and tag search.
        public static bool TryApply(string word, PlayerQuery query)
        {
            foreach (string form in Forms(word))
            {
                if (TryExact(form, query) || TryPrefix(form, query)) return true;
            }
            return false;
        }

        private static List<string> Forms(string word)
        {
            var forms = new List<string> { word };
            AddSingular(forms, "men", "man");
            AddSingular(forms, "ies", "y");
            AddSingular(forms, "s", string.Empty);
            return forms;
        }

        private static void AddSingular(List<string> forms, string ending, string singular)
        {
            string word = forms[0];
            if (word.EndsWith(ending, StringComparison.Ordinal)) forms.Add(word.Substring(0, word.Length - ending.Length) + singular);
        }

        private static bool TryExact(string word, PlayerQuery query)
        {
            if (Sides.TryGetValue(word, out PlayerSide side)) query.AddSide(side);
            else if (States.TryGetValue(word, out PlayerState state)) query.AddState(state);
            else if (ClassWords.TryGetValue(word, out PlayerClass[] classes)) query.AddClasses(classes);
            else if (FactionWords.TryGetValue(word, out FactionCountry[] factions)) query.AddFactions(factions);
            else return false;
            return true;
        }

        private static bool TryPrefix(string word, PlayerQuery query)
        {
            if (word.Length < MinPrefix) return false;

            List<PlayerClass> classes = ClassesStartingWith(word);
            if (classes.Count > 0) query.AddClasses(classes);
            else
            {
                List<FactionCountry> factions = FactionsStartingWith(word);
                if (factions.Count == 0) return false;

                query.AddFactions(factions);
            }
            return true;
        }

        private static List<PlayerClass> ClassesStartingWith(string word)
        {
            var classes = new List<PlayerClass>();
            foreach (KeyValuePair<PlayerClass, string> pair in ClassNames)
            {
                if (TextFold.Fold(pair.Value).StartsWith(word, StringComparison.Ordinal)) classes.Add(pair.Key);
            }
            return classes;
        }

        private static List<FactionCountry> FactionsStartingWith(string word)
        {
            var factions = new List<FactionCountry>();
            foreach (FactionCountry faction in Factions)
            {
                if (TextFold.Fold(FactionResolver.DisplayName(faction)).StartsWith(word, StringComparison.Ordinal)) factions.Add(faction);
            }
            return factions;
        }
    }
}
