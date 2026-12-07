using System;
using System.Collections.Generic;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Bans
{
    // Who is on the server, and who left in the last KeepFor, so a player who left mid-argument can still be banned by name.
    public sealed class RecentPlayers : IDisposable
    {
        public static readonly TimeSpan KeepFor = TimeSpan.FromHours(2);

        private readonly PlayerRegistry _players;
        private readonly IClock _clock;
        private readonly Dictionary<int, SanctionTarget> _online = new();
        private readonly List<(SanctionTarget Target, DateTime LeftAt)> _left = new();

        public RecentPlayers(PlayerRegistry players, IClock clock)
        {
            _players = players;
            _clock = clock;
            _players.PlayerJoined += OnJoined;
            _players.IdFreed += OnIdFreed;
        }

        public void Dispose()
        {
            _players.PlayerJoined -= OnJoined;
            _players.IdFreed -= OnIdFreed;
        }

        public List<SanctionTarget> Left()
        {
            DateTime now = _clock.UtcNow;
            _left.RemoveAll(entry => now - entry.LeftAt > KeepFor);
            return _left.ConvertAll(entry => entry.Target);
        }

        // The player's id, or -1 once they left.
        public int OnlineIdOf(string backendId)
        {
            foreach (IPlayer player in _players.All)
            {
                if (player is Player human && string.Equals(human.BackendId, backendId, StringComparison.OrdinalIgnoreCase)) return human.PlayerId;
            }
            return -1;
        }

        public SanctionTarget FindLeft(string backendId) => Left().Find(target => string.Equals(target.BackendId, backendId, StringComparison.OrdinalIgnoreCase));

        private void OnJoined(Player player)
        {
            _online[player.PlayerId] = Recorder.TargetOf(player);
            _left.RemoveAll(entry => entry.Target.BackendId == player.BackendId);
        }

        private void OnIdFreed(int playerId)
        {
            if (!_online.TryGetValue(playerId, out SanctionTarget target)) return;

            _online.Remove(playerId);
            _left.Add((target, _clock.UtcNow));
        }
    }
}
