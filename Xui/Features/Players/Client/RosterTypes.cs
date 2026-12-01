using System.Collections.Generic;
using Holdfast.Modding;

namespace Xui.Features.Players.Client
{
    public enum RosterMode
    {
        Players,
        Regiments,
        Unspawned,
    }

    public enum RosterGrouping
    {
        Side,
        Regiment,
        Class,
        None,
    }

    public enum RosterSort
    {
        Side,
        Id,
        Name,
        Class,
    }

    // One foldable header and its rows: a side, a regiment or a class. An empty name draws no header.
    public sealed class RosterSection
    {
        public RosterSection(string name, FactionCountry? faction, PlayerSide side)
        {
            Name = name;
            Faction = faction;
            Side = side;
        }

        public string Name { get; }

        public FactionCountry? Faction { get; }

        public PlayerSide Side { get; }

        public List<RosterPlayer> Players { get; } = new();
    }
}
