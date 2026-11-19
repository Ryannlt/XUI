using System.Text;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // Runs a vanilla command from the panel the way the player's own rc would, credited to them in the admin feed.
    // Phase 1 is admins only; groups will ask AccessRules here instead.
    // Never ExecuteForCurrentRound: it skips the server's admin-console-disallowed gate.
    public sealed class CoreRunner
    {
        private const string Done = "Done.";

        private readonly GameConsole _console;
        private readonly AdminRegistry _admins;

        public CoreRunner(GameConsole console, AdminRegistry admins)
        {
            _console = console;
            _admins = admins;
        }

        public bool TryRun(int playerId, string command, out string reply)
        {
            if (!_admins.IsAdmin(playerId))
            {
                reply = CommandRouter.AdminsOnly;
                return false;
            }

            bool ran = _console.TryExecute(command, out string output, playerId);
            string text = WithoutTags(output).Trim();
            reply = text.Length > 0 ? text : Done;
            return ran;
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
