using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel
{
    // What the codecs of XUI's own tabs share: reading a page's data tree without trusting it, and rows sent as arrays of texts to stay short.
    public static class PageJson
    {
        public static void Cells<T>(JsonWriter json, List<T> rows, Func<T, string[]> cells)
        {
            json.BeginArray();
            foreach (T row in rows) Texts(json, cells(row));
            json.EndArray();
        }

        public static void Texts(JsonWriter json, IEnumerable<string> texts)
        {
            json.BeginArray();
            foreach (string text in texts) json.String(text);
            json.EndArray();
        }

        public static List<object> Items(Dictionary<string, object> json, string name) =>
            json.TryGetValue(name, out object value) && value is List<object> items ? items : new List<object>();

        public static List<string[]> Rows(Dictionary<string, object> json, string name)
        {
            var rows = new List<string[]>();
            foreach (object item in Items(json, name))
            {
                if (item is List<object> cells) rows.Add(cells.ConvertAll(cell => cell as string ?? string.Empty).ToArray());
            }
            return rows;
        }

        public static List<string> Texts(Dictionary<string, object> json, string name) => Items(json, name).ConvertAll(item => item as string ?? string.Empty);

        public static List<Dictionary<string, object>> Objects(Dictionary<string, object> json, string name)
        {
            var objects = new List<Dictionary<string, object>>();
            foreach (object item in Items(json, name))
            {
                if (item is Dictionary<string, object> child) objects.Add(child);
            }
            return objects;
        }

        public static Dictionary<string, object> Child(Dictionary<string, object> json, string name) =>
            json.TryGetValue(name, out object value) && value is Dictionary<string, object> child ? child : new Dictionary<string, object>();

        public static string Str(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is string text ? text : string.Empty;

        public static bool Flag(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is true;

        public static double Number(Dictionary<string, object> json, string name) => json.TryGetValue(name, out object value) && value is double number ? number : 0;

        // A row from another version may be shorter than this one expects.
        public static string At(string[] cells, int index) => index < cells.Length ? cells[index] : string.Empty;

        public static int ToInt(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

        public static long ToLong(string text) => long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) ? value : 0;

        public static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

        public static string Long(long value) => value.ToString(CultureInfo.InvariantCulture);

        public static string Bit(bool value) => value ? "1" : "0";
    }
}
