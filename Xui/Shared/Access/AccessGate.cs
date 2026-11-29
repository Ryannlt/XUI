using Xui.Shared.Players;

namespace Xui.Shared.Access
{
    // AccessRules for players on the server now: superadmin and admin from the AdminRegistry, groups by backend id.
    public sealed class AccessGate
    {
        private readonly AdminRegistry _admins;
        private readonly PlayerRegistry _players;

        public AccessGate(AdminRegistry admins, PlayerRegistry players, AccessRules rules)
        {
            _admins = admins;
            _players = players;
            Rules = rules;
        }

        public AccessRules Rules { get; }

        public bool IsSuperadmin(int playerId) => _admins.IsSuperadmin(playerId);

        // Either admin rank: every command, every tab but Groups, and what admins see.
        public bool IsAdmin(int playerId) => _admins.IsAdmin(playerId);

        public AccessSubject SubjectOf(int playerId) => new(_admins.IsSuperadmin(playerId), BackendIdOf(playerId), _admins.IsAdmin(playerId));

        public bool MayRun(int playerId, string access, string category = "") => Rules.MayRun(SubjectOf(playerId), access, category);

        public bool MayRunAny(int playerId, string prefix) => Rules.MayRunAny(SubjectOf(playerId), prefix);

        public AccessRestriction RestrictionOf(int playerId, string access) => Rules.RestrictionOf(SubjectOf(playerId), access);

        // Bots belong to nobody's group, so anyone who may run a command on players may run it on a bot.
        public bool MayTarget(int actorId, int targetId)
        {
            if (actorId == targetId || _admins.IsSuperadmin(actorId)) return true;
            if (_admins.IsSuperadmin(targetId)) return false;

            return _players.Find(targetId) is not Player || Rules.MayTarget(SubjectOf(actorId), SubjectOf(targetId));
        }

        public string GroupOf(int playerId) => Rules.GroupOf(SubjectOf(playerId));

        private string BackendIdOf(int playerId) => _players.Find(playerId) is Player player ? player.BackendId : string.Empty;
    }
}
