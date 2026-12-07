using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xui.Features.Logs
{
    // One XUI day file, XUI/logs/yyyy-MM-dd.log: a line per row, fields split by " | ", readable by hand and read back for the tab's day picker.
    public static class LogFileText
    {
        public const string Folder = "logs";
        public const string Extension = ".log";
        public const string Header = "# XUI log, times in UTC.\n# time | kind | round | id | AGS id | name | side | target id | target AGS id | target name | target side | text | detail | number | marks\n";
        private const string Separator = " | ";
        private const char Return = (char)13;
        private const int AgsOffset = 1;
        private const int NameOffset = 2;
        private const int SideOffset = 3;
        private const string TimeFormat = "HH:mm:ss";
        private const string DayFormat = "yyyy-MM-dd";

        private enum Field
        {
            Time, Kind, Round, ActorId, ActorAgs, ActorName, ActorSide, TargetId, TargetAgs, TargetName, TargetSide, Text, Detail, Number, Marks, Count,
        }

        public static string DayText(DateTime day) => day.ToString(DayFormat, CultureInfo.InvariantCulture);

        public static string NameOf(DateTime day) => DayText(day) + Extension;

        public static bool TryDay(string text, out DateTime day) =>
            DateTime.TryParseExact(text, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out day);

        public static string Line(LogRow row)
        {
            var fields = new[]
            {
                row.At.ToString(TimeFormat, CultureInfo.InvariantCulture), row.Kind.ToString(), Int(row.Round), Int(row.Actor.Id), row.Actor.BackendId, Clean(row.Actor.Name), row.Actor.Faction,
                Int(row.Target.Id), row.Target.BackendId, Clean(row.Target.Name), row.Target.Faction, Clean(row.Text), Clean(row.Detail), Int(row.Number), MarksOf(row),
            };
            return string.Join(Separator, fields);
        }

        public static void Append(StringBuilder text, LogRow row) => text.Append(Line(row)).Append('\n');

        // Rows of a file written on that day; lines it can't read are skipped.
        public static List<LogRow> Read(string text, DateTime day)
        {
            var rows = new List<LogRow>();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.TrimEnd(Return);
                if (line.Trim().Length > 0 && line[0] != '#' && TryRead(line, day.Date, out LogRow row)) rows.Add(row);
            }
            return rows;
        }

        private static bool TryRead(string line, DateTime day, out LogRow row)
        {
            row = null;
            string[] f = line.Split(new[] { Separator }, StringSplitOptions.None);
            if (f.Length < (int)Field.Count || !Enum.TryParse(f[(int)Field.Kind], out LogKind kind)) return false;
            if (!TimeSpan.TryParseExact(f[(int)Field.Time], @"hh\:mm\:ss", CultureInfo.InvariantCulture, out TimeSpan time)) return false;

            row = new LogRow
            {
                Kind = kind, At = day + time, Round = ToInt(f[(int)Field.Round]), Text = f[(int)Field.Text], Detail = f[(int)Field.Detail], Number = ToInt(f[(int)Field.Number]), Marks = f[(int)Field.Marks],
                Actor = Person(f, Field.ActorId),
                Target = Person(f, Field.TargetId),
            };
            row.Actor.IsBot = row.Has(LogMarks.ActorBot);
            row.Target.IsBot = row.Has(LogMarks.TargetBot);
            row.Marks = row.Marks.Replace(LogMarks.ActorBot.ToString(), string.Empty).Replace(LogMarks.TargetBot.ToString(), string.Empty);
            return true;
        }

        private static string MarksOf(LogRow row) => row.Marks + (row.Actor.IsBot ? LogMarks.ActorBot.ToString() : string.Empty) + (row.Target.IsBot ? LogMarks.TargetBot.ToString() : string.Empty);

        // A person's four fields follow one another: id, AGS id, name, side.
        private static LogPerson Person(string[] f, Field first)
        {
            int i = (int)first;
            return new LogPerson { Id = ToInt(f[i]), BackendId = f[i + AgsOffset], Name = f[i + NameOffset], Faction = f[i + SideOffset] };
        }

        // A field never holds the separator or a line break, so a chat line can't forge a row.
        public static string Clean(string text) => (text ?? string.Empty).Replace('|', '/').Replace('\n', ' ').Replace('\r', ' ').Trim();

        private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static int ToInt(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
    }
}
