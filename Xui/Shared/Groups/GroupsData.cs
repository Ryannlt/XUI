using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Groups
{
    // What the one-screen Groups tab draws, sent only to superadmins as the page's data.
    // The groups and members travel as their own cfg text, so the client reads them with the same AccessText the server writes.
    public sealed class GroupsData
    {
        public const string Layout = "groups";

        public string GroupsCfg { get; set; } = string.Empty;

        public string MembersCfg { get; set; } = string.Empty;

        // AGS ids of members on the server now.
        public List<string> Online { get; set; } = new();

        // Names of the superadmins on the server now.
        public List<string> Superadmins { get; set; } = new();

        // Names of the players on the server now who logged in with rc but aren't on the admin list.
        public List<string> Admins { get; set; } = new();

        public string AdminsFile { get; set; } = string.Empty;

        public List<GrantCategory> Catalog { get; set; } = new();
    }

    // One pill: a catalog category, or a module, with the commands a group may be given.
    public sealed class GrantCategory
    {
        public string Name { get; set; } = string.Empty;

        // core for vanilla commands, else the module's key; the pill's own tick grants <key>.@<Name> or <key>.*.
        public string Key { get; set; } = string.Empty;

        public List<GrantCommand> Commands { get; set; } = new();

        public string WholeGrant => Key == "core" ? $"core.@{Name}" : $"{Key}.*";
    }

    public sealed class GrantCommand
    {
        public string Label { get; set; } = string.Empty;

        public string Access { get; set; } = string.Empty;

        // The Commands page entry it comes from, whose options give the restrictable values' ranges and choices.
        public string Entry { get; set; } = string.Empty;

        public bool Targets { get; set; }

        // Option names a restriction can narrow.
        public List<string> Slots { get; set; } = new();
    }

    public static class GroupsCodec
    {
        public static string Write(GroupsData data)
        {
            var json = new JsonWriter().BeginObject();
            json.Name("groups").String(data.GroupsCfg).Name("members").String(data.MembersCfg).Name("adminsFile").String(data.AdminsFile);
            WriteStrings(json.Name("online"), data.Online);
            WriteStrings(json.Name("superadmins"), data.Superadmins);
            WriteStrings(json.Name("admins"), data.Admins);
            json.Name("catalog").BeginArray();
            foreach (GrantCategory category in data.Catalog) WriteCategory(json, category);
            return json.EndArray().EndObject().ToString();
        }

        public static GroupsData Read(string text)
        {
            if (!JsonReader.TryParse(text, out object tree) || !(tree is Dictionary<string, object> json)) return new GroupsData();

            var data = new GroupsData { GroupsCfg = Str(json, "groups"), MembersCfg = Str(json, "members"), AdminsFile = Str(json, "adminsFile") };
            data.Online = Strings(json, "online");
            data.Superadmins = Strings(json, "superadmins");
            data.Admins = Strings(json, "admins");
            foreach (Dictionary<string, object> category in Objects(json, "catalog")) data.Catalog.Add(ReadCategory(category));
            return data;
        }

        private static void WriteCategory(JsonWriter json, GrantCategory category)
        {
            json.BeginObject().Name("name").String(category.Name).Name("key").String(category.Key).Name("commands").BeginArray();
            foreach (GrantCommand command in category.Commands)
            {
                json.BeginObject().Name("label").String(command.Label).Name("access").String(command.Access).Name("entry").String(command.Entry).Name("targets").Bool(command.Targets);
                WriteStrings(json.Name("slots"), command.Slots);
                json.EndObject();
            }
            json.EndArray().EndObject();
        }

        private static GrantCategory ReadCategory(Dictionary<string, object> json)
        {
            var category = new GrantCategory { Name = Str(json, "name"), Key = Str(json, "key") };
            foreach (Dictionary<string, object> command in Objects(json, "commands"))
            {
                category.Commands.Add(new GrantCommand
                {
                    Label = Str(command, "label"), Access = Str(command, "access"), Entry = Str(command, "entry"),
                    Targets = command.TryGetValue("targets", out object targets) && targets is true, Slots = Strings(command, "slots"),
                });
            }
            return category;
        }

        private static void WriteStrings(JsonWriter json, List<string> values)
        {
            json.BeginArray();
            foreach (string value in values) json.String(value);
            json.EndArray();
        }

        private static List<Dictionary<string, object>> Objects(Dictionary<string, object> json, string name)
        {
            var result = new List<Dictionary<string, object>>();
            if (!json.TryGetValue(name, out object value) || !(value is List<object> items)) return result;

            foreach (object item in items)
            {
                if (item is Dictionary<string, object> child) result.Add(child);
            }
            return result;
        }

        private static List<string> Strings(Dictionary<string, object> json, string name)
        {
            var result = new List<string>();
            if (!json.TryGetValue(name, out object value) || !(value is List<object> items)) return result;

            foreach (object item in items)
            {
                if (item is string text) result.Add(text);
            }
            return result;
        }

        private static string Str(Dictionary<string, object> json, string name) =>
            json.TryGetValue(name, out object value) && value is string text ? text : string.Empty;
    }
}
