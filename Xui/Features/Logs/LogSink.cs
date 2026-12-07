using System;
using Xui.Shared.Game;
using Xui.Shared.Players;
using Xui.Shared.Rounds;

namespace Xui.Features.Logs
{
    // Where every captured row goes: stamped with the time and round, kept in the book, then announced for the day file, the echo and the tab.
    public sealed class LogSink
    {
        private readonly LogBook _book;
        private readonly IClock _clock;
        private readonly RoundTracker _round;
        private readonly PlayerRegistry _players;

        public LogSink(LogBook book, ModContext context)
        {
            _book = book;
            _clock = context.Clock;
            _round = context.Round;
            _players = context.Players;
        }

        public event Action<LogRow> Logged;

        public DateTime Now => _clock.UtcNow;

        public void Add(LogRow row)
        {
            row.At = _clock.UtcNow;
            row.Round = _round.Current.RoundId;
            _book.Add(row);
            Logged?.Invoke(row);
        }

        // Who a player id is right now; an unknown id still keeps its number.
        public LogPerson PersonOf(int playerId)
        {
            IPlayer player = _players.Find(playerId);
            return player == null ? new LogPerson { Id = playerId, Name = playerId < 0 ? string.Empty : $"Player {playerId}" } : PersonOf(player);
        }

        // The registry forgets a player before it says they left, so a leave names them from the player it hands over.
        public static LogPerson PersonOf(IPlayer player)
        {
            int playerId = player.PlayerId;
            return new LogPerson
            {
                Id = playerId, BackendId = player is Player human ? human.BackendId : string.Empty, Name = player.Name, IsBot = player.IsBot,
                Faction = player.Faction.HasValue ? FactionResolver.DisplayName(player.Faction.Value) : string.Empty,
            };
        }
    }
}
