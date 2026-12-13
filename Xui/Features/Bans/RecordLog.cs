using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xui.Features.Bans
{
    public enum RecordCategory
    {
        Discipline,
        Life,
        Teleport,
        Chat,
        Other,
    }

    public sealed class RecordEntry
    {
        public DateTime At { get; set; }

        public string Actor { get; set; } = string.Empty;

        // superadmin, rcadmin, a group, or server when the game or a mod acted on its own.
        public string ActorGroup { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public RecordCategory Category { get; set; }

        public string TargetId { get; set; } = string.Empty;

        public string TargetName { get; set; } = string.Empty;

        // 0 for console players, and for lines from before the record kept it.
        public ulong TargetSteamId { get; set; }

        public string Detail { get; set; } = string.Empty;

        public static RecordEntry Of(string action, RecordCategory category, SanctionTarget target) =>
            new() { Action = action, Category = category, TargetId = target.BackendId, TargetName = target.Name, TargetSteamId = target.SteamId };

        public RecordEntry WithDetail(string detail)
        {
            Detail = detail ?? string.Empty;
            return this;
        }
    }

    // Newest last, kept KeepDays and at most MaxEntries so the file stays small.
    public sealed class RecordLog
    {
        public const string FileName = "record.cfg";
        public const int KeepDays = 90;
        public const int MaxEntries = 5000;
        private const string Separator = " | ";
        private const string Header = "# What admins did to players, newest last, kept 90 days. XUI rewrites this file.\n# when (UTC) | admin | admin group | action | category | AGS id | name | detail | Steam id\n";

        private enum Field
        {
            At, Actor, ActorGroup, Action, Category, TargetId, TargetName, Detail, TargetSteamId, Count,
        }

        public List<RecordEntry> Entries { get; } = new();

        public void Add(RecordEntry entry)
        {
            Entries.Add(entry);
            if (Entries.Count > MaxEntries) Entries.RemoveRange(0, Entries.Count - MaxEntries);
        }

        public List<RecordEntry> Of(string backendId) => Entries.FindAll(e => string.Equals(e.TargetId, backendId, StringComparison.OrdinalIgnoreCase));

        public bool Prune(DateTime now) => Entries.RemoveAll(e => now - e.At > TimeSpan.FromDays(KeepDays)) > 0;

        public static RecordLog Read(string text)
        {
            var log = new RecordLog();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0 && line[0] != '#' && TryRead(line, out RecordEntry entry)) log.Add(entry);
            }
            return log;
        }

        public string Write()
        {
            var text = new StringBuilder(Header);
            foreach (RecordEntry e in Entries)
            {
                var fields = new[] { BanText.Stored(e.At), BanText.Clean(e.Actor), BanText.Clean(e.ActorGroup), BanText.Clean(e.Action), e.Category.ToString(), e.TargetId, BanText.Clean(e.TargetName), BanText.Clean(e.Detail), e.TargetSteamId.ToString(CultureInfo.InvariantCulture) };
                text.Append(string.Join(Separator, fields)).Append('\n');
            }
            return text.ToString();
        }

        private static bool TryRead(string line, out RecordEntry entry)
        {
            entry = null;
            string[] fields = line.Split('|');
            if (fields.Length < (int)Field.Detail || !BanText.TryTime(fields[(int)Field.At].Trim(), out DateTime at)) return false;

            entry = new RecordEntry
            {
                At = at, Actor = Get(fields, Field.Actor), ActorGroup = Get(fields, Field.ActorGroup), Action = Get(fields, Field.Action),
                Category = Enum.TryParse(Get(fields, Field.Category), out RecordCategory category) ? category : RecordCategory.Other,
                TargetId = Get(fields, Field.TargetId), TargetName = Get(fields, Field.TargetName), Detail = Get(fields, Field.Detail),
                TargetSteamId = ulong.TryParse(Get(fields, Field.TargetSteamId), out ulong steam) ? steam : 0,
            };
            return true;
        }

        private static string Get(string[] fields, Field field) => (int)field < fields.Length ? fields[(int)field].Trim() : string.Empty;
    }
}
