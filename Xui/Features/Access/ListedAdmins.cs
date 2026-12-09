using System;
using System.Collections.Generic;
using Xui.Shared.Access;
using Xui.Shared.Players;
using Xui.Shared.Runtime;

namespace Xui.Features.Access
{
    // Superadmins who are not on the server, so a group never acts on one by AGS id: the admins file's Steam ids, and every listed player seen since this map loaded.
    // A console superadmin who left before this map loaded is unknown, since the admins file holds Steam ids only.
    public sealed class ListedAdmins : IDisposable
    {
        private readonly HashSet<ulong> _steamIds = new();
        private readonly HashSet<string> _backendIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly AccessStore _store;
        private readonly IRuntime _runtime;
        private readonly AdminRegistry _admins;
        private readonly PlayerRegistry _players;
        private readonly AccessRules _rules;
        private string _readPath = string.Empty;

        public ListedAdmins(AccessStore store, ModContext context)
        {
            _store = store;
            _runtime = context.Runtime;
            _admins = context.Admins;
            _players = context.Players;
            _rules = context.Access.Rules;
            _admins.Listed += OnListed;
            _rules.Changed += ReadFile;
        }

        public void Dispose()
        {
            _admins.Listed -= OnListed;
            _rules.Changed -= ReadFile;
        }

        public bool Lists(string backendId, ulong steamId) => _backendIds.Contains(backendId ?? string.Empty) || (steamId != 0 && _steamIds.Contains(steamId));

        private void OnListed(int playerId)
        {
            if (_players.Find(playerId) is not Player player) return;

            if (player.BackendId.Length > 0) _backendIds.Add(player.BackendId);
            if (player.SteamId != 0) _steamIds.Add(player.SteamId);
        }

        // Read once for each path the groups name, since XUI only ever adds to the file and notes what it adds.
        private void ReadFile()
        {
            string path = _store.Book.AdminsFile;
            if (string.IsNullOrEmpty(path) || path == _readPath || _runtime.ServerFiles == null) return;

            _readPath = path;
            _runtime.ServerFiles.Read(path, text => _steamIds.UnionWith(AdminsFileText.SteamIds(text)));
        }
    }
}
