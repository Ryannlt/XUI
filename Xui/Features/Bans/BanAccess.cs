using System;
using Xui.Features.Access;
using Xui.Features.Core;
using Xui.Shared.Access;
using Xui.Shared.Players;

namespace Xui.Features.Bans
{
    // Who may give, lift and see bans, mutes and warnings, on top of the grants, restrictions and immunity every panel command goes through.
    public sealed class BanAccess
    {
        public const string ViewAccess = CommandRule.AccessPrefix + "admin.bans";
        public const string RecordAccess = CommandRule.AccessPrefix + "admin.record";
        public const string Category = "Bans";
        private const string Me = "me";
        private const string SampleReason = "x";

        private readonly CoreAccess _core;
        private readonly AccessGate _gate;
        private readonly PlayerRegistry _players;
        private readonly ListedAdmins _listed;

        public BanAccess(CoreAccess core, ModContext context, ListedAdmins listed)
        {
            _core = core;
            _gate = context.Access;
            _players = context.Players;
            _listed = listed;
        }

        public bool IsSuperadmin(int actorId) => _gate.IsSuperadmin(actorId);

        public bool MayView(int actorId) => _gate.MayRun(actorId, ViewAccess, Category);

        public bool MaySeeRecord(int actorId) => _gate.MayRun(actorId, RecordAccess, Category);

        // The grant and the restrictions are checked on a run text aimed at the actor, since an offline target has no player id, then the target is ranked here.
        public string RefusalToGive(int actorId, SanctionOrder order)
        {
            string options = order.Options.Length > 0 ? order.Options + " " : string.Empty;
            RunVerdict verdict = _core.Check(actorId, $"admin {order.Word} {Me} {options}{SampleReason}");
            if (!verdict.IsAllowed) return verdict.Refusal;
            if (_gate.RestrictionOf(actorId, $"{CommandRule.AccessPrefix}admin.{order.Word}")?.SelfOnly == true) return $"Your group may only {order.Word} itself.";
            if (order.OnlineId == actorId) return "You can't do that to yourself.";

            return IsBelow(actorId, order) ? string.Empty : $"{order.Target.Name} is at or above your rank, so you can't act on them.";
        }

        private bool IsBelow(int actorId, SanctionOrder order) => order.IsOnline ? _gate.MayTarget(actorId, order.OnlineId) : MayTargetOffline(actorId, order.Target);

        // Someone not on the server is ranked by their group, or as a superadmin when the admin list names them.
        public bool MayTargetOffline(int actorId, SanctionTarget target) =>
            _gate.Rules.MayTarget(_gate.SubjectOf(actorId), new AccessSubject(_listed.Lists(target.BackendId, target.SteamId), target.BackendId));

        // Warn and kick take no options, so the grant alone decides; ban and mute go by MayGiveLength.
        public bool MayGive(int actorId, string word) => _core.Check(actorId, $"admin {word} {Me} {SampleReason}").IsAllowed;

        // Whether this viewer's restrictions let them give this length.
        public bool MayGiveLength(int actorId, string word, string length) =>
            _core.Check(actorId, word == "mute" ? $"admin mute {Me} chat {length} {SampleReason}" : $"admin ban {Me} {length} {SampleReason}").IsAllowed;

        // Lifting needs the grant, and the sanction must be the actor's own or given by a lower rank, so a moderator never undoes an admin's ban.
        public string RefusalToLift(int actorId, string word, Sanction sanction)
        {
            if (_gate.IsSuperadmin(actorId)) return string.Empty;
            if (!_gate.MayRun(actorId, $"{CommandRule.AccessPrefix}admin.{word}", Category)) return $"Your group can't run {word}.";
            if (sanction.Issuer.Group.Length == 0) return "Only superadmins edit the game's ban list.";

            SanctionIssuer me = IssuerOf(actorId);
            if (me.BackendId.Length > 0 && string.Equals(me.BackendId, sanction.Issuer.BackendId, StringComparison.OrdinalIgnoreCase)) return string.Empty;

            return ImmunityOf(actorId) > ImmunityOfGroup(sanction.Issuer.Group) ? string.Empty : $"Given by {sanction.Issuer.Name}, a {sanction.Issuer.Group}. Only a higher rank can lift it.";
        }

        public SanctionIssuer IssuerOf(int actorId)
        {
            if (actorId < 0) return new SanctionIssuer { Name = "XUI", Group = AccessBook.SuperadminName };

            IPlayer actor = _players.Find(actorId);
            return new SanctionIssuer { Name = actor?.Name ?? $"Player {actorId}", BackendId = actor is Player human ? human.BackendId : string.Empty, Group = _gate.GroupOf(actorId) };
        }

        private int ImmunityOf(int actorId) => _gate.Rules.ImmunityOf(_gate.SubjectOf(actorId));

        private int ImmunityOfGroup(string group)
        {
            if (string.Equals(group, AccessBook.SuperadminName, StringComparison.OrdinalIgnoreCase)) return AccessRules.SuperadminImmunity;
            if (string.Equals(group, AccessBook.AdminName, StringComparison.OrdinalIgnoreCase)) return AccessRules.AdminImmunity;

            return _gate.Rules.Book.Find(group)?.Immunity ?? 0;
        }
    }
}
