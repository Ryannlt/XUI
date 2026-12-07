using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Settings
{
    // The Settings tab's page data (mockup Mockups\XUI\settings.html), built per viewer.
    // Labels, ranges and help are in the catalog both sides compile, so only this map's values travel.
    public sealed class SettingsData
    {
        public const string Layout = "settings";

        // The categories this viewer may change, in catalog order.
        public List<string> Categories { get; set; } = new();

        // Values as get read them, the per-side ones under 'name side'.
        public Dictionary<string, string> Live { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // What this rotation's config set.
        public Dictionary<string, string> Config { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // How long each change XUI made this map lasts.
        public Dictionary<string, SettingKeep> Scopes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // False until every value has been read once after the map loaded.
        public bool IsRead { get; set; }
    }

    public static class SettingsCodec
    {
        public static string Write(SettingsData data)
        {
            var json = new JsonWriter().BeginObject().Name("read").Bool(data.IsRead).Name("categories").BeginArray();
            foreach (string category in data.Categories) json.String(category);
            json.EndArray();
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

            data.IsRead = json.TryGetValue("read", out object read) && read is true;
            if (json.TryGetValue("categories", out object categories) && categories is List<object> names) data.Categories = names.ConvertAll(n => n as string ?? string.Empty);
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
            if (!json.TryGetValue(name, out object child) || child is not Dictionary<string, object> map) return;

            foreach (KeyValuePair<string, object> value in map) values[value.Key] = value.Value as string ?? string.Empty;
        }
    }
}
