using System;
using Holdfast.Modding;
using UnityEngine;
using Xui.Features.Core;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Combat
{
    // Every shot and blast is ownerless, so it hurts every side and credits nobody, as the game's rc combat does.
    // Replies name players and counts, never places, so a group member learns nothing about where anyone is.
    public sealed class Strikes
    {
        private const string Me = "me";
        private const string Source = "XUI";
        private const double FullTurn = Math.PI * 2d;

        private readonly IModCombat _combat;
        private readonly PlayerQueries _queries;
        private readonly PlayerRegistry _players;
        private readonly CoreAccess _access;
        private readonly System.Random _random = new();

        public Strikes(ModContext context, CoreAccess access)
        {
            _combat = context.Combat;
            _queries = context.Queries;
            _players = context.Players;
            _access = access;
        }

        private readonly struct Aim
        {
            public Aim(int actor, int target, Vector3 at)
            {
                Actor = actor;
                Target = target;
                At = at;
            }

            public int Actor { get; }

            public int Target { get; }

            public Vector3 At { get; }
        }

        public WordReply Run(int actorId, string word, string[] args)
        {
            CombatOrder order = CombatOrders.Parse(word, args);
            if (!order.IsValid) return WordReply.Refused(order.Error);

            RunVerdict verdict = _access.Check(actorId, $"admin {word} {string.Join(" ", args)}");
            if (!verdict.IsAllowed) return WordReply.Refused(verdict.Refusal);
            if (_combat == null) return WordReply.Refused("The game gave XUI no combat handle.");

            int target = string.Equals(order.Target, Me, StringComparison.OrdinalIgnoreCase) ? actorId : int.TryParse(order.Target, out int id) ? id : -1;
            if (!_queries.TryGetStatus(target, out QueryServerPlayerStatus status) || !status.Vitals.IsAlive) return WordReply.Refused($"{NameOf(target)} isn't alive.");

            var aim = new Aim(actorId, target, status.Position);
            return word switch
            {
                CombatOrders.StrikeWord => Strike(order, aim),
                CombatOrders.ExplodeWord => Explode(order, aim),
                _ => Hit(order, aim),
            };
        }

        private WordReply Strike(CombatOrder order, Aim aim)
        {
            if (order.Start == ProjectileStart.Player && aim.Actor == aim.Target) return WordReply.Refused("A shot can't start in front of the player it is aimed at.");

            int fired = 0;
            for (int i = 0; i < order.Count; i++)
            {
                if (_combat.LaunchProjectileAt(Shot(order, aim)) >= 0) fired++;
            }
            return Counted(fired, order, aim.Target);
        }

        private ModProjectileTargetRequest Shot(CombatOrder order, Aim aim)
        {
            bool aimed = order.Count == 1 && order.Spread <= 0f;
            return new ModProjectileTargetRequest
            {
                Ammo = order.Ammo, Launcher = order.Launcher, ControlledRockets = order.ControlledRockets, DamageScale = 1f,
                Start = order.Start, StartPlayerId = order.Start == ProjectileStart.Player ? aim.Actor : -1,
                TargetPlayerId = aimed ? aim.Target : -1, Target = aimed ? aim.At : Scattered(aim.At, order.Spread),
                OwnerPlayerId = -1, SourceName = Source,
            };
        }

        private WordReply Explode(CombatOrder order, Aim aim)
        {
            int set = 0;
            for (int i = 0; i < order.Count; i++)
            {
                var blast = new ModExplosionRequest { Type = order.Explosion, Position = Scattered(aim.At, order.Spread), OwnerPlayerId = -1, SourceName = Source };
                if (_combat.Explode(blast)) set++;
            }
            return Counted(set, order, aim.Target);
        }

        private WordReply Hit(CombatOrder order, Aim aim)
        {
            var hit = new ModPlayerDamageRequest
            {
                PlayerId = aim.Target, Type = order.DamageType, Damage = order.Damage, Lethal = order.Lethal, Headshot = order.Headshot,
                OwnerPlayerId = -1, SourceName = Source,
            };
            ModDamageOutcome outcome = _combat.DamagePlayer(hit);
            return outcome == ModDamageOutcome.Refused ? WordReply.Refused($"The game refused the hit on {NameOf(aim.Target)}.") : WordReply.Done($"Sent the hit at {NameOf(aim.Target)}; the game's damage rules still apply.");
        }

        private Vector3 Scattered(Vector3 at, float spread)
        {
            double angle = _random.NextDouble() * FullTurn;
            float distance = spread * (float)Math.Sqrt(_random.NextDouble());
            return at + new Vector3((float)Math.Cos(angle) * distance, 0f, (float)Math.Sin(angle) * distance);
        }

        private WordReply Counted(int done, CombatOrder order, int target)
        {
            string what = order.Word == CombatOrders.StrikeWord ? "shot" : "blast";
            if (done == 0) return WordReply.Refused($"The game refused every {what} at {NameOf(target)}.");
            string text = done == order.Count ? $"{done} {what}(s) at {NameOf(target)}." : $"{done} of {order.Count} {what}(s) at {NameOf(target)}; the game refused the rest.";
            return WordReply.Done(text);
        }

        private string NameOf(int id) => _players.Find(id)?.Name ?? $"Player {id}";
    }
}
