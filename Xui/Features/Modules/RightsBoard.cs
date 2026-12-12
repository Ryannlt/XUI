using System;
using System.Collections.Generic;
using Xui.Shared.Access;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;
using Xui.Shared.Runtime;

namespace Xui.Features.Modules
{
    // Keeps an entry posted for every player with a rank, so a small mod can check a run without copying XUI's group code.
    public sealed class RightsBoard : IDisposable
    {
        private readonly AccessGate _access;
        private readonly PlayerRegistry _players;
        private readonly AdminRegistry _admins;
        private readonly IRightsPosts _posts;

        public RightsBoard(ModContext context)
        {
            _access = context.Access;
            _players = context.Players;
            _admins = context.Admins;
            _posts = context.Runtime.CreateRightsPosts();
            _players.PlayerJoined += OnJoined;
            _players.IdFreed += _posts.Remove;
            _admins.Proved += Post;
            _access.Rules.Changed += PostAll;
        }

        public void Dispose()
        {
            _players.PlayerJoined -= OnJoined;
            _players.IdFreed -= _posts.Remove;
            _admins.Proved -= Post;
            _access.Rules.Changed -= PostAll;
            _posts.Clear();
        }

        private void OnJoined(Player player) => Post(player.PlayerId);

        private void PostAll()
        {
            foreach (IPlayer player in _players.All)
            {
                if (player is Player) Post(player.PlayerId);
            }
        }

        private void Post(int playerId)
        {
            AccessSubject who = _access.SubjectOf(playerId);
            string group = _access.Rules.GroupOf(who);
            if (AccessBook.IsUser(group))
            {
                _posts.Remove(playerId);
                return;
            }

            var rights = new PlayerRights { IsSuperadmin = who.IsSuperadmin, IsAdmin = who.HasEverything, Immunity = _access.Rules.ImmunityOf(who), Grants = GrantsOf(group) };
            _posts.Put(playerId, rights.Write(playerId));
        }

        // What the group has and what it inherits.
        private List<string> GrantsOf(string group)
        {
            var grants = new List<string>();
            foreach (AccessGroup step in _access.Rules.Book.Lineage(group))
            {
                foreach (string grant in step.Grants)
                {
                    if (!grants.Contains(grant)) grants.Add(grant);
                }
            }
            return grants;
        }
    }
}
