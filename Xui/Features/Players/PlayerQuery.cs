using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Shared.Players;

namespace Xui.Features.Players
{
    // A parsed search: words of one kind are alternatives (french british), words of different kinds all have to match (french cav).
    public sealed class PlayerQuery
    {
        private readonly HashSet<PlayerClass> _classes = new();
        private readonly HashSet<FactionCountry> _factions = new();
        private readonly HashSet<PlayerSide> _sides = new();
        private readonly HashSet<PlayerState> _life = new();
        private readonly HashSet<PlayerState> _kind = new();
        private readonly List<string> _names = new();

        public PlayerQuery(string text)
        {
            Text = text;
        }

        public string Text { get; }

        public void AddClasses(IEnumerable<PlayerClass> classes) => _classes.UnionWith(classes);

        public void AddFactions(IEnumerable<FactionCountry> factions) => _factions.UnionWith(factions);

        public void AddSide(PlayerSide side) => _sides.Add(side);

        public void AddState(PlayerState state) => (state == PlayerState.Alive || state == PlayerState.Dead ? _life : _kind).Add(state);

        // Folded, as TextFold gives it.
        public void AddName(string folded) => _names.Add(folded);

        public bool Matches(IPlayer player, PlayerSide side) =>
            (_sides.Count == 0 || _sides.Contains(side)) && SpawnMatches(player) && StateMatches(player) && NamesMatch(player);

        private bool SpawnMatches(IPlayer player) =>
            (_classes.Count == 0 || (player.Spawn != null && _classes.Contains(player.Spawn.PlayerClass)))
            && (_factions.Count == 0 || (player.Faction.HasValue && _factions.Contains(player.Faction.Value)));

        private bool StateMatches(IPlayer player) =>
            (_life.Count == 0 || _life.Contains(player.IsAlive ? PlayerState.Alive : PlayerState.Dead))
            && (_kind.Count == 0 || _kind.Contains(player.IsBot ? PlayerState.Bot : PlayerState.Human));

        private bool NamesMatch(IPlayer player)
        {
            if (_names.Count == 0) return true;

            string name = TextFold.Fold(player.Name);
            string tag = TextFold.Fold(player.RegimentTag);
            return _names.TrueForAll(word => name.Contains(word) || tag.Contains(word));
        }
    }
}
