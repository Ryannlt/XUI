using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Maps
{
    // The maps, their modes and each mode's factions are in data both sides compile, so only the config's rotations and the live state travel.
    public sealed class MapsData
    {
        public const string Layout = "maps";

        public ConfigStatus Status { get; set; }

        public string FileName { get; set; } = string.Empty;

        public List<MapRotation> Rotations { get; set; } = new();

        public List<string> MissingImports { get; set; } = new();

        public bool HasMapVoting { get; set; }

        public bool IsFrontlines { get; set; }

        public string LoadedMap { get; set; } = string.Empty;

        public int Current { get; set; }

        public int Next { get; set; }

        public QueuedRotation Queued { get; set; } = new();

        public MapsAbilities May { get; set; } = new();
    }

    // Rotations travel as arrays of texts in a fixed order, so twenty of them stay far below the message cap.
    public static class MapsCodec
    {
        private enum Rot
        {
            Map, Title, Mode, Attacking, Defending, Minutes, Weather, GameType, Mods,
        }

        private enum Queue
        {
            Number, Attacking, Defending,
        }

        private enum May
        {
            Go, Load, Queue,
        }

        private const char ModSeparator = ',';

        public static string Write(MapsData data)
        {
            var json = new JsonWriter().BeginObject().Name("status").Number((int)data.Status).Name("file").String(data.FileName).Name("voting").Bool(data.HasMapVoting)
                .Name("frontlines").Bool(data.IsFrontlines).Name("loaded").String(data.LoadedMap).Name("current").Number(data.Current).Name("next").Number(data.Next);
            json.Name("queued").BeginArray().String(Int(data.Queued.Number)).String(data.Queued.Attacking).String(data.Queued.Defending).EndArray();
            json.Name("may").BeginArray().Bool(data.May.Go).Bool(data.May.Load).Bool(data.May.Queue).EndArray();
            json.Name("missing").BeginArray();
            foreach (string name in data.MissingImports) json.String(name);
            json.EndArray().Name("rotations").BeginArray();
            foreach (MapRotation r in data.Rotations) Texts(json, r.Map, r.Title, r.Mode, r.Attacking, r.Defending, r.RoundMinutes, r.Weather, r.GameType, string.Join(ModSeparator.ToString(), r.Mods));
            return json.EndArray().EndObject().ToString();
        }

        public static MapsData Read(string text)
        {
            var data = new MapsData();
            if (!JsonReader.TryParse(text, out object tree) || tree is not Dictionary<string, object> json) return data;

            data.Status = (ConfigStatus)(int)Number(json, "status");
            data.FileName = Str(json, "file");
            data.HasMapVoting = json.TryGetValue("voting", out object voting) && voting is true;
            data.IsFrontlines = json.TryGetValue("frontlines", out object frontlines) && frontlines is true;
            data.LoadedMap = Str(json, "loaded");
            data.Current = (int)Number(json, "current");
            data.Next = (int)Number(json, "next");
            data.Queued = ReadQueued(List(json, "queued"));
            data.May = ReadMay(List(json, "may"));
            data.MissingImports = List(json, "missing").ConvertAll(n => n as string ?? string.Empty);
            foreach (object row in List(json, "rotations")) data.Rotations.Add(ReadRotation(row as List<object> ?? new List<object>(), data.Rotations.Count + 1));
            return data;
        }

        private static MapRotation ReadRotation(List<object> cells, int number)
        {
            string At(Rot cell) => (int)cell < cells.Count ? cells[(int)cell] as string ?? string.Empty : string.Empty;

            var rotation = new MapRotation
            {
                Number = number, Map = At(Rot.Map), Title = At(Rot.Title), Mode = At(Rot.Mode), Attacking = At(Rot.Attacking), Defending = At(Rot.Defending),
                RoundMinutes = At(Rot.Minutes), Weather = At(Rot.Weather), GameType = At(Rot.GameType),
            };
            foreach (string mod in At(Rot.Mods).Split(ModSeparator))
            {
                if (mod.Length > 0) rotation.Mods.Add(mod);
            }
            return rotation;
        }

        private static QueuedRotation ReadQueued(List<object> cells)
        {
            string At(Queue cell) => (int)cell < cells.Count ? cells[(int)cell] as string ?? string.Empty : string.Empty;

            int number = int.TryParse(At(Queue.Number), NumberStyles.Integer, CultureInfo.InvariantCulture, out int read) ? read : 0;
            return new QueuedRotation { Number = number, Attacking = At(Queue.Attacking), Defending = At(Queue.Defending) };
        }

        private static MapsAbilities ReadMay(List<object> flags)
        {
            bool At(May flag) => (int)flag < flags.Count && flags[(int)flag] is true;

            return new MapsAbilities { Go = At(May.Go), Load = At(May.Load), Queue = At(May.Queue) };
        }

        private static void Texts(JsonWriter json, params string[] texts)
        {
            json.BeginArray();
            foreach (string text in texts) json.String(text ?? string.Empty);
            json.EndArray();
        }

        private static List<object> List(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is List<object> items ? items : new List<object>();

        private static string Str(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is string text ? text : string.Empty;

        private static double Number(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is double number ? number : 0;

        private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
