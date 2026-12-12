using System;
using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Features.Modules;
using Xui.Features.Settings;
using Xui.Shared.Access;
using Xui.Shared.Groups;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Access
{
    // Which grants exist: every delegable vanilla command, a whole category, or anything under a module, which decides its own commands.
    public sealed class GrantCatalog
    {
        private const string CategoryMark = "@";
        private const string Below = "*";

        private readonly CommandRules _rules;
        private readonly EntryCover[] _covers;
        private readonly ModuleRegistry _modules;
        private readonly List<string> _categories = new();
        private readonly GrantCategory _settings = SettingsAccess.GrantCategory(SettingsIndex.FromCatalog());

        public GrantCatalog(CommandRules rules, EntryCover[] covers, ModuleRegistry modules)
        {
            _rules = rules;
            _covers = covers;
            _modules = modules;
            foreach (EntryCover cover in covers)
            {
                if (!_categories.Contains(cover.Category) && Array.Exists(cover.Words, words => rules.ForWords(words).IsDelegable)) _categories.Add(cover.Category);
            }
        }

        public bool IsGrant(string access, out string error)
        {
            error = string.Empty;
            if (access == AccessRules.Everything) return true;
            if (!access.StartsWith(CommandRule.AccessPrefix, StringComparison.OrdinalIgnoreCase)) return IsModuleGrant(access, out error);

            string rest = access.Substring(CommandRule.AccessPrefix.Length);
            if (rest == Below || IsCategory(rest) || _rules.ForWords(rest.Replace('.', ' ')).IsDelegable) return true;

            error = $"{access} isn't a command a group may have. Teleports, lists that show positions and server controls stay with superadmins.";
            return false;
        }

        // The Groups tab's pills: each catalog category with its delegable commands, the Settings categories, then each module with the commands it published.
        public List<GrantCategory> Categories()
        {
            var categories = new List<GrantCategory>();
            foreach (string name in _categories) categories.Add(CoreCategory(name));
            categories.Add(_settings);
            foreach (string module in _modules.Modules.Keys) categories.Add(ModuleCategory(module, categories));
            return categories;
        }

        private GrantCategory CoreCategory(string name)
        {
            var category = new GrantCategory { Name = name, Key = CommandRule.AccessPrefix.TrimEnd('.') };
            foreach (EntryCover cover in _covers)
            {
                if (cover.Category == name) AddCommands(category, cover);
            }
            return category;
        }

        private void AddCommands(GrantCategory category, EntryCover cover)
        {
            foreach (string words in cover.Words)
            {
                CommandRule rule = _rules.ForWords(words);
                if (!rule.IsDelegable || category.Commands.Exists(command => command.Access == rule.Access)) continue;

                category.Commands.Add(new GrantCommand
                {
                    Label = cover.Words.Length > 1 ? $"{cover.Label} ({words})" : cover.Label, Access = rule.Access, Entry = cover.Label,
                    Targets = rule.TargetWord != CommandRule.NoTarget, Slots = _rules.SlotOptionsOf(words),
                });
            }
        }

        // A pill opens by its name, so a module titled like another pill has its key added.
        private GrantCategory ModuleCategory(string module, List<GrantCategory> before)
        {
            string title = _modules.TitleOf(module);
            bool isTaken = before.Exists(category => string.Equals(category.Name, title, StringComparison.OrdinalIgnoreCase));
            var category = new GrantCategory { Name = isTaken ? $"{title} ({module})" : title, Key = module };
            category.Commands.AddRange(ModuleCommands(module));
            return category;
        }

        // A manifest says which commands a group may have; a module without one lists names only.
        private List<GrantCommand> ModuleCommands(string module)
        {
            ModuleManifest manifest = _modules.ManifestOf(module);
            if (manifest == null) return _modules.CommandsOf(module).ConvertAll(name => new GrantCommand { Label = name, Access = $"{module}.{name}" });

            return manifest.Commands.FindAll(command => command.Access == ModuleAccess.Granted)
                .ConvertAll(command => new GrantCommand { Label = command.Label.Length > 0 ? command.Label : command.Name, Access = $"{module}.{command.Name}" });
        }

        private bool IsCategory(string rest) =>
            rest.StartsWith(CategoryMark, StringComparison.Ordinal) && _categories.Exists(c => string.Equals(c, rest.Substring(1), StringComparison.OrdinalIgnoreCase));

        private bool IsModuleGrant(string access, out string error)
        {
            int dot = access.IndexOf('.');
            bool valid = dot > 0 && dot < access.Length - 1;
            error = valid ? string.Empty : "A grant reads core.<command>, core.@<category>, <module>.<command>, <module>.* or *.";
            if (!valid) return false;

            ManifestCommand command = _modules.ManifestOf(access.Substring(0, dot))?.Find(access.Substring(dot + 1));
            if (command == null || command.Access == ModuleAccess.Granted) return true;

            error = command.Access == ModuleAccess.Everyone ? $"Everyone may already use {access}." : $"{access} stays with admins. The mod doesn't let a group have it.";
            return false;
        }
    }
}
