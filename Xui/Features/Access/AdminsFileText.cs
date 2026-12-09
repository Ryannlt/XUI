using System;
using System.Collections.Generic;

namespace Xui.Features.Access
{
    // The server's admins file: one SteamID64 per line, anything after # a comment (the format Test-BetaMods.ps1 and HBox's Play write).
    public static class AdminsFileText
    {
        private const char Comment = '#';

        public static bool Lists(string text, ulong steamId) => SteamIds(text).Contains(steamId);

        public static List<ulong> SteamIds(string text)
        {
            var ids = new List<ulong>();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string line = (comment < 0 ? raw : raw.Substring(0, comment)).Trim();
                if (ulong.TryParse(line, out ulong id)) ids.Add(id);
            }
            return ids;
        }

        // Keeps the file's own line ending, and never joins the new line onto a last line that has none.
        public static string WithAdmin(string text, ulong steamId, string note)
        {
            text ??= string.Empty;
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            string start = text.Length == 0 || text.EndsWith("\n", StringComparison.Ordinal) ? text : text + newline;
            return $"{start}{steamId} {Comment} {note}{newline}";
        }
    }
}
