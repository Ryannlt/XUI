using Holdfast.Modding;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Players;

namespace Xui.Features.Players.Moves
{
    // A living player where the server says they stand, as Send to regiment weighs them.
    public readonly struct Placed
    {
        public Placed(int playerId, SpawnLook look, Vector3 position)
        {
            PlayerId = playerId;
            Tag = look.Tag;
            Faction = look.Faction;
            Class = look.Class;
            Position = position;
        }

        public int PlayerId { get; }

        // Folded, so [45e] and 45e are one regiment.
        public string Tag { get; }

        public FactionCountry Faction { get; }

        public PlayerClass Class { get; }

        public Vector3 Position { get; }
    }

    // Regiment, side and class: what decides who a player belongs beside.
    public readonly struct SpawnLook
    {
        public SpawnLook(string tag, FactionCountry faction, PlayerClass playerClass)
        {
            Tag = TextFold.Fold(tag);
            Faction = faction;
            Class = playerClass;
        }

        // Folded, so [45e] and 45e are one regiment.
        public string Tag { get; }

        public FactionCountry Faction { get; }

        public PlayerClass Class { get; }
    }

    // Where Send to regiment puts a player, after AdminHelper's Reg TP: the member of their regiment nearest its middle, same class first.
    // With no regiment on their side, the nearest friendly player; with nobody friendly, nowhere.
    public static class RegimentSpot
    {
        public static bool TryFind(Placed target, List<Placed> others, out Vector3 spot)
        {
            spot = default;
            List<Placed> side = others.FindAll(p => p.PlayerId != target.PlayerId && p.Faction == target.Faction);
            List<Placed> regiment = target.Tag.Length > 0 ? side.FindAll(p => p.Tag == target.Tag) : new List<Placed>();
            List<Placed> sameClass = regiment.FindAll(p => p.Class == target.Class);
            List<Placed> pool = sameClass.Count > 0 ? sameClass : regiment;
            if (pool.Count > 0) spot = NearestTo(pool, Middle(pool)).Position;
            else if (side.Count > 0) spot = NearestTo(side, target.Position).Position;
            else return false;

            return true;
        }

        private static Vector3 Middle(List<Placed> pool)
        {
            Vector3 sum = Vector3.zero;
            foreach (Placed member in pool) sum += member.Position;
            return sum / pool.Count;
        }

        private static Placed NearestTo(List<Placed> pool, Vector3 point)
        {
            Placed nearest = pool[0];
            foreach (Placed member in pool)
            {
                if ((member.Position - point).sqrMagnitude < (nearest.Position - point).sqrMagnitude) nearest = member;
            }
            return nearest;
        }
    }
}
