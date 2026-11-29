using System;
using System.Collections.Generic;
using Xui.Shared.Access;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    public readonly struct RunVerdict
    {
        private RunVerdict(bool allowed, string refusal, bool showsOutput)
        {
            IsAllowed = allowed;
            Refusal = refusal;
            ShowsOutput = showsOutput;
        }

        public bool IsAllowed { get; }

        public string Refusal { get; }

        // Output that may carry positions, such as playerlist's, only ever goes to a superadmin.
        public bool ShowsOutput { get; }

        public static RunVerdict Allow(bool showsOutput) => new(true, string.Empty, showsOutput);

        public static RunVerdict Refuse(string refusal) => new(false, refusal, false);
    }

    // Who may run which vanilla command from the panel: superadmins everything, a group only delegable commands it was granted, on players below it.
    // Run text is hostile input, so every command of it is checked here, not just what the panel offered.
    public sealed class CoreAccess
    {
        private const string Me = "me";

        private readonly CommandRules _rules;
        private readonly AccessGate _gate;
        private readonly PlayerRegistry _players;
        private readonly RestrictionCheck _restrictions;

        public CoreAccess(CommandRules rules, AccessGate gate, PlayerRegistry players)
        {
            _rules = rules;
            _gate = gate;
            _players = players;
            _restrictions = new RestrictionCheck(rules, players);
        }

        public RunVerdict Check(int playerId, string text)
        {
            if (_gate.IsSuperadmin(playerId)) return RunVerdict.Allow(true);
            if (_gate.IsAdmin(playerId)) return AdminVerdict(playerId, text);

            bool safe = true;
            foreach (RunPart part in _rules.Parts(text))
            {
                string refusal = RefusalFor(playerId, part);
                if (refusal.Length > 0) return RunVerdict.Refuse(refusal);

                safe &= part.Rule.IsOutputSafe;
            }
            return RunVerdict.Allow(safe);
        }

        // An rc admin runs anything, as their own rc would, but never on a superadmin, who is the one rank above them.
        private RunVerdict AdminVerdict(int playerId, string text)
        {
            foreach (RunPart part in _rules.Parts(text))
            {
                if (!MayTargetAll(playerId, part)) return RunVerdict.Refuse("A superadmin is above you.");
            }
            return RunVerdict.Allow(true);
        }

        public bool MayUse(int playerId, EntryCover cover)
        {
            if (_gate.IsAdmin(playerId)) return true;

            return Array.Exists(cover.Words, words => MayRun(playerId, _rules.ForWords(words)));
        }

        public bool MayTarget(int playerId, int targetId) => _gate.MayTarget(playerId, targetId);

        public bool IsAdmin(int playerId) => _gate.IsAdmin(playerId);

        public string GroupOf(int playerId) => _gate.GroupOf(playerId);

        private bool MayRun(int playerId, CommandRule rule) => rule.IsDelegable && _gate.MayRun(playerId, rule.Access, rule.Category);

        private string RefusalFor(int playerId, RunPart part)
        {
            string name = part.Rule == CommandRule.Unknown ? part.Words[0] : part.Rule.Words;
            if (!part.Rule.IsDelegable) return $"Only superadmins can run {name}.";
            if (!MayRun(playerId, part.Rule)) return $"Your group can't run {name}.";

            if (!MayTargetAll(playerId, part)) return "Your group can't act on that player.";

            AccessRestriction restriction = _gate.RestrictionOf(playerId, part.Rule.Access);
            return restriction == null ? string.Empty : _restrictions.RefusalFor(playerId, part, restriction);
        }

        // Only an id or a known group word passes, since the game might also take a name that this check could not rank.
        private bool MayTargetAll(int playerId, RunPart part)
        {
            int at = part.Rule.TargetWord;
            if (at < 0 || at >= part.Words.Length) return true;

            string target = part.Words[at];
            if (int.TryParse(target, out int id)) return _gate.MayTarget(playerId, id);
            if (string.Equals(target, Me, StringComparison.OrdinalIgnoreCase)) return true;

            IReadOnlyList<IPlayer> group = GroupNamed(target);
            return group != null && group.Count == CountTargetable(playerId, group);
        }

        private IReadOnlyList<IPlayer> GroupNamed(string word)
        {
            if (string.Equals(word, "all", StringComparison.OrdinalIgnoreCase)) return _players.All;
            if (string.Equals(word, "attackers", StringComparison.OrdinalIgnoreCase)) return _players.Attacking;
            if (string.Equals(word, "defenders", StringComparison.OrdinalIgnoreCase)) return _players.Defending;

            return null;
        }

        private int CountTargetable(int playerId, IReadOnlyList<IPlayer> group)
        {
            int count = 0;
            foreach (IPlayer player in group)
            {
                if (_gate.MayTarget(playerId, player.PlayerId)) count++;
            }
            return count;
        }
    }
}
