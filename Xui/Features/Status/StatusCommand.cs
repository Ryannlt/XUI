using Xui.Shared;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Players;
using Xui.Shared.Rounds;

namespace Xui.Features.Status
{
    public sealed class StatusCommand : IConsoleCommand
    {
        private readonly RoundTracker _round;
        private readonly PlayerRegistry _players;
        private readonly Replies _replies;

        public StatusCommand(RoundTracker round, PlayerRegistry players, Replies replies)
        {
            _round = round;
            _players = players;
            _replies = replies;
        }

        public string Name => "Xui";

        public bool Validate(string[] parameters, out string errorMessage)
        {
            errorMessage = parameters.Length == 0 ? string.Empty : $"Usage: rc {Name}";
            return parameters.Length == 0;
        }

        public bool Execute(int playerId, string[] parameters)
        {
            RoundInfo round = _round.Current;
            _replies.Send(playerId, $"XUI {XuiVersion.Text}: round {round.RoundId} on {round.MapName}, {_players.All.Count} players tracked.");
            return true;
        }
    }
}
