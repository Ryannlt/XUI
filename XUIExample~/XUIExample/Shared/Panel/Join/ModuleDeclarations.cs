using System;
using System.Collections.Generic;
using System.Linq;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // Everything the mod declared, and the one door to it: a line that names nothing declared, or comes from a player who may not run it, never reaches your code.
    public sealed class ModuleDeclarations
    {
        // The word in front of a setting's name, and the grant that covers all of them.
        public const string SetWord = "set";
        private const string Done = "Done.";
        private const char Separator = ';';

        // A run reads "<key> <command> <values>", a setting "<name> <value>" and a config line "<prefix>:<setting>:<value>"; the last part keeps what it holds whole.
        private const int RunParts = 3;
        private const int SetParts = 2;
        private const int ConfigParts = 3;
        private const int ValuesPart = 2;

        private readonly ModuleInfo _info;
        private readonly Func<int, PlayerRights> _rightsOf;
        private readonly Func<int, bool> _isHere;
        private readonly Action<string> _log;
        private readonly List<ModuleCommand> _commands = new();
        private readonly List<ModuleSetting> _settings = new();

        public ModuleDeclarations(ModuleInfo info, (Func<int, PlayerRights> RightsOf, Func<int, bool> IsHere) players, Action<string> log)
        {
            _info = info;
            _rightsOf = players.RightsOf;
            _isHere = players.IsHere;
            _log = log;
        }

        // Who may change the settings.
        public ModuleAccess SettingsAccess { get; private set; } = ModuleAccess.Granted;

        public void OpenSettingsTo(ModuleAccess access)
        {
            if (access == ModuleAccess.Everyone) throw new InvalidOperationException("A setting changes the server for everyone, so not every player may have them.");

            SettingsAccess = access;
        }

        public ModuleCommand Add(ModuleCommand command)
        {
            if (Is(command.Name, SetWord)) throw new InvalidOperationException($"'{SetWord}' can't be a command's name. It is the word that changes your settings.");
            if (_commands.Exists(c => Is(c.Name, command.Name))) throw new InvalidOperationException($"{command.Name} is already a command of this mod.");

            _commands.Add(command);
            return command;
        }

        public ModuleSetting Add(ModuleSetting setting)
        {
            if (_settings.Exists(s => Is(s.Name, setting.Name))) throw new InvalidOperationException($"{setting.Name} is already a setting of this mod.");

            _settings.Add(setting);
            return setting;
        }

        public bool IsMine(string line) => line.Trim().StartsWith(_info.Key + " ", StringComparison.OrdinalIgnoreCase);

        // A staged Apply sends several lines joined with ";", each starting with the mod's key, so a ";" inside a text stays in the text.
        public static List<string> Lines(string key, string text)
        {
            var lines = new List<string>();
            foreach (string part in text.Split(Separator))
            {
                if (lines.Count == 0 || part.TrimStart().StartsWith(key + " ", StringComparison.OrdinalIgnoreCase)) lines.Add(part.Trim());
                else lines[lines.Count - 1] += Separator + part;
            }
            return lines;
        }

        // asked is true for a typed rc, where a setting without a value asks what it is; from the panel it is a switch turned off.
        public bool Run(int playerId, string line, bool asked, out string answer)
        {
            string[] words = line.Trim().Split(new[] { ' ' }, RunParts);
            string name = words.Length > 1 ? words[1] : string.Empty;
            string rest = words.Length > ValuesPart ? words[ValuesPart] : string.Empty;
            if (Is(name, SetWord)) return RunSet(playerId, rest, asked, out answer);

            ModuleCommand command = _commands.Find(c => Is(c.Name, name));
            return command != null ? RunCommand(playerId, command, rest, out answer) : Refuse($"{_info.Title} has no command '{name}'.", out answer);
        }

        private bool RunCommand(int playerId, ModuleCommand command, string rest, out string answer)
        {
            PlayerRights rights = _rightsOf(playerId);
            if (!rights.MayRun($"{_info.Key}.{command.Name}", command.Access)) return Refuse(NoRight(command.Access, command.Name), out answer);
            if (!CommandWords.TryRead(command.Options, rest, out Dictionary<string, string> values, out answer)) return false;
            List<int> targets = TargetsOf(command, values);
            foreach (int target in targets)
            {
                if (!_isHere(target)) return Refuse($"Nobody on the server has the id {target}.", out answer);
            }
            if (command.Access != ModuleAccess.Everyone && !targets.TrueForAll(target => target == playerId || rights.MayTarget(_rightsOf(target)))) return Refuse("You can't act on a player of your rank or above.", out answer);

            var call = new CommandCall(playerId, rights, values);
            command.Run(call);
            answer = call.Answer.Length > 0 ? call.Answer : Done;
            return !call.IsRefused;
        }

        private static List<int> TargetsOf(ModuleCommand command, Dictionary<string, string> values) =>
            command.Options.Where(o => o.Type == OptionTypes.Player && values[o.Name].Length > 0).Select(o => int.Parse(values[o.Name])).ToList();

        private bool RunSet(int playerId, string rest, bool asked, out string answer)
        {
            if (!_rightsOf(playerId).MayRun($"{_info.Key}.{SetWord}", SettingsAccess)) return Refuse(NoRight(SettingsAccess, SetWord), out answer);

            string[] words = rest.Trim().Split(new[] { ' ' }, SetParts);
            ModuleSetting setting = _settings.Find(s => Is(s.Name, words[0]));
            if (setting == null) return Refuse($"{_info.Title} has no setting '{words[0]}'.", out answer);
            if (words.Length > 1 || !asked) return setting.TrySet(words.Length > 1 ? words[1] : string.Empty, out answer);

            answer = setting.Describe();
            return true;
        }

        // The mod_variable lines, where every mod hears every mod's.
        public void Configure(string[] lines)
        {
            foreach (string line in lines ?? Array.Empty<string>())
            {
                string[] parts = (line ?? string.Empty).Split(new[] { ':' }, ConfigParts);
                if (parts.Length < ConfigParts || !Is(parts[0].Trim(), _info.ConfigPrefix)) continue;

                ModuleSetting setting = _settings.Find(s => Is(s.Name, parts[1].Trim()));
                if (setting == null) _log($"The config line '{line}' names no setting of this mod.");
                else if (!setting.TryConfigure(parts[ValuesPart], out string error)) _log($"The config line '{line}' was left out: {error}");
            }
        }

        public ModuleManifest Manifest()
        {
            var manifest = new ModuleManifest { Title = _info.Title, Version = _info.Version, Support = _info.Support };
            foreach (ModuleCommand command in _commands) manifest.Commands.Add(new ManifestCommand { Name = command.Name, Label = command.Label, Description = command.Help, Access = command.Access });
            if (_settings.Count > 0) manifest.Commands.Add(new ManifestCommand { Name = SetWord, Label = "Change settings", Description = "Everything under Settings, Mods.", Access = SettingsAccess });
            return manifest;
        }

        // The pills in Commands and in Settings > Mods, with what this player may use. One with nothing for them says so, which takes it away.
        public List<PanelPage> Pills(PlayerRights rights)
        {
            var commands = new PanelGroup { Name = _info.Title };
            commands.Entries.AddRange(_commands.Where(c => c.IsListed && rights.MayRun($"{_info.Key}.{c.Name}", c.Access)).Select(c => c.Entry(_info.Key)));
            var settings = new PanelGroup { Name = _info.Title };
            if (rights.MayRun($"{_info.Key}.{SetWord}", SettingsAccess)) settings.Entries.AddRange(_settings.Select(s => s.Entry($"{_info.Key} {SetWord}", $"mod_variable {_info.ConfigPrefix}")));
            return new List<PanelPage> { Pill(PagePlaces.Commands, commands), Pill(PagePlaces.Settings, settings) };
        }

        private PanelPage Pill(string place, PanelGroup group)
        {
            var page = new PanelPage { Module = _info.Key, Tab = _info.Title, Place = place, Staged = place == PagePlaces.Settings, Denied = group.Entries.Count == 0 };
            if (!page.Denied) page.Groups.Add(group);
            return page;
        }

        private string NoRight(ModuleAccess access, string name) =>
            access == ModuleAccess.AdminsOnly ? "Only admins can do that." : $"Your group can't do that. A superadmin can grant {_info.Key}.{name} in the Groups tab.";

        private static bool Is(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static bool Refuse(string why, out string answer)
        {
            answer = why;
            return false;
        }
    }
}
