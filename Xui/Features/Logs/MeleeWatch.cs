using System;
using System.Collections.Generic;
using UnityEngine;

namespace Xui.Features.Logs
{
    public delegate bool PositionOf(int playerId, out Vector3 position);

    // AdminHelper's melee mark rebuilt on the server: a player is in a melee for a few seconds after a melee hit, block or clash with an enemy, and so is anyone close to them.
    // The server never says who landed a melee hit, so a melee hurt marks only the one hurt.
    // Positions are read here and never leave the server.
    public sealed class MeleeWatch
    {
        private readonly Dictionary<int, float> _lastEngaged = new();
        private readonly PositionOf _positionOf;
        private readonly Func<int, int, bool> _areEnemies;

        public MeleeWatch(PositionOf positionOf, Func<int, int, bool> areEnemies)
        {
            _positionOf = positionOf;
            _areEnemies = areEnemies;
        }

        // A block or clash between two players; teammates sparring don't count.
        public void Engage(int first, int second, float now)
        {
            if (first == second || !_areEnemies(first, second)) return;

            _lastEngaged[first] = now;
            _lastEngaged[second] = now;
        }

        public void Hit(int victimId, float now) => _lastEngaged[victimId] = now;

        public void Forget(int playerId) => _lastEngaged.Remove(playerId);

        public bool InMelee(int playerId, float now, MeleeSpan span)
        {
            if (IsEngaged(playerId, now, span.WindowSeconds)) return true;
            if (!_positionOf(playerId, out Vector3 at)) return false;

            float reach = span.ChainMeters * span.ChainMeters;
            foreach (KeyValuePair<int, float> engaged in _lastEngaged)
            {
                if (now - engaged.Value > span.WindowSeconds || !_positionOf(engaged.Key, out Vector3 other)) continue;
                if ((other - at).sqrMagnitude <= reach) return true;
            }
            return false;
        }

        private bool IsEngaged(int playerId, float now, float window) => _lastEngaged.TryGetValue(playerId, out float at) && now - at <= window;
    }

    public readonly struct MeleeSpan
    {
        public MeleeSpan(float windowSeconds, float chainMeters)
        {
            WindowSeconds = windowSeconds;
            ChainMeters = chainMeters;
        }

        public float WindowSeconds { get; }

        public float ChainMeters { get; }
    }

    // AdminHelper's multicharge rule: a mounted kill with fewer than the needed riders chained to the killer, each within compass range of the next, is out of spacing.
    public sealed class ChargeSpacing
    {
        private readonly PositionOf _positionOf;
        private readonly Func<int, bool> _isMounted;

        public ChargeSpacing(PositionOf positionOf, Func<int, bool> isMounted)
        {
            _positionOf = positionOf;
            _isMounted = isMounted;
        }

        // teammates are the killer's side, the killer among them or not.
        public bool IsOutOfSpacing(int killerId, IEnumerable<int> teammates, ChargeRule rule)
        {
            if (!_isMounted(killerId)) return false;

            return ChainOf(killerId, Riders(killerId, teammates), rule.CompassMeters) < rule.Riders;
        }

        private List<(int Id, Vector3 At)> Riders(int killerId, IEnumerable<int> teammates)
        {
            var riders = new List<(int, Vector3)>();
            foreach (int id in teammates)
            {
                if (id != killerId && _isMounted(id) && _positionOf(id, out Vector3 at)) riders.Add((id, at));
            }
            return riders;
        }

        // How many riders, the killer included, are chained to the killer.
        private int ChainOf(int killerId, List<(int Id, Vector3 At)> riders, float compass)
        {
            if (!_positionOf(killerId, out Vector3 start)) return 1;

            var reached = new List<Vector3> { start };
            float reach = compass * compass;
            for (int i = 0; i < reached.Count; i++)
            {
                for (int r = riders.Count - 1; r >= 0; r--)
                {
                    if ((riders[r].At - reached[i]).sqrMagnitude > reach) continue;
                    reached.Add(riders[r].At);
                    riders.RemoveAt(r);
                }
            }
            return reached.Count;
        }
    }

    public readonly struct ChargeRule
    {
        public ChargeRule(int riders, float compassMeters)
        {
            Riders = riders;
            CompassMeters = compassMeters;
        }

        public int Riders { get; }

        public float CompassMeters { get; }
    }
}
