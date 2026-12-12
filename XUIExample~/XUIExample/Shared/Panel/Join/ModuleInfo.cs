namespace XUIExample.Shared.Panel.Join
{
    // Who the mod is. Change these first when you copy the folder.
    public sealed class ModuleInfo
    {
        // key is one word of letters, digits, - or _, and it has to be yours alone: it starts your grants (key.command), your rc command and XUI's log lines.
        // title is what players see on your pill and your tab.
        public ModuleInfo(string key, string title, string version)
        {
            Key = key;
            Title = title;
            Version = version;
            ConfigPrefix = key;
        }

        public string Key { get; }
        public string Title { get; }
        public string Version { get; }

        // Where to ask for help, such as a GitHub page. Everyone on the server can read it.
        public string Support { get; set; } = string.Empty;

        // The first word of your config lines: mod_variable <ConfigPrefix>:<setting>:<value>.
        public string ConfigPrefix { get; set; }
    }
}
