using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Bans
{
    // BansData as the page's data text. Rows travel as arrays of texts in a fixed order, since a busy server sends hundreds of record lines.
    public static class BansCodec
    {
        private enum Row
        {
            Kind, Scope, BackendId, SteamId, Name, Reason, Details, By, ByGroup, At, Length, Ended, LiftedBy, InGameList, Number, MayLift,
        }

        private enum Rec
        {
            At, Actor, ActorGroup, Action, Category, BackendId, Name, Detail,
        }

        private enum Who
        {
            PlayerId, BackendId, Name, Above,
        }

        public static string Write(BansData data)
        {
            var json = new JsonWriter().BeginObject().Name("now").Number(data.Now);
            WriteAbilities(json.Name("may"), data.May);
            WriteRules(json.Name("rules"), data.Rules);
            Cells(json.Name("rows"), data.Rows, CellsOf);
            Cells(json.Name("record"), data.Record, CellsOf);
            Cells(json.Name("players"), data.Players, CellsOf);
            return json.EndObject().ToString();
        }

        public static BansData Read(string text)
        {
            var data = new BansData();
            if (!JsonReader.TryParse(text, out object tree) || tree is not Dictionary<string, object> json) return data;

            data.Now = (long)Number(json, "now");
            data.May = ReadAbilities(Child(json, "may"));
            data.Rules = ReadRules(Child(json, "rules"));
            foreach (string[] cells in Rows(json, "rows")) data.Rows.Add(ReadRow(cells));
            foreach (string[] cells in Rows(json, "record")) data.Record.Add(ReadRecord(cells));
            foreach (string[] cells in Rows(json, "players")) data.Players.Add(ReadPlayer(cells));
            return data;
        }

        private static void WriteAbilities(JsonWriter json, BansAbilities may)
        {
            json.BeginObject().Name("warn").Bool(may.Warn).Name("kick").Bool(may.Kick).Name("mute").Bool(may.Mute).Name("ban").Bool(may.Ban)
                .Name("record").Bool(may.Record).Name("rules").Bool(may.Rules);
            Texts(json.Name("banLengths"), may.BanLengths);
            Texts(json.Name("muteLengths"), may.MuteLengths);
            json.EndObject();
        }

        private static BansAbilities ReadAbilities(Dictionary<string, object> json) => new()
        {
            Warn = Flag(json, "warn"), Kick = Flag(json, "kick"), Mute = Flag(json, "mute"), Ban = Flag(json, "ban"), Record = Flag(json, "record"), Rules = Flag(json, "rules"),
            BanLengths = Texts(json, "banLengths"), MuteLengths = Texts(json, "muteLengths"),
        };

        private static void WriteRules(JsonWriter json, BansRulesData rules)
        {
            json.BeginObject().Name("kickAt").Number(rules.KickAt).Name("banAt").Number(rules.BanAt).Name("ladderBan").String(rules.LadderBan)
                .Name("warnDays").Number(rules.WarningDays).Name("mirror").Bool(rules.Mirror).Name("appeal").String(rules.Appeal).Name("gameList").String(rules.GameList);
            Texts(json.Name("reasons"), rules.Reasons);
            json.EndObject();
        }

        private static BansRulesData ReadRules(Dictionary<string, object> json) => new()
        {
            KickAt = (int)Number(json, "kickAt"), BanAt = (int)Number(json, "banAt"), LadderBan = Str(json, "ladderBan"), WarningDays = (int)Number(json, "warnDays"),
            Mirror = Flag(json, "mirror"), Appeal = Str(json, "appeal"), GameList = Str(json, "gameList"), Reasons = Texts(json, "reasons"),
        };

        private static string[] CellsOf(BanRow r) => new[]
        {
            ((int)r.Kind).ToString(), r.Scope, r.BackendId, r.SteamId, r.Name, r.Reason, r.Details, r.By, r.ByGroup, Long(r.At), Long(r.Length), Long(r.Ended), r.LiftedBy,
            Bit(r.InGameList), r.Number.ToString(CultureInfo.InvariantCulture), Bit(r.MayLift),
        };

        private static BanRow ReadRow(string[] c) => new()
        {
            Kind = (BanRowKind)Int(c, (int)Row.Kind), Scope = At(c, (int)Row.Scope), BackendId = At(c, (int)Row.BackendId), SteamId = At(c, (int)Row.SteamId), Name = At(c, (int)Row.Name),
            Reason = At(c, (int)Row.Reason), Details = At(c, (int)Row.Details), By = At(c, (int)Row.By), ByGroup = At(c, (int)Row.ByGroup), At = LongAt(c, (int)Row.At),
            Length = LongAt(c, (int)Row.Length), Ended = LongAt(c, (int)Row.Ended), LiftedBy = At(c, (int)Row.LiftedBy), InGameList = At(c, (int)Row.InGameList) == "1",
            Number = Int(c, (int)Row.Number), MayLift = At(c, (int)Row.MayLift) == "1",
        };

        private static string[] CellsOf(RecordRow r) => new[] { Long(r.At), r.Actor, r.ActorGroup, r.Action, ((int)r.Category).ToString(), r.BackendId, r.Name, r.Detail };

        private static RecordRow ReadRecord(string[] c) => new()
        {
            At = LongAt(c, (int)Rec.At), Actor = At(c, (int)Rec.Actor), ActorGroup = At(c, (int)Rec.ActorGroup), Action = At(c, (int)Rec.Action),
            Category = (RecordCategory)Int(c, (int)Rec.Category), BackendId = At(c, (int)Rec.BackendId), Name = At(c, (int)Rec.Name), Detail = At(c, (int)Rec.Detail),
        };

        private static string[] CellsOf(FormPlayer p) => new[] { p.PlayerId.ToString(CultureInfo.InvariantCulture), p.BackendId, p.Name, Bit(p.Above) };

        private static FormPlayer ReadPlayer(string[] c) => new()
        {
            PlayerId = int.TryParse(At(c, (int)Who.PlayerId), out int id) ? id : -1, BackendId = At(c, (int)Who.BackendId), Name = At(c, (int)Who.Name), Above = At(c, (int)Who.Above) == "1",
        };

        private static void Cells<T>(JsonWriter json, List<T> rows, Func<T, string[]> cells)
        {
            json.BeginArray();
            foreach (T row in rows) Texts(json, cells(row));
            json.EndArray();
        }

        private static void Texts(JsonWriter json, IEnumerable<string> texts)
        {
            json.BeginArray();
            foreach (string text in texts) json.String(text);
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

        private static int Int(string[] cells, int index) => int.TryParse(At(cells, index), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

        private static long LongAt(string[] cells, int index) => long.TryParse(At(cells, index), NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) ? value : 0;

        private static string Long(long value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Bit(bool value) => value ? "1" : "0";
    }
}
