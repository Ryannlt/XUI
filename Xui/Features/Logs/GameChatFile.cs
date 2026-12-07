using System;
using System.Collections.Generic;
using System.Globalization;

namespace Xui.Features.Logs
{
    // The game's own chat log (-chatLogFilePath), the only place regiment chat reaches: the game never hands regiment chat to mods.
    // A line reads "[dd/MM/yyyy HH:mm:ss] <AGS id> => <name>, <channel>, (Muted: <bool>): <text>", in the server's local time (Legacy decompile, ServerChatHandler).
    // The game writes the file at each round's reset, so its lines arrive a round late.
    public static class GameChatFile
    {
        private const string TimeFormat = "dd/MM/yyyy HH:mm:ss";
        private const string Arrow = " => ";
        private const string MutedMark = ", (Muted: ";
        private const string TextMark = "): ";
        private const string ChannelSplit = ", ";

        // Lines of one channel, as chat rows with no player id, oldest first; lines it can't read are skipped.
        public static List<LogRow> Read(string text, string channel)
        {
            var rows = new List<LogRow>();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                if (TryRead(raw.Trim(), out LogRow row) && string.Equals(row.Detail, channel, StringComparison.OrdinalIgnoreCase)) rows.Add(row);
            }
            return rows;
        }

        private static bool TryRead(string line, out LogRow row)
        {
            row = null;
            (string stamp, string rest) = Cut(line, "] ", false);
            (string ags, string said) = Cut(rest, Arrow, false);
            (string speaker, string tail) = Cut(said, MutedMark, false);
            (string name, string channel) = Cut(speaker, ChannelSplit, true);
            string text = Cut(tail, TextMark, false).After;
            if (channel == null || text == null || !stamp.StartsWith("[", StringComparison.Ordinal)) return false;
            if (!DateTime.TryParseExact(stamp.Substring(1), TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTime at)) return false;

            row = new LogRow { Kind = LogKind.Chat, At = at.ToUniversalTime(), Detail = channel.Trim(), Text = text.Trim(), Actor = new LogPerson { BackendId = ags.Trim(), Name = name.Trim() } };
            return true;
        }

        // The text either side of a mark, or nulls when the text or the mark is missing; a name may hold ", " too, so the channel is cut at the last one.
        private static (string Before, string After) Cut(string text, string mark, bool last)
        {
            int at = text == null ? -1 : last ? text.LastIndexOf(mark, StringComparison.Ordinal) : text.IndexOf(mark, StringComparison.Ordinal);
            return at < 0 ? (null, null) : (text.Substring(0, at), text.Substring(at + mark.Length));
        }
    }
}
