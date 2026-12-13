using System;
using System.Collections.Generic;
using Xui.Shared.Commands;
using Xui.Shared.Game;

namespace Xui.Features.Bans
{
    public sealed class SanctionLifts
    {
        private readonly BanStore _store;
        private readonly BanAccess _access;
        private readonly GameBanList _gameList;
        private readonly Recorder _recorder;
        private readonly IClock _clock;

        public SanctionLifts(BansParts parts)
        {
            _store = parts.Store;
            _access = parts.Rights;
            _gameList = parts.GameList;
            _recorder = parts.Recorder;
            _clock = parts.Context.Clock;
        }

        public event Action<string> MutesLifted;

        private BanBook Book => _store.Book;

        public WordReply Unban(int actorId, string backendId)
        {
            if (!_store.IsLoaded) return WordReply.Refused(Sanctions.NotLoaded);
            if (_store.Problem.Length > 0) return WordReply.Refused(_store.Problem);

            Sanction ban = Book.ActiveBan(backendId, _clock.UtcNow);
            if (ban == null) return UnbanGameLine(actorId, backendId);

            string refusal = _access.RefusalToLift(actorId, "unban", ban);
            if (refusal.Length > 0) return WordReply.Refused(refusal);

            Lift(actorId, ban, "Unban");
            return WordReply.Done($"Unbanned {ban.Target.Name}." + ClearGameLines(actorId, ban));
        }

        public WordReply Unmute(int actorId, string backendId, MuteScope scope)
        {
            if (!_store.IsLoaded) return WordReply.Refused(Sanctions.NotLoaded);
            if (_store.Problem.Length > 0) return WordReply.Refused(_store.Problem);

            List<Sanction> mutes = Book.ActiveMutes(backendId, _clock.UtcNow).FindAll(mute => (mute.Scope & scope) != 0);
            if (mutes.Count == 0) return WordReply.Refused("XUI keeps no such mute on that player.");

            foreach (Sanction mute in mutes)
            {
                string refusal = _access.RefusalToLift(actorId, "unmute", mute);
                if (refusal.Length > 0) return WordReply.Refused(refusal);
            }
            foreach (Sanction mute in mutes) Narrow(actorId, mute, scope);
            MutesLifted?.Invoke(backendId);
            return WordReply.Done($"Unmuted {mutes[0].Target.Name}.");
        }

        // number counts from 1, the oldest warning on record, as the Bans tab lists them.
        public WordReply Unwarn(int actorId, string backendId, int number)
        {
            if (!_store.IsLoaded) return WordReply.Refused(Sanctions.NotLoaded);
            if (_store.Problem.Length > 0) return WordReply.Refused(_store.Problem);

            List<Sanction> warnings = Book.Warnings(backendId);
            if (number < 1 || number > warnings.Count) return WordReply.Refused($"That player has {warnings.Count} warnings on record.");

            Sanction warning = warnings[number - 1];
            if (warning.LiftedAt != null) return WordReply.Refused("That warning was taken back already.");

            string refusal = _access.RefusalToLift(actorId, "unwarn", warning);
            if (refusal.Length > 0) return WordReply.Refused(refusal);

            Lift(actorId, warning, "Remove warning");
            return WordReply.Done($"Took back a warning from {warning.Target.Name}.");
        }

        // A both mute unmuted for chat keeps its voice part; only a mute left with nothing is lifted.
        private void Narrow(int actorId, Sanction mute, MuteScope scope)
        {
            MuteScope left = mute.Scope & ~scope;
            if (left == MuteScope.None)
            {
                Lift(actorId, mute, $"Unmute {BanText.ScopeWord(mute.Scope)}");
                return;
            }
            mute.Scope = left;
            _store.SaveBans();
            _recorder.Add(actorId, RecordEntry.Of($"Unmute {BanText.ScopeWord(scope & ~left)}", RecordCategory.Discipline, mute.Target).WithDetail($"{BanText.ScopeWord(left)} mute stays"));
        }

        private void Lift(int actorId, Sanction sanction, string action)
        {
            sanction.LiftedAt = _clock.UtcNow;
            sanction.LiftedBy = _access.IssuerOf(actorId).Name;
            _store.SaveBans();
            _recorder.Add(actorId, RecordEntry.Of(action, RecordCategory.Discipline, sanction.Target).WithDetail(sanction.Kind == SanctionKind.Warning ? sanction.Reason : string.Empty));
        }

        // Lines XUI wrote go with its ban; a line the game wrote for the same player only goes for a superadmin, since it has no rank behind it.
        private string ClearGameLines(int actorId, Sanction ban)
        {
            bool listed = _gameList.Lines.Exists(line => line.Id == ban.Target.BackendId || (ban.Target.SteamId != 0 && line.Id == ban.Target.SteamId.ToString()));
            if (!ban.InGameList && !listed) return string.Empty;
            if (!ban.InGameList && !_access.IsSuperadmin(actorId)) return " The game's ban list still holds them; a superadmin can take that line out.";

            _gameList.Remove(ban.Target, _ => { });
            return " Their line leaves the game's ban list too.";
        }

        // A ban only in the game's list has no rank behind it, so only a superadmin takes it out.
        private WordReply UnbanGameLine(int actorId, string backendId)
        {
            GameBan line = _gameList.Lines.Find(ban => string.Equals(ban.Id, backendId, StringComparison.OrdinalIgnoreCase));
            if (line == null) return WordReply.Refused("That player isn't banned.");
            if (!_access.IsSuperadmin(actorId)) return WordReply.Refused("Only superadmins edit the game's ban list.");

            var target = new SanctionTarget { BackendId = line.Id, Name = line.Name };
            _gameList.Remove(target, _ => { });
            _recorder.Add(actorId, RecordEntry.Of("Unban", RecordCategory.Discipline, target).WithDetail("From the game's ban list"));
            return WordReply.Done($"Taking {target.Name} out of the game's ban list.");
        }
    }
}
