using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;
using static Xui.Shared.Panel.PageJson;

namespace Xui.Features.Settings
{
    // Labels, ranges and help are in the catalog both sides compile, so only this map's values travel.
    public sealed class SettingsData
    {
        public const string Layout = "settings";

        public List<string> Categories { get; set; } = new();

        // Values as get read them, the per-side ones under 'name side'.
        public Dictionary<string, string> Live { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, string> Config { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, SettingKeep> Scopes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // False until every value has been read once after the map loaded.
        public bool IsRead { get; set; }
    }

    public static class SettingsCodec
    {
        public static string Write(SettingsData data)
        {
            var json = new JsonWriter().BeginObject().Name("read").Bool(data.IsRead);
            Texts(json.Name("categories"), data.Categories);
            Map(json.Name("live"), data.Live);
            Map(json.Name("config"), data.Config);
            json.Name("scopes").BeginObject();
            foreach (KeyValuePair<string, SettingKeep> scope in data.Scopes) json.Name(scope.Key).String(scope.Value == SettingKeep.Keep ? SetLine.KeepWord : SetLine.RotationWord);
            return json.EndObject().EndObject().ToString();
        }

        public static SettingsData Read(string text)
        {
            var data = new SettingsData();
            if (!JsonReader.TryParse(text, out object tree) || tree is not Dictionary<string, object> json) return data;

            data.IsRead = Flag(json, "read");
            data.Categories = Texts(json, "categories");
            Fill(data.Live, json, "live");
            Fill(data.Config, json, "config");
            var scopes = new Dictionary<string, string>();
            Fill(scopes, json, "scopes");
            foreach (KeyValuePair<string, string> scope in scopes) data.Scopes[scope.Key] = scope.Value == SetLine.KeepWord ? SettingKeep.Keep : SettingKeep.Rotation;
            return data;
        }

        private static void Map(JsonWriter json, Dictionary<string, string> values)
        {
            json.BeginObject();
            foreach (KeyValuePair<string, string> value in values) json.Name(value.Key).String(value.Value);
            json.EndObject();
        }

        private static void Fill(Dictionary<string, string> values, Dictionary<string, object> json, string name)
        {
            foreach (KeyValuePair<string, object> value in Child(json, name)) values[value.Key] = value.Value as string ?? string.Empty;
        }
    }
}
