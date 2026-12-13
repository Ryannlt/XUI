using Xui.Shared.Logging;
using Xui.Shared.Players;

namespace Xui.Shared.Game
{
    // One adminLog line names the player in the game's admin feed and file for what XUI runs on its own rather than as them.
    public sealed class AdminFeed
    {
        private const string AdminLog = "serverAdmin adminLog ";

        private readonly GameConsole _console;
        private readonly PlayerRegistry _players;

        public AdminFeed(GameConsole console, PlayerRegistry players)
        {
            _console = console;
            _players = players;
        }

        public void Credit(int actorId, string what, ModLog log)
        {
            string line = $"XUI: {_players.Find(actorId)?.Name ?? $"player {actorId}"} {what}";
            _console.Execute(AdminLog + line);
            log.Info(line);
        }
    }
}
