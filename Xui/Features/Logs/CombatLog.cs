using System;
using System.Collections.Generic;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Logs
{
    // Kills and hurts from the game's callbacks, with the teamkill, melee and multicharge marks worked out here on the server.
    public sealed class CombatLog : IDisposable
    {
        private readonly LogSink _sink;
        private readonly GameFeed _feed;
        private readonly PlayerRegistry _players;
        private readonly PlayerQueries _queries;
        private readonly IClock _clock;
        private readonly Func<LogRules> _rules;
        private readonly MeleeWatch _melee;
        private readonly ChargeSpacing _spacing;
        private readonly List<int> _teammates = new();

        public CombatLog(LogSink sink, LogsParts parts, Func<int, bool> isMounted)
        {
            ModContext context = parts.Context;
            _sink = sink;
            _feed = context.Feed;
            _players = context.Players;
            _queries = context.Queries;
            _clock = context.Clock;
            _rules = parts.Rules;
            _melee = new MeleeWatch(_queries.TryGetPosition, AreEnemies);
            _spacing = new ChargeSpacing(_queries.TryGetPosition, isMounted);
            _feed.Killed += OnKilled;
            _feed.Hurt += OnHurt;
            _feed.MeleeMet += OnMeleeMet;
            _players.IdFreed += _melee.Forget;
        }

        public void Dispose()
        {
            _feed.Killed -= OnKilled;
            _feed.Hurt -= OnHurt;
            _feed.MeleeMet -= OnMeleeMet;
            _players.IdFreed -= _melee.Forget;
        }

        public static HarmKind HarmOf(string reason)
        {
            string name = reason ?? string.Empty;
            if (name.IndexOf("Melee", StringComparison.OrdinalIgnoreCase) >= 0) return HarmKind.Melee;
            if (name.IndexOf("Firearm", StringComparison.OrdinalIgnoreCase) >= 0) return HarmKind.Ranged;

            foreach (string word in new[] { "Cannon", "Artillery", "Explosion", "Rocket" })
            {
                if (name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return HarmKind.Artillery;
            }
            return HarmKind.Other;
        }

        // A teamkill needs two different players on one side; a suicide never counts (AdminHelper's rule).
        public static bool IsTeamkill(LogPerson killer, LogPerson victim) =>
            killer.Id != victim.Id && killer.Faction.Length > 0 && string.Equals(killer.Faction, victim.Faction, StringComparison.Ordinal);

        private void OnKilled(int killerId, int victimId, string reason, string details)
        {
            HarmKind harm = HarmOf(reason);
            float now = _clock.GameSeconds;
            if (harm == HarmKind.Melee) _melee.Engage(killerId, victimId, now);
            LogPerson killer = _sink.PersonOf(killerId);
            LogPerson victim = _sink.PersonOf(victimId);
            var row = new LogRow { Kind = LogKind.Kill, Actor = killer, Target = victim, Text = details.Length > 0 ? details : Spaced(reason), Detail = harm.ToString(), Number = Meters(killerId, victimId) };
            row.Marks = MarksOf(killer, victim, now);
            _sink.Add(row);
        }

        private string MarksOf(LogPerson killer, LogPerson victim, float now)
        {
            LogRules rules = _rules();
            bool teamkill = IsTeamkill(killer, victim);
            string marks = teamkill ? LogMarks.Teamkill.ToString() : string.Empty;
            if (_melee.InMelee(victim.Id, now, new MeleeSpan(rules.Number(LogRules.MeleeWindow), rules.Number(LogRules.MeleeChain)))) marks += LogMarks.Melee;
            if (!teamkill && rules.Switch(LogRules.Multicharge) && _spacing.IsOutOfSpacing(killer.Id, TeammatesOf(killer.Id), new ChargeRule(rules.Number(LogRules.Riders), rules.Number(LogRules.Compass)))) marks += LogMarks.Multicharge;
            return marks;
        }

        private void OnHurt(int playerId, float oldHp, float newHp, string reason)
        {
            HarmKind harm = HarmOf(reason);
            if (harm == HarmKind.Melee) _melee.Hit(playerId, _clock.GameSeconds);
            int lost = (int)Math.Round(oldHp - newHp);
            if (lost <= 0) return;

            var row = new LogRow { Kind = LogKind.Hurt, Actor = _sink.PersonOf(playerId), Text = Spaced(reason), Detail = harm.ToString(), Number = lost };
            if (newHp <= 0f) row.Marks = LogMarks.Died.ToString();
            _sink.Add(row);
        }

        private void OnMeleeMet(int first, int second) => _melee.Engage(first, second, _clock.GameSeconds);

        private bool AreEnemies(int first, int second)
        {
            IPlayer a = _players.Find(first);
            IPlayer b = _players.Find(second);
            return a?.Faction != null && b?.Faction != null && a.Faction != b.Faction;
        }

        private List<int> TeammatesOf(int killerId)
        {
            _teammates.Clear();
            IPlayer killer = _players.Find(killerId);
            foreach (IPlayer player in _players.All)
            {
                if (player.IsAlive && killer != null && player.Faction == killer.Faction) _teammates.Add(player.PlayerId);
            }
            return _teammates;
        }

        // Rounded meters between the two; 0 when either can't be placed. Only the number leaves the server.
        private int Meters(int killerId, int victimId)
        {
            if (killerId == victimId || !_queries.TryGetPosition(killerId, out UnityEngine.Vector3 from) || !_queries.TryGetPosition(victimId, out UnityEngine.Vector3 to)) return 0;

            return (int)Math.Round((to - from).magnitude);
        }

        // "ShotByFirearm" reads as "Shot By Firearm".
        public static string Spaced(string name)
        {
            var text = new System.Text.StringBuilder();
            foreach (char c in name ?? string.Empty)
            {
                if (char.IsUpper(c) && text.Length > 0) text.Append(' ');
                text.Append(c);
            }
            return text.ToString();
        }
    }
}
