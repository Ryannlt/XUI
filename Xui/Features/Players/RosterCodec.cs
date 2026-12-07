using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Players
{
    // RosterData as the page's data text: short keys, since a full server sends 150 rows.
    public static class RosterCodec
    {
        public static string Write(RosterData data)
        {
            var json = new JsonWriter().BeginObject().Name("actions").BeginArray();
            foreach (RosterAction action in data.Actions) WriteAction(json, action);
            json.EndArray().Name("players").BeginArray();
            foreach (RosterPlayer player in data.Players) WritePlayer(json, player);
            return json.EndArray().EndObject().ToString();
        }

        public static RosterData Read(string text)
        {
            var data = new RosterData();
            if (!JsonReader.TryParse(text, out object tree) || tree is not Dictionary<string, object> json) return data;

            foreach (Dictionary<string, object> action in Objects(json, "actions")) data.Actions.Add(ReadAction(action));
            foreach (Dictionary<string, object> player in Objects(json, "players")) data.Players.Add(ReadPlayer(player));
            return data;
        }

        private static void WriteAction(JsonWriter json, RosterAction action) =>
            json.BeginObject().Name("label").String(action.Label).Name("category").String(action.Category).Name("template").String(action.Template).Name("help").String(action.Help)
                .Name("confirm").Bool(action.Confirm).Name("quick").Bool(action.Quick).Name("form").String(action.Form).EndObject();

        private static void WritePlayer(JsonWriter json, RosterPlayer player)
        {
            json.BeginObject().Name("id").Number(player.PlayerId).Name("name").String(player.Name).Name("tag").String(player.RegimentTag)
                .Name("bot").Bool(player.IsBot).Name("alive").Bool(player.IsAlive).Name("side").Number((int)player.Side).Name("plat").String(player.Platform);
            if (player.Spawn != null) json.Name("faction").Number((int)player.Spawn.Faction).Name("class").Number((int)player.Spawn.PlayerClass);
            json.Name("allowed").BeginArray();
            foreach (int index in player.Allowed) json.Number(index);
            json.EndArray().EndObject();
        }

        private static RosterAction ReadAction(Dictionary<string, object> json) => new()
        {
            Label = Str(json, "label"), Category = Str(json, "category"), Template = Str(json, "template"), Help = Str(json, "help"), Confirm = Flag(json, "confirm"), Quick = Flag(json, "quick"), Form = Str(json, "form"),
        };

        private static RosterPlayer ReadPlayer(Dictionary<string, object> json)
        {
            var player = new RosterPlayer
            {
                PlayerId = Int(json, "id"), Name = Str(json, "name"), RegimentTag = Str(json, "tag"), IsBot = Flag(json, "bot"), IsAlive = Flag(json, "alive"),
                Side = (PlayerSide)Int(json, "side"), Platform = Str(json, "plat"), Allowed = Indexes(json, "allowed"),
            };
            if (json.ContainsKey("class")) player.Spawn = new SpawnState { Faction = (FactionCountry)Int(json, "faction"), PlayerClass = (PlayerClass)Int(json, "class") };
            return player;
        }

        private static List<int> Indexes(Dictionary<string, object> json, string name)
        {
            var result = new List<int>();
            if (!json.TryGetValue(name, out object value) || value is not List<object> items) return result;

            foreach (object item in items)
            {
                if (item is double number) result.Add((int)number);
            }
            return result;
        }

        private static List<Dictionary<string, object>> Objects(Dictionary<string, object> json, string name)
        {
            var result = new List<Dictionary<string, object>>();
            if (!json.TryGetValue(name, out object value) || value is not List<object> items) return result;

            foreach (object item in items)
            {
                if (item is Dictionary<string, object> child) result.Add(child);
            }
            return result;
        }

        private static string Str(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is string text ? text : string.Empty;

        private static bool Flag(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is true;

        private static int Int(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is double number ? (int)number : 0;
    }
}
