using System.Text;

namespace Xui.Features.Bans
{
    // The record's words for the game's ServerAdminAction names, kept as names since HBox adds values the Legacy enum lacks.
    public static class AdminActionNames
    {
        public static (string Label, RecordCategory Category) Of(string action) => action switch
        {
            "PrivateMessage" => ("Message", RecordCategory.Chat),
            "Slay" => ("Slay", RecordCategory.Life),
            "Slap" => ("Slap", RecordCategory.Life),
            "Revive" => ("Revive", RecordCategory.Life),
            "Kick" => ("Kick", RecordCategory.Discipline),
            "Ban" => ("Ban (game list)", RecordCategory.Discipline),
            "TempVoipMute" or "VoipMute" => ("Voice mute", RecordCategory.Discipline),
            "TempVoipUnmute" or "VoipUnmute" => ("Voice unmute", RecordCategory.Discipline),
            "TempChatMute" or "ChatMute" => ("Chat mute", RecordCategory.Discipline),
            "TempChatUnmute" or "ChatUnmute" => ("Chat unmute", RecordCategory.Discipline),
            "AddMicSpammer" => ("Marked mic spammer", RecordCategory.Discipline),
            "RemoveMicSpammer" => ("Unmarked mic spammer", RecordCategory.Discipline),
            _ => (Spaced(action), RecordCategory.Other),
        };

        private static string Spaced(string name)
        {
            var text = new StringBuilder();
            foreach (char c in name ?? string.Empty)
            {
                if (char.IsUpper(c) && text.Length > 0) text.Append(' ').Append(char.ToLowerInvariant(c));
                else text.Append(c);
            }
            return text.ToString();
        }
    }
}
