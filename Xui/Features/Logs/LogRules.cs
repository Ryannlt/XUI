using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xui.Features.Logs
{
    // The Logs tab's Setup, kept as logs.cfg lines (rule <name> <value>) and changed with rc admin logs set <name> <value>.
    public sealed class LogRules
    {
        public const string FileName = "logs.cfg";
        public const string RoundsKept = "rounds";
        public const string DamageMinutes = "damage";
        public const string MeleeWindow = "meleewindow";
        public const string MeleeChain = "meleechain";
        public const string Multicharge = "multicharge";
        public const string Riders = "riders";
        public const string Compass = "compass";
        public const string WritePrefix = "write";
        public const string FilePrefix = "file";
        public const string HostConfig = "hostconfig";
        public const string KeepDays = "keepdays";
        private const string RuleWord = "rule ";
        private const string Header = "# The Logs tab's Setup. XUI rewrites this file; rc admin logs set <name> <value> changes a line.\n";

        // Each number's range and default, as Setup offers them; the defaults are AdminHelper's (melee window, chain, riders, compass) or Ryan's (ten rounds, an hour of damage, 2026-12-02).
        // Day files are kept 30 days, and 0 keeps them all.
        private static readonly Dictionary<string, (int Min, int Max)> Ranges = new(StringComparer.OrdinalIgnoreCase)
        {
            { RoundsKept, (1, 30) }, { DamageMinutes, (1, 120) }, { MeleeWindow, (1, 15) }, { MeleeChain, (1, 20) }, { Riders, (2, 8) }, { Compass, (5, 100) }, { KeepDays, (0, 365) },
        };

        private readonly Dictionary<string, int> _numbers = new(StringComparer.OrdinalIgnoreCase)
        {
            { RoundsKept, 10 }, { DamageMinutes, 60 }, { MeleeWindow, 4 }, { MeleeChain, 5 }, { Riders, 3 }, { Compass, 20 }, { KeepDays, 30 },
        };

        private readonly Dictionary<string, bool> _switches = new(StringComparer.OrdinalIgnoreCase)
        {
            { Multicharge, true },
        };

        private readonly Dictionary<LogKind, bool> _writes = new()
        {
            { LogKind.Kill, true }, { LogKind.Hurt, false }, { LogKind.Chat, true }, { LogKind.Join, true }, { LogKind.Leave, true }, { LogKind.Admin, true }, { LogKind.Round, true },
        };

        private readonly Dictionary<GameLog, string> _files = new();

        // The server config's name as a host names its log files after it (output_<name>.txt), so XUI can find them.
        public string Host { get; private set; } = string.Empty;

        public int Number(string name) => _numbers.TryGetValue(name, out int value) ? value : 0;

        public bool Switch(string name) => _switches.TryGetValue(name, out bool value) && value;

        public string FileOf(GameLog log) => _files.TryGetValue(log, out string path) ? path : string.Empty;

        // Chat and admin use go to XUI's day file only while the game doesn't write its own file for them, so nothing is kept twice.
        public bool Writes(LogKind kind)
        {
            if (!_writes.TryGetValue(kind, out bool on) || !on) return false;
            if (kind == LogKind.Chat) return FileOf(GameLog.Chat).Length == 0;

            return kind != LogKind.Admin || FileOf(GameLog.Admin).Length == 0;
        }

        // What only XUI knows is kept in its day file whatever files the game writes.
        public bool Writes(LogRow row) => Writes(row.Kind) || (row.IsOursAlone && WriteSwitch(row.Kind));

        public bool WriteSwitch(LogKind kind) => _writes.TryGetValue(kind, out bool on) && on;

        // A list, not yield: uMod's code scan refuses an iterator method (holdfast-mod-code-security).
        public static List<string> Names()
        {
            var names = new List<string>(Ranges.Keys) { Multicharge, HostConfig };
            foreach (LogKind kind in WrittenKinds) names.Add(WritePrefix + kind.ToString().ToLowerInvariant());
            foreach (GameLog log in (GameLog[])Enum.GetValues(typeof(GameLog))) names.Add(FilePrefix + log.ToString().ToLowerInvariant());
            return names;
        }

        // Join and Leave share one switch in Setup, so Leave follows Join.
        public static readonly LogKind[] WrittenKinds = { LogKind.Kill, LogKind.Hurt, LogKind.Chat, LogKind.Join, LogKind.Admin, LogKind.Round };

        // Sets one rule by name; the error says what was wrong.
        public bool TrySet(string name, string value, out string error)
        {
            error = string.Empty;
            value = (value ?? string.Empty).Trim();
            if (Ranges.ContainsKey(name)) return TrySetNumber(name, value, out error);
            if (_switches.ContainsKey(name)) return TrySetSwitch(value, on => _switches[name] = on, out error);
            if (string.Equals(name, HostConfig, StringComparison.OrdinalIgnoreCase))
            {
                Host = value;
                return true;
            }
            if (TryKindOf(name, out LogKind kind)) return TrySetSwitch(value, on => SetWrite(kind, on), out error);
            if (TryLogOf(name, out GameLog log))
            {
                _files[log] = value.Replace('\\', '/');
                return true;
            }
            error = $"No rule {name}. Rules: {string.Join(", ", Names())}.";
            return false;
        }

        public string Write()
        {
            var text = new StringBuilder(Header);
            foreach (KeyValuePair<string, int> pair in _numbers) Line(text, pair.Key, pair.Value.ToString(CultureInfo.InvariantCulture));
            foreach (KeyValuePair<string, bool> pair in _switches) Line(text, pair.Key, OnOff(pair.Value));
            foreach (LogKind kind in WrittenKinds) Line(text, WritePrefix + kind.ToString().ToLowerInvariant(), OnOff(_writes[kind]));
            foreach (KeyValuePair<GameLog, string> pair in _files) Line(text, FilePrefix + pair.Key.ToString().ToLowerInvariant(), pair.Value);
            if (Host.Length > 0) Line(text, HostConfig, Host);
            return text.ToString();
        }

        public static LogRules Read(string text, List<string> problems)
        {
            var rules = new LogRules();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                if (!line.StartsWith(RuleWord, StringComparison.OrdinalIgnoreCase)) continue;

                string rest = line.Substring(RuleWord.Length).Trim();
                int space = rest.IndexOf(' ');
                string name = space < 0 ? rest : rest.Substring(0, space);
                if (!rules.TrySet(name, space < 0 ? string.Empty : rest.Substring(space + 1), out string error)) problems.Add($"{FileName}: {error}");
            }
            return rules;
        }

        private bool TrySetNumber(string name, string value, out string error)
        {
            error = string.Empty;
            (int Min, int Max) range = Ranges[name];
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) && number >= range.Min && number <= range.Max)
            {
                _numbers[name] = number;
                return true;
            }
            error = $"{name} takes a whole number from {range.Min} to {range.Max}.";
            return false;
        }

        private static bool TrySetSwitch(string value, Action<bool> set, out string error)
        {
            error = string.Empty;
            bool on = value.Equals("on", StringComparison.OrdinalIgnoreCase) || value.Equals("true", StringComparison.OrdinalIgnoreCase);
            if (on || value.Equals("off", StringComparison.OrdinalIgnoreCase) || value.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                set(on);
                return true;
            }
            error = "Takes on or off.";
            return false;
        }

        private void SetWrite(LogKind kind, bool on)
        {
            _writes[kind] = on;
            if (kind == LogKind.Join) _writes[LogKind.Leave] = on;
        }

        private static bool TryKindOf(string name, out LogKind kind)
        {
            kind = default;
            string rest = name.StartsWith(WritePrefix, StringComparison.OrdinalIgnoreCase) ? name.Substring(WritePrefix.Length) : string.Empty;
            return rest.Length > 0 && !int.TryParse(rest, out _) && Enum.TryParse(rest, true, out kind) && Array.IndexOf(WrittenKinds, kind) >= 0;
        }

        private static bool TryLogOf(string name, out GameLog log)
        {
            log = default;
            string rest = name.StartsWith(FilePrefix, StringComparison.OrdinalIgnoreCase) ? name.Substring(FilePrefix.Length) : string.Empty;
            return rest.Length > 0 && !int.TryParse(rest, out _) && Enum.TryParse(rest, true, out log);
        }

        private static void Line(StringBuilder text, string name, string value) => text.Append(RuleWord).Append(name).Append(' ').Append(value).Append('\n');

        private static string OnOff(bool on) => on ? "on" : "off";
    }

    // The game's own log files, each written only when the server's launch line names its path.
    public enum GameLog
    {
        Output,
        Chat,
        Admin,
        Players,
        Scoreboard,
    }
}
