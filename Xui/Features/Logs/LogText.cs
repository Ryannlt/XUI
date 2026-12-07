using System.Collections.Generic;
using System.Globalization;

namespace Xui.Features.Logs
{
    // A row as one line of text, for rc admin logs and chatlog.
    public static class LogText
    {
        private const string TimeFormat = "HH:mm:ss";

        public static string Line(LogRow row) => row.At.ToString(TimeFormat, CultureInfo.InvariantCulture) + " " + Body(row);

        public static string Body(LogRow row) => row.Kind switch
        {
            LogKind.Kill => Kill(row),
            LogKind.Hurt => $"{row.Actor.Name} lost {row.Number} health, {row.Text}",
            LogKind.Chat => $"[{row.Detail}] {row.Actor.Name}: {row.Text}",
            LogKind.Join => $"{row.Actor.Name} joined{(row.Detail.Length > 0 ? ", " + row.Detail : string.Empty)}",
            LogKind.Leave => $"{row.Actor.Name} left",
            LogKind.Admin => $"{row.Actor.Name}: {row.Text}",
            _ => $"Round {row.Round}: {row.Text}, {row.Detail}",
        };

        private static string Kill(LogRow row)
        {
            var parts = new List<string> { row.Text };
            if (row.Number > 0) parts.Add($"{row.Number} m");
            if (row.Has(LogMarks.Teamkill)) parts.Add("teamkill");
            if (row.Has(LogMarks.Melee)) parts.Add("in melee");
            if (row.Has(LogMarks.Multicharge)) parts.Add("out of spacing");
            string victim = row.Target.Id == row.Actor.Id ? "themselves" : row.Target.Name;
            return $"{row.Actor.Name} killed {victim}, {string.Join(", ", parts)}";
        }
    }
}
