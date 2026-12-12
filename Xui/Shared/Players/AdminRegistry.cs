using System;
using System.Collections.Generic;
using Xui.Shared.Logging;

namespace Xui.Shared.Players
{
    // Admin is a permission, not part of who a player is, so every entry point (rc today, a UI later) asks here.
    // A player on the server's admin list is a superadmin; one who only logged in with rc is an admin for this session (Ryan, 2026-11-29).
    public sealed class AdminRegistry : IDisposable
    {
        private readonly HashSet<int> _listed = new();
        private readonly HashSet<int> _loggedIn = new();
        private readonly PlayerRegistry _players;
        private readonly ModLog _log;

        public AdminRegistry(PlayerRegistry players, ModLog log)
        {
            _players = players;
            _log = log;
            _players.IdFreed += OnIdFreed;
        }

        public void Dispose() => _players.IdFreed -= OnIdFreed;

        // A player found on the admin list, at their join or once the panel adds them.
        public event Action<int> Listed;

        // A player who gained either admin rank just now.
        public event Action<int> Proved;

        public void OnPlayerJoined(int playerId, bool isServerAdmin)
        {
            if (isServerAdmin) List(playerId, "on the admin list");
        }

        // A non-admin's rc command never reaches the server, so any rc command is proof, as is a login.
        // Only ever grants: an admin who mistypes a password is still an admin.
        public void OnAdminProof(int playerId) => Grant(_loggedIn, playerId, "logged in with rc");

        // Written into the server's admins file from the panel, which the game itself only reads at the next join.
        public void OnAddedToList(int playerId) => List(playerId, "added to the admin list");

        // Either kind: may run any rc and sees what admins see.
        public bool IsAdmin(int playerId) => _listed.Contains(playerId) || _loggedIn.Contains(playerId);

        public bool IsSuperadmin(int playerId) => _listed.Contains(playerId);

        private void List(int playerId, string why)
        {
            Grant(_listed, playerId, why);
            Listed?.Invoke(playerId);
        }

        private void Grant(HashSet<int> set, int playerId, string why)
        {
            if (!set.Add(playerId)) return;

            _log.Debug($"Player {playerId} is an admin: {why}.");
            Proved?.Invoke(playerId);
        }

        // Player ids are reused network slots, so the next player on this id starts out as no admin, even when the one before was never tracked.
        private void OnIdFreed(int playerId)
        {
            _listed.Remove(playerId);
            _loggedIn.Remove(playerId);
        }
    }
}
