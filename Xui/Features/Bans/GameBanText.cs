using System;
using System.Collections.Generic;
using System.Text;

namespace Xui.Features.Bans
{
    // One line of the game's ban list.
    public sealed class GameBan
    {
        private const string Dash = " - ";

        // An AGS id or a platform id; the game matches either, exactly, case and all.
        public string Id { get; set; } = string.Empty;

        // What followed the #, which the game writes as "<platform id> - <name>".
        public string Note { get; set; } = string.Empty;

        public string Name
        {
            get
            {
                int dash = Note.IndexOf(Dash, StringComparison.Ordinal);
                return dash >= 0 ? Note.Substring(dash + Dash.Length).Trim() : Note;
            }
        }
    }

    // The game's bannedplayers file: one id a line, # starts a comment, and the game writes "<AGS id> # <platform id> - <name>".
    // The game re-reads it within 5 seconds of a change and kicks anyone on it, so writing it is enough.
    public static class GameBanText
    {
        private const char Comment = '#';

        public static List<GameBan> Read(string text)
        {
            var bans = new List<GameBan>();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == Comment) continue;

                int mark = line.IndexOf(Comment);
                string id = (mark < 0 ? line : line.Substring(0, mark)).Trim();
                if (id.Length > 0) bans.Add(new GameBan { Id = id, Note = mark < 0 ? string.Empty : line.Substring(mark + 1).Trim() });
            }
            return bans;
        }

        public static bool Lists(string text, string id) => Read(text).Exists(ban => ban.Id == id);

        public static string With(string text, SanctionTarget target)
        {
            if (Lists(text, target.BackendId)) return text;

            var result = new StringBuilder(text ?? string.Empty);
            if (result.Length > 0 && result[result.Length - 1] != '\n') result.Append('\n');
            string platform = target.SteamId == 0 ? "console" : target.SteamId.ToString();
            return result.Append(target.BackendId).Append(" # ").Append(platform).Append(" - ").Append(BanText.Clean(target.Name)).Append('\n').ToString();
        }

        // Drops every line naming any of the ids, as the AGS line XUI wrote and a Steam id line someone added by hand.
        public static string Without(string text, params string[] ids)
        {
            var kept = new StringBuilder();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int mark = line.IndexOf(Comment);
                string id = (mark < 0 ? line : line.Substring(0, mark)).Trim();
                if (id.Length > 0 && Array.IndexOf(ids, id) >= 0) continue;

                kept.Append(line).Append('\n');
            }
            return kept.ToString().TrimEnd('\n') + "\n";
        }
    }
}
