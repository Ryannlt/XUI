using System;
using System.Collections.Generic;
using System.Text;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Bans
{
    // The rc admin words behind the Bans tab, read in rc's positional order: the player, then the options, then the reason as the rest of the line.
    // A player is a player id while they are on, or an AGS id, which also finds one who left in the last two hours.
    public sealed class BanCommands
    {
        private const int RecordLines = 10;
        // Places of the words after rc admin <word>: the target first, then a mute's scope or a ban's length, then the mute's length.
        private const int OptionWord = 1;
        private const int MuteLengthWord = 2;
        private const int RuleNameWord = 1;
        private const int RuleValueWord = 2;
        private const string NoPlayer = "Nobody on the server has that id, and no one with that AGS id left lately. Give a player id or an AGS id.";

        private readonly Sanctions _sanctions;
        private readonly SanctionLifts _lifts;
        private readonly BanAccess _access;
        private readonly BanStore _store;
        private readonly RecentPlayers _recent;
        private readonly PlayerRegistry _players;
        private readonly IClock _clock;

        public BanCommands(BansParts parts, Sanctions sanctions, SanctionLifts lifts)
        {
            _sanctions = sanctions;
            _lifts = lifts;
            _access = parts.Rights;
            _store = parts.Store;
            _recent = parts.Recent;
            _players = parts.Context.Players;
            _clock = parts.Context.Clock;
        }

        public WordReply Warn(int actorId, string[] words) => Give(actorId, words, OrderKind.Warn);

        public WordReply Kick(int actorId, string[] words) => Give(actorId, words, OrderKind.Kick);

        public WordReply Ban(int actorId, string[] words) => Give(actorId, words, OrderKind.Ban);

        public WordReply Mute(int actorId, string[] words) => Give(actorId, words, OrderKind.Mute);

        public WordReply Unban(int actorId, string[] words) => _lifts.Unban(actorId, words[0]);

        public WordReply Unmute(int actorId, string[] words)
        {
            MuteScope scope = MuteScope.Both;
            if (words.Length > OptionWord && !BanText.TryScope(words[OptionWord], out scope)) return WordReply.Refused("Give chat, voice or both.");

            return _lifts.Unmute(actorId, words[0], scope);
        }

        public WordReply Unwarn(int actorId, string[] words) =>
            words.Length > OptionWord && int.TryParse(words[OptionWord], out int number) ? _lifts.Unwarn(actorId, words[0], number) : WordReply.Refused("Give which warning, 1 for the oldest.");

        // rc admin bans lists what is in force; rc admin bans set <rule> <value> changes a rule, superadmins only.
        public WordReply Bans(int actorId, string[] words)
        {
            if (words.Length > 0 && string.Equals(words[0], "set", StringComparison.OrdinalIgnoreCase)) return SetRule(actorId, words);
            if (!_access.MayView(actorId)) return WordReply.Refused("Your group can't see the bans.");

            return WordReply.Done(BansText());
        }

        public WordReply Record(int actorId, string[] words)
        {
            if (!_access.MaySeeRecord(actorId)) return WordReply.Refused("Your group can't see the record.");
            var order = new SanctionOrder();
            string error = Resolve(words[0], order);
            if (error.Length > 0) return WordReply.Refused(error);

            SanctionTarget target = order.Target;
            List<RecordEntry> entries = _store.Record.Of(target.BackendId);
            if (entries.Count == 0) return WordReply.Done($"Nothing on record for {target.Name}.");

            var text = new StringBuilder($"{target.Name}, last {Math.Min(RecordLines, entries.Count)} of {entries.Count}:");
            for (int i = Math.Max(0, entries.Count - RecordLines); i < entries.Count; i++) text.Append('\n').Append(Line(entries[i]));
            return WordReply.Done(text.ToString());
        }

        private WordReply Give(int actorId, string[] words, OrderKind kind)
        {
            var order = new SanctionOrder { Kind = kind };
            string error = Resolve(words[0], order);
            if (error.Length > 0) return WordReply.Refused(error);

            int first = FirstReasonWord(kind);
            if (words.Length <= first) return WordReply.Refused("Give a reason. The player sees it.");

            order.Reason = string.Join(" ", words, first, words.Length - first);
            return TryOptions(order, words, out error) ? _sanctions.Give(actorId, order) : WordReply.Refused(error);
        }

        // The reason comes after the target and the kind's options.
        private static int FirstReasonWord(OrderKind kind) => kind switch
        {
            OrderKind.Mute => MuteLengthWord + 1,
            OrderKind.Ban => OptionWord + 1,
            _ => OptionWord,
        };

        private static bool TryOptions(SanctionOrder order, string[] words, out string error)
        {
            error = string.Empty;
            if (order.Kind == OrderKind.Mute)
            {
                if (!BanText.TryScope(words[OptionWord], out MuteScope scope)) error = "Give chat, voice or both.";
                order.Scope = scope;
            }

            string length = order.Kind == OrderKind.Mute ? words[MuteLengthWord] : order.Kind == OrderKind.Ban ? words[OptionWord] : null;
            if (error.Length > 0 || length == null) return error.Length == 0;

            if (!SanctionLength.TryParse(length, out TimeSpan span)) error = "Give a length such as 30m, 6h, 1d, 1w or perm.";
            order.Length = span;
            return error.Length == 0;
        }

        // Fills the order's target and online id; empty when found, else why not.
        private string Resolve(string word, SanctionOrder order)
        {
            int onlineId = int.TryParse(word, out int id) ? id : _recent.OnlineIdOf(word);
            IPlayer online = onlineId >= 0 ? _players.Find(onlineId) : null;
            if (online != null && online.IsBot) return "Bots can't be warned, muted or banned.";

            order.OnlineId = online is Player ? onlineId : -1;
            order.Target = online is Player human ? Recorder.TargetOf(human) : _recent.FindLeft(word) ?? KnownBy(word);
            return order.Target == null ? NoPlayer : string.Empty;
        }

        // An AGS id XUI has seen: on a ban, a mute, a warning or the record.
        private SanctionTarget KnownBy(string backendId)
        {
            Sanction known = _store.Book.Sanctions.FindLast(s => string.Equals(s.Target.BackendId, backendId, StringComparison.OrdinalIgnoreCase));
            if (known != null) return known.Target;

            RecordEntry seen = _store.Record.Entries.FindLast(e => string.Equals(e.TargetId, backendId, StringComparison.OrdinalIgnoreCase));
            return seen == null ? null : new SanctionTarget { BackendId = seen.TargetId, Name = seen.TargetName };
        }

        private WordReply SetRule(int actorId, string[] words)
        {
            if (!_access.IsSuperadmin(actorId)) return WordReply.Refused("Only superadmins change the ban rules.");
            if (words.Length <= RuleNameWord) return WordReply.Refused($"Usage: rc admin bans set <{string.Join("|", RuleLines.Names)}> <value>");
            if (!_store.IsLoaded) return WordReply.Refused(Sanctions.NotLoaded);

            string value = words.Length > RuleValueWord ? string.Join(" ", words, RuleValueWord, words.Length - RuleValueWord) : string.Empty;
            string error = RuleLines.Set(_store.Book.Rules, words[RuleNameWord], value);
            if (error.Length > 0) return WordReply.Refused(error);

            _store.SaveBans();
            return WordReply.Done($"Rule {words[RuleNameWord]} set.");
        }

        private string BansText()
        {
            DateTime now = _clock.UtcNow;
            var text = new StringBuilder();
            foreach (Sanction s in _store.Book.Sanctions)
            {
                if (s.Kind != SanctionKind.Warning && s.IsActive(now)) text.Append('\n').Append(Summary(s, now));
            }
            return text.Length == 0 ? "No bans or mutes in force." : "In force:" + text;
        }

        private static string Summary(Sanction s, DateTime now) =>
            $"{(s.Kind == SanctionKind.Ban ? "Ban" : "Mute " + BanText.ScopeWord(s.Scope))}: {s.Target.Name} ({s.Target.BackendId}), {(s.IsForever ? "for good" : "ends in " + SanctionLength.Text(s.Ends - now))}, {s.ReasonText}, by {s.Issuer.Name}";

        private static string Line(RecordEntry e) => $"{BanText.Time(e.At)} {e.Action} by {e.Actor}{(e.Detail.Length > 0 ? ": " + e.Detail : string.Empty)}";
    }
}
