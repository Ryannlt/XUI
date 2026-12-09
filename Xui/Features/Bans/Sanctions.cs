using System;
using Xui.Shared.Commands;
using Xui.Shared.Game;

namespace Xui.Features.Bans
{
    // Gives warnings, kicks, mutes and bans once BanAccess allows them, keeps each in bans.cfg and the record, and acts on a player who is on the server.
    // Game commands run as the actor, so the game's own admin log names them too.
    public sealed class Sanctions
    {
        public const string NotLoaded = "The bans are still loading. Try again in a moment.";
        private const string Replaced = "replaced by a new ban";

        private readonly BanStore _store;
        private readonly BanAccess _access;
        private readonly GameBanList _gameList;
        private readonly Recorder _recorder;
        private readonly GameConsole _console;
        private readonly IClock _clock;

        public Sanctions(BansParts parts)
        {
            _store = parts.Store;
            _access = parts.Rights;
            _gameList = parts.GameList;
            _recorder = parts.Recorder;
            _console = parts.Context.Console;
            _clock = parts.Context.Clock;
        }

        // A player muted or unmuted while on the server, so enforcement can follow.
        public event Action<int> MutesChanged;

        private BanBook Book => _store.Book;

        // The reply for the actor: what was done, or why not.
        public WordReply Give(int actorId, SanctionOrder order)
        {
            string refusal = RefusalToGive(actorId, order);
            if (refusal.Length > 0) return WordReply.Refused(refusal);
            if (order.Kind != OrderKind.Kick) return WordReply.Done(Apply(actorId, order));

            string kicked = Kick(actorId, order);
            return kicked.Length > 0 ? WordReply.Done(kicked) : WordReply.Refused($"The game didn't kick {order.Target.Name}.");
        }

        private string RefusalToGive(int actorId, SanctionOrder order)
        {
            if (!_store.IsLoaded) return NotLoaded;

            string refusal = _access.RefusalToGive(actorId, order);
            if (refusal.Length > 0) return refusal;

            Sanction old = order.Kind == OrderKind.Ban ? Book.ActiveBan(order.Target.BackendId, _clock.UtcNow) : null;
            if (old != null && _access.RefusalToLift(actorId, "unban", old).Length > 0) return $"{order.Target.Name} has a ban from {old.Issuer.Name} already, which only a higher rank can change.";

            return order.Kind == OrderKind.Kick && !order.IsOnline ? $"{order.Target.Name} isn't on the server, so there is nobody to kick." : string.Empty;
        }

        private string Apply(int actorId, SanctionOrder order) => order.Kind switch
        {
            OrderKind.Warn => Warn(actorId, order),
            OrderKind.Mute => Mute(actorId, order),
            _ => Ban(actorId, order),
        };

        private string Warn(int actorId, SanctionOrder order)
        {
            Book.Add(Make(actorId, order, SanctionKind.Warning));
            _store.SaveBans();
            int count = Book.ActiveWarnings(order.Target.BackendId, _clock.UtcNow).Count;
            if (order.IsOnline) Run($"serverAdmin privateMessage {order.OnlineId} {BanMessages.Warned(order.ReasonText, count, Book.Rules)}", actorId);
            _recorder.Add(actorId, RecordEntry.Of("Warn", RecordCategory.Discipline, order.Target).WithDetail($"{order.ReasonText} ({count} active)"));
            return $"Warned {order.Target.Name}, {count} active." + Ladder(actorId, order, count);
        }

        // Enough warnings kick or ban on their own, as the rules say; 0 turns a step off.
        private string Ladder(int actorId, SanctionOrder order, int count)
        {
            BanRules rules = Book.Rules;
            string reason = $"{count} warnings, last: {order.Reason}";
            bool banned = Book.ActiveBan(order.Target.BackendId, _clock.UtcNow) != null;
            if (rules.BanAt > 0 && count >= rules.BanAt && banned) return " They are banned already, so that ban stays.";
            if (rules.BanAt > 0 && count >= rules.BanAt) return " " + Ban(actorId, new SanctionOrder { Kind = OrderKind.Ban, Length = rules.LadderBan, Reason = reason, Target = order.Target, OnlineId = order.OnlineId });
            if (rules.KickAt > 0 && count >= rules.KickAt && order.IsOnline) return " " + Kick(actorId, new SanctionOrder { Kind = OrderKind.Kick, Reason = reason, Target = order.Target, OnlineId = order.OnlineId });

            return string.Empty;
        }

        // Empty when the game refused the kick, so nothing is recorded that didn't happen.
        private string Kick(int actorId, SanctionOrder order)
        {
            if (!Run($"serverAdmin kick {order.OnlineId} {order.ReasonText}", actorId)) return string.Empty;

            _recorder.Add(actorId, RecordEntry.Of("Kick", RecordCategory.Discipline, order.Target).WithDetail(order.ReasonText));
            return $"Kicked {order.Target.Name}.";
        }

        private string Mute(int actorId, SanctionOrder order)
        {
            Sanction mute = Make(actorId, order, SanctionKind.Mute);
            Book.Add(mute);
            _store.SaveBans();
            if (order.IsOnline) Run($"serverAdmin privateMessage {order.OnlineId} {BanMessages.Muted(mute)}", actorId);
            if (order.IsOnline) MutesChanged?.Invoke(order.OnlineId);
            _recorder.Add(actorId, RecordEntry.Of($"Mute {BanText.ScopeWord(order.Scope)}", RecordCategory.Discipline, order.Target).WithDetail($"{SanctionLength.Text(order.Length)}, {order.ReasonText}"));
            return $"Muted {order.Target.Name}'s {BanMessages.ScopeText(order.Scope)} {SanctionLength.For(order.Length)}.";
        }

        private string Ban(int actorId, SanctionOrder order)
        {
            Sanction ban = Make(actorId, order, SanctionKind.Ban);
            ReplaceActiveBan(order.Target.BackendId);
            Book.Add(ban);
            bool gameKicks = ban.IsForever && Book.Rules.MirrorPermanent && !_gameList.IsKnown && order.IsOnline;
            if (gameKicks) ban.InGameList = Run($"serverAdmin ban {order.OnlineId} {ban.ReasonText}", actorId);
            bool kickFailed = !gameKicks && order.IsOnline && !Run($"serverAdmin kick {order.OnlineId} {BanMessages.Banned(ban, Book.Rules)}", actorId);
            _store.SaveBans();
            _recorder.Add(actorId, RecordEntry.Of("Ban", RecordCategory.Discipline, order.Target).WithDetail($"{SanctionLength.Text(order.Length)}, {order.ReasonText}"));
            string mirror = ban.IsForever && Book.Rules.MirrorPermanent && !gameKicks ? Mirror(ban) : string.Empty;
            string later = kickFailed ? " The game didn't kick them, so XUI tries again at its next check." : string.Empty;
            return $"Banned {order.Target.Name} {SanctionLength.For(order.Length)}.{mirror}{later}";
        }

        // Written once the file is read, so the reply can only say it is under way.
        private string Mirror(Sanction ban)
        {
            if (!_gameList.IsKnown) return " Set the game ban list file in the Rules to also put it there.";

            _gameList.Add(ban.Target, error =>
            {
                ban.InGameList = error.Length == 0;
                if (ban.InGameList) _store.SaveBans();
            });
            return " It goes in the game's ban list too.";
        }

        private void ReplaceActiveBan(string backendId)
        {
            Sanction old = Book.ActiveBan(backendId, _clock.UtcNow);
            if (old == null) return;

            old.LiftedAt = _clock.UtcNow;
            old.LiftedBy = Replaced;
        }

        private Sanction Make(int actorId, SanctionOrder order, SanctionKind kind) => new()
        {
            Kind = kind, Scope = order.Scope, Target = order.Target, Issuer = _access.IssuerOf(actorId), At = _clock.UtcNow, Length = order.Length,
            Reason = BanText.Clean(order.Reason), Details = BanText.Clean(order.Details),
        };

        private bool Run(string command, int actorId)
        {
            bool ran = false;
            _recorder.Quietly(() => ran = _console.Execute(command, adminId: actorId));
            return ran;
        }
    }
}
