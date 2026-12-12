using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // What the help column says about a small mod's command: the mod, the rc words, and who may run it.
    public static class ModFacts
    {
        // manifest is null when the mod wrote none.
        public static List<(string Key, string Value)> Of(PanelEntry entry, PanelPage page, ModuleManifest manifest)
        {
            var facts = new List<(string, string)> { ("Mod", WithVersion(page.Tab, manifest)) };
            string rc = Words(entry);
            if (rc.Length > 0) facts.Add(("rc", rc));
            ManifestCommand command = manifest?.Find(EntryIndex.NameOf(entry));
            if (command != null) facts.Add(("Who", WhoMay(command, page.Module)));
            return facts;
        }

        private static string WithVersion(string title, ModuleManifest manifest) => string.IsNullOrEmpty(manifest?.Version) ? title : $"{title} {manifest.Version}";

        // The command without its values, as it is typed after rc.
        private static string Words(PanelEntry entry)
        {
            string text = entry.Template.Length > 0 ? entry.Template : entry.Command;
            int value = text.IndexOf('{');
            return (value < 0 ? text : text.Substring(0, value)).Trim();
        }

        private static string WhoMay(ManifestCommand command, string module) => command.Access switch
        {
            ModuleAccess.Everyone => "Every player",
            ModuleAccess.AdminsOnly => "Admins only",
            _ => $"Admins, and groups given {module}.{command.Name}",
        };
    }
}
