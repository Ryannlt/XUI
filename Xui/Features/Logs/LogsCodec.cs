using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Logs
{
    // LogsData as the page's data text. Rows travel as arrays of texts in a fixed order, since a round can hold hundreds of kills.
    public static class LogsCodec
    {
        private enum Row
        {
            Kind, At, Round, ActorId, ActorAgs, ActorName, ActorSide, ActorBot, TargetId, TargetAgs, TargetName, TargetSide, TargetBot, Text, Detail, Number, Marks,
        }

        private enum Tgt
        {
            Id, Ags, Allowed,
        }

        private enum Rule
        {
            Name, Value,
        }

        private enum Rnd
        {
            Id, Map, Mode, Sides, Start, End, Winner,
        }

        public static string Write(LogsData data)
        {
            var json = new JsonWriter().BeginObject().Name("now").Number(data.Now).Name("mode").Number((int)data.Mode).Name("scope").String(data.Scope).Name("round").Number(data.CurrentRound);
            json.Name("may").BeginObject().Name("logs").Bool(data.May.Logs).Name("chat").Bool(data.May.Chat).Name("files").Bool(data.May.Files).Name("setup").Bool(data.May.Setup).Name("adminChat").Bool(data.May.AdminChat).EndObject();
            Cells(json.Name("rows"), data.Rows, CellsOf);
            Cells(json.Name("rounds"), data.Rounds, CellsOf);
            Texts(json.Name("days"), data.Days);
            Cells(json.Name("targets"), data.Targets, t => new[] { Int(t.PlayerId), t.BackendId, Int(t.Allowed) });
            Cells(json.Name("rules"), data.Rules, r => new[] { r.Key, r.Value });
            WriteFile(json.Name("file"), data.File);
            return json.EndObject().ToString();
        }

        public static LogsData Read(string text)
        {
            var data = new LogsData();
            if (!JsonReader.TryParse(text, out object tree) || tree is not Dictionary<string, object> json) return data;

            data.Now = (long)Number(json, "now");
            data.Mode = (LogMode)(int)Number(json, "mode");
            data.Scope = Str(json, "scope");
            data.CurrentRound = (int)Number(json, "round");
            Dictionary<string, object> may = Child(json, "may");
            data.May = new LogsAbilities { Logs = Flag(may, "logs"), Chat = Flag(may, "chat"), Files = Flag(may, "files"), Setup = Flag(may, "setup"), AdminChat = Flag(may, "adminChat") };
            foreach (string[] c in Rows(json, "rows")) data.Rows.Add(ReadRow(c));
            foreach (string[] c in Rows(json, "rounds")) data.Rounds.Add(ReadRound(c));
            data.Days = Texts(json, "days");
            foreach (string[] c in Rows(json, "targets")) data.Targets.Add(new LogTarget { PlayerId = ToInt(At(c, (int)Tgt.Id)), BackendId = At(c, (int)Tgt.Ags), Allowed = ToInt(At(c, (int)Tgt.Allowed)) });
            foreach (string[] c in Rows(json, "rules")) data.Rules.Add(new KeyValuePair<string, string>(At(c, (int)Rule.Name), At(c, (int)Rule.Value)));
            data.File = ReadFile(Child(json, "file"));
            return data;
        }

        private static void WriteFile(JsonWriter json, LogsFileView file)
        {
            json.BeginObject().Name("source").String(file.Source).Name("path").String(file.Path).Name("page").Number(file.Page).Name("pages").Number(file.Pages).Name("problem").String(file.Problem);
            Texts(json.Name("lines"), file.Lines);
            Texts(json.Name("paths"), file.Paths);
            json.EndObject();
        }

        private static LogsFileView ReadFile(Dictionary<string, object> json) => new()
        {
            Source = Str(json, "source"), Path = Str(json, "path"), Page = (int)Number(json, "page"), Pages = Math.Max(1, (int)Number(json, "pages")), Problem = Str(json, "problem"),
            Lines = Texts(json, "lines"), Paths = Texts(json, "paths"),
        };

        private static string[] CellsOf(LogRow r) => new[]
        {
            Int((int)r.Kind), Long(Unix(r.At)), Int(r.Round), Int(r.Actor.Id), r.Actor.BackendId, r.Actor.Name, r.Actor.Faction, Bit(r.Actor.IsBot),
            Int(r.Target.Id), r.Target.BackendId, r.Target.Name, r.Target.Faction, Bit(r.Target.IsBot), r.Text, r.Detail, Int(r.Number), r.Marks,
        };

        private static LogRow ReadRow(string[] c) => new()
        {
            Kind = (LogKind)ToInt(At(c, (int)Row.Kind)), At = FromUnix(ToLong(At(c, (int)Row.At))), Round = ToInt(At(c, (int)Row.Round)),
            Actor = new LogPerson { Id = ToInt(At(c, (int)Row.ActorId)), BackendId = At(c, (int)Row.ActorAgs), Name = At(c, (int)Row.ActorName), Faction = At(c, (int)Row.ActorSide), IsBot = At(c, (int)Row.ActorBot) == "1" },
            Target = new LogPerson { Id = ToInt(At(c, (int)Row.TargetId)), BackendId = At(c, (int)Row.TargetAgs), Name = At(c, (int)Row.TargetName), Faction = At(c, (int)Row.TargetSide), IsBot = At(c, (int)Row.TargetBot) == "1" },
            Text = At(c, (int)Row.Text), Detail = At(c, (int)Row.Detail), Number = ToInt(At(c, (int)Row.Number)), Marks = At(c, (int)Row.Marks),
        };

        private static string[] CellsOf(RoundSummary r) => new[] { Int(r.Id), r.Map, r.Mode, r.Sides, Long(Unix(r.Start)), r.End.HasValue ? Long(Unix(r.End.Value)) : "0", r.Winner };

        private static RoundSummary ReadRound(string[] c)
        {
            long end = ToLong(At(c, (int)Rnd.End));
            return new RoundSummary
            {
                Id = ToInt(At(c, (int)Rnd.Id)), Map = At(c, (int)Rnd.Map), Mode = At(c, (int)Rnd.Mode), Sides = At(c, (int)Rnd.Sides), Start = FromUnix(ToLong(At(c, (int)Rnd.Start))),
                End = end > 0 ? FromUnix(end) : null, Winner = At(c, (int)Rnd.Winner),
            };
        }

        public static long Unix(DateTime time) => (long)(time - DateTime.UnixEpoch).TotalSeconds;

        public static DateTime FromUnix(long seconds) => DateTime.UnixEpoch.AddSeconds(seconds);

        private static void Cells<T>(JsonWriter json, List<T> rows, Func<T, string[]> cells)
        {
            json.BeginArray();
            foreach (T row in rows) Texts(json, cells(row));
            json.EndArray();
        }

        private static void Texts(JsonWriter json, IEnumerable<string> texts)
        {
            json.BeginArray();
            foreach (string text in texts) json.String(text ?? string.Empty);
            json.EndArray();
        }

        private static List<string[]> Rows(Dictionary<string, object> json, string name)
        {
            var rows = new List<string[]>();
            if (!json.TryGetValue(name, out object value) || value is not List<object> items) return rows;

            foreach (object item in items)
            {
                if (item is List<object> cells) rows.Add(cells.ConvertAll(cell => cell as string ?? string.Empty).ToArray());
            }
            return rows;
        }

        private static List<string> Texts(Dictionary<string, object> json, string name) =>
            json.TryGetValue(name, out object value) && value is List<object> items ? items.ConvertAll(item => item as string ?? string.Empty) : new List<string>();

        private static Dictionary<string, object> Child(Dictionary<string, object> json, string name) =>
            json.TryGetValue(name, out object value) && value is Dictionary<string, object> child ? child : new Dictionary<string, object>();

        private static string Str(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is string text ? text : string.Empty;

        private static bool Flag(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is true;

        private static double Number(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is double number ? number : 0;

        private static string At(string[] cells, int index) => index < cells.Length ? cells[index] : string.Empty;

        private static int ToInt(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

        private static long ToLong(string text) => long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) ? value : 0;

        private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Long(long value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Bit(bool value) => value ? "1" : "0";
    }
}
