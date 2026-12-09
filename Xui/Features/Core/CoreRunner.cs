using System;
using System.Text;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // Runs a vanilla command from the panel for the player, credited to them in the admin feed, so a group member needs no rc login.
    // Never ExecuteForCurrentRound: it skips the server's admin-console-disallowed gate.
    public sealed class CoreRunner
    {
        private const string Done = "Done.";
        private const string Failed = "The game didn't run it.";
        private const string BotKicked = "Kicked the bot.";

        private readonly GameConsole _console;
        private readonly CoreAccess _access;
        private readonly PlayerRegistry _players;
        private readonly ModLog _log;

        public CoreRunner(CoreAccess access, ModContext context)
        {
            _console = context.Console;
            _access = access;
            _players = context.Players;
            _log = context.Log.For("Run");
        }

        // An allowed command, just before the game runs it: a teleport's return point is taken here.
        public event Action<int, string> Running;

        // A command the game ran, after it ran: player id, then the command.
        public event Action<int, string> Ran;

        public bool TryRun(int playerId, string command, out string reply)
        {
            RunVerdict verdict = _access.Check(playerId, command);
            if (!verdict.IsAllowed)
            {
                _log.Info($"Player {playerId} ({_access.GroupOf(playerId)}) was refused '{command}': {verdict.Refusal}");
                reply = verdict.Refusal;
                return false;
            }

            Running?.Invoke(playerId, command);
            bool ran = TryExecute(playerId, command, out string output);
            if (ran) Ran?.Invoke(playerId, command);
            if (!_access.IsAdmin(playerId)) _log.Info($"Player {playerId} ({_access.GroupOf(playerId)}) ran '{command}': {(ran ? "ok" : "failed")}.");

            string text = verdict.ShowsOutput ? WithoutTags(output).Trim() : string.Empty;
            reply = text.Length > 0 ? text : ran ? Done : Failed;
            return ran;
        }

        private bool TryExecute(int playerId, string command, out string output)
        {
            int botId = BotKickTarget(command);
            bool ran = _console.TryExecute(command, out output, playerId);
            if (ran || botId < 0 || _players.Find(botId) != null) return ran;

            output = BotKicked;
            return true;
        }

        // The game kicks a bot at once but always answers that it was unable to, so a bot gone after its kick counts as kicked.
        private int BotKickTarget(string command)
        {
            string[] words = command.Trim().Split(' ');
            const int kickWords = 3;
            const int targetWord = 2;
            bool isKick = words.Length == kickWords && words[0].Equals("serverAdmin", StringComparison.OrdinalIgnoreCase) && words[1].Equals("kick", StringComparison.OrdinalIgnoreCase);
            if (!isKick || !int.TryParse(words[targetWord], out int id)) return -1;
            return _players.Find(id) is { IsBot: true } ? id : -1;
        }

        // The game's console output carries TextMeshPro color tags meant for its own console window.
        public static string WithoutTags(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var plain = new StringBuilder(text.Length);
            bool inTag = false;
            foreach (char c in text)
            {
                if (c == '<') inTag = true;
                else if (c == '>' && inTag) inTag = false;
                else if (!inTag) plain.Append(c);
            }
            return plain.ToString();
        }
    }
}
