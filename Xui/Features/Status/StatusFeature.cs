using System;
using Xui.Shared.Logging;
using Xui.Shared.Players;
using Xui.Shared.Rounds;

namespace Xui.Features.Status
{
    public sealed class StatusFeature : IDisposable
    {
        private readonly RoundTracker _round;
        private readonly ModLog _log;

        public StatusFeature(ModContext context)
        {
            _round = context.Round;
            _log = context.Log.For("Status");
            context.Commands.Register(new StatusCommand(context.Round, context.Players, context.Replies));
            _round.RoundStarted += OnRoundStarted;
        }

        public void Dispose()
        {
            _round.RoundStarted -= OnRoundStarted;
        }

        private void OnRoundStarted(RoundInfo round)
        {
            string attacking = FactionResolver.DisplayName(round.AttackingFaction);
            string defending = FactionResolver.DisplayName(round.DefendingFaction);
            _log.Info($"Round {round.RoundId} on {round.MapName}, {round.GameMode}. Attacking {attacking}, defending {defending}.");
        }
    }
}
