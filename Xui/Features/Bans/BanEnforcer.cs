using System;
using System.Collections;
using System.Collections.Generic;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Bans
{
    // Holds XUI's bans and mutes on the server: a banned player is kicked with the ban's message at each join, and a muted one is muted again.
    // The game's own mutes end with the map, which is why they are applied again.
    // A mute that ends or is lifted is undone while the player is on.
    public sealed class BanEnforcer : IDisposable
    {
        // The join callback comes before the player has loaded in; a kick sent at once may never show its message.
        private const float KickDelaySeconds = 2f;
        private const float CheckSeconds = 10f;

        private readonly BanStore _store;
        private readonly Recorder _recorder;
        private readonly RecentPlayers _recent;
        private readonly PlayerRegistry _players;
        private readonly GameConsole _console;
        private readonly Routines _routines;
        private readonly IClock _clock;
        private readonly Dictionary<int, MuteScope> _applied = new();
        private Routine _checks;

        public BanEnforcer(BansParts parts)
        {
            _store = parts.Store;
            _recorder = parts.Recorder;
            _recent = parts.Recent;
            _players = parts.Context.Players;
            _console = parts.Context.Console;
            _routines = parts.Context.Routines;
            _clock = parts.Context.Clock;
            _players.PlayerJoined += OnJoined;
            _players.IdFreed += OnIdFreed;
            _checks = _routines.Start(CheckEvery(), "Bans check");
        }

        public void Dispose()
        {
            _players.PlayerJoined -= OnJoined;
            _players.IdFreed -= OnIdFreed;
            if (_checks != null) _routines.Stop(_checks);
            _checks = null;
        }

        // Mutes given or lifted for a player who is on: applied now rather than at the next check.
        public void OnMutesChanged(int playerId) => Follow(playerId);

        public void OnMutesLifted(string backendId)
        {
            int playerId = _recent.OnlineIdOf(backendId);
            if (playerId >= 0) Follow(playerId);
        }

        // A player who joins before bans.cfg is read is caught by the next check instead.
        private void OnJoined(Player player)
        {
            _applied.Remove(player.PlayerId);
            if (!_store.IsLoaded) return;

            Sanction ban = _store.Book.ActiveBan(player.BackendId, _clock.UtcNow);
            if (ban != null) _routines.Start(KickLater(player), "Ban kick");
            else Follow(player.PlayerId);
        }

        // The ban is looked up again after the wait, since it may have been lifted meanwhile.
        private IEnumerator KickLater(Player player)
        {
            yield return Routines.Wait(KickDelaySeconds);
            if (_players.Find(player.PlayerId) is Player still && still.BackendId == player.BackendId) KickIfBanned(still);
        }

        private bool KickIfBanned(Player player)
        {
            Sanction ban = _store.Book.ActiveBan(player.BackendId, _clock.UtcNow);
            if (ban != null) Run($"serverAdmin kick {player.PlayerId} {BanMessages.Banned(ban, _store.Book.Rules)}");
            return ban != null;
        }

        private IEnumerator CheckEvery()
        {
            while (true)
            {
                yield return Routines.Wait(CheckSeconds);
                if (_store.IsLoaded) FollowEveryone();
            }
        }

        // Also kicks anyone a ban missed: a join before bans.cfg was read, or a kick the game refused for the admin who gave the ban.
        private void FollowEveryone()
        {
            foreach (IPlayer player in new List<IPlayer>(_players.All))
            {
                if (player is Player human && !KickIfBanned(human)) Follow(human.PlayerId);
            }
        }

        // Mutes what is in force and not yet applied, unmutes what was applied and has ended.
        private void Follow(int playerId)
        {
            if (_players.Find(playerId) is not Player player) return;

            MuteScope wanted = _store.Book.MutedFrom(player.BackendId, _clock.UtcNow);
            MuteScope had = _applied.TryGetValue(playerId, out MuteScope applied) ? applied : MuteScope.None;
            if (wanted == had) return;

            MuteScope ended = had & ~wanted;
            Toggle(playerId, wanted & ~had, "Mute");
            Toggle(playerId, ended, "Unmute");
            if (ended != MuteScope.None) Run($"serverAdmin privateMessage {playerId} {BanMessages.Unmuted(ended)}");
            _applied[playerId] = wanted;
        }

        // verb is Mute or Unmute, as in chatMute and voipUnmute.
        private void Toggle(int playerId, MuteScope scope, string verb)
        {
            if ((scope & MuteScope.Chat) != 0) Run($"serverAdmin chat{verb} {playerId}");
            if ((scope & MuteScope.Voice) != 0) Run($"serverAdmin voip{verb} {playerId}");
        }

        private void Run(string command) => _recorder.Quietly(() => _console.Execute(command));

        private void OnIdFreed(int playerId) => _applied.Remove(playerId);
    }
}
