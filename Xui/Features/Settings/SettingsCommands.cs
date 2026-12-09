using System;
using System.Collections.Generic;
using Xui.Shared.Commands;

namespace Xui.Features.Settings
{
    // rc admin set, behind the Settings tab's Apply: checks every change first, then sets them all, so a refused one changes nothing.
    // The checks are XUI's own grants, so the game's set runs mod-driven, and one adminLog line credits the player in the admin feed and file.
    public sealed class SettingsCommands
    {
        private const string SetCommand = "set ";
        private const string AdminLog = "serverAdmin adminLog ";

        private readonly SettingsParts _parts;

        public SettingsCommands(SettingsParts parts)
        {
            _parts = parts;
        }

        // Raised after a change ran, so the tab can be sent again.
        public event Action Applied;

        public WordReply Set(int actorId, string[] words)
        {
            if (!SetLine.TryParse(words, out SetRequest request, out string error)) return WordReply.Refused(error);

            var changes = new List<(SettingSpec Setting, string Value)>();
            foreach (KeyValuePair<string, string> pair in request.Pairs)
            {
                SettingSpec setting = _parts.Index.Find(pair.Key);
                CheckedValue value = Check(actorId, setting, pair);
                if (!value.IsValid) return WordReply.Refused(value.Error);

                changes.Add((setting, value.Value));
            }
            return Run(actorId, request.Keep, changes);
        }

        private CheckedValue Check(int actorId, SettingSpec setting, KeyValuePair<string, string> pair)
        {
            if (setting == null) return new CheckedValue(string.Empty, $"{pair.Key} isn't a setting the Settings tab offers.");
            if (!_parts.Access.MayChange(actorId, setting)) return new CheckedValue(string.Empty, $"Your group can't change {setting.Category} settings.");

            CheckedValue value = SettingValues.Check(setting, pair.Value);
            return value.IsValid ? value : new CheckedValue(string.Empty, $"{setting.Label}: {value.Error}");
        }

        private WordReply Run(int actorId, SettingKeep keep, List<(SettingSpec Setting, string Value)> changes)
        {
            var done = new List<string>();
            var failed = new List<string>();
            foreach ((SettingSpec setting, string value) in changes)
            {
                if (RunOne(setting, value, keep)) done.Add($"{setting.Name} {value}");
                else failed.Add(setting.Label);
            }
            if (done.Count > 0)
            {
                Audit(actorId, keep, done);
                Applied?.Invoke();
            }
            string reply = Reply(keep, done.Count, failed);
            return done.Count > 0 ? WordReply.Done(reply) : WordReply.Refused(reply);
        }

        // ExecuteForCurrentRound is the only way to scope a set to one rotation, and it skips the server's admin-console-disallowed gate.
        // Ryan kept it for every rank allowed the category (2026-12-03): XUI's own grants are the check here.
        private bool RunOne(SettingSpec setting, string value, SettingKeep keep)
        {
            string command = SetCommand + setting.Name + " " + value;
            bool ran = keep == SettingKeep.Rotation ? _parts.Console.ExecuteForCurrentRound(command) : _parts.Console.Execute(command);
            if (ran) _parts.State.Applied(setting, value, keep);
            return ran;
        }

        private void Audit(int actorId, SettingKeep keep, List<string> done)
        {
            string who = _parts.Players.Find(actorId)?.Name ?? $"player {actorId}";
            string line = $"XUI: {who} set {string.Join(", ", done)} ({Lasts(keep)})";
            _parts.Console.Execute(AdminLog + line.Replace(';', ','));
            _parts.Log.Info(line);
        }

        private static string Reply(SettingKeep keep, int done, List<string> failed)
        {
            string set = done == 0 ? string.Empty : $"Set {done} setting{(done == 1 ? string.Empty : "s")} {Lasts(keep)}.";
            string refused = failed.Count == 0 ? string.Empty : $" The game refused {string.Join(", ", failed)}.";
            return (set + refused).Trim();
        }

        private static string Lasts(SettingKeep keep) => keep == SettingKeep.Keep ? "until a restart" : "for this rotation";
    }
}
