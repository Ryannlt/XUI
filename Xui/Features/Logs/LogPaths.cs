using System;
using System.Collections.Generic;

namespace Xui.Features.Logs
{
    // Where hosts using the common holdfastnaw-dedicated layout (BMG and others) keep the game's log files, named after the server config (Ryan, 2026-12-02).
    // A mod can't read the launch line or list a folder, so each file is guessed from the config's name and tried.
    public static class LogPaths
    {
        public const string HostFolder = "holdfastnaw-dedicated";
        private const string Extension = ".txt";

        private static readonly Dictionary<GameLog, (string Folder, string Prefix)> Layout = new()
        {
            { GameLog.Output, ("logs_output", "output_") }, { GameLog.Chat, ("logs_chat", "chatlog_") }, { GameLog.Admin, ("logs_adminactions", "admin_") },
            { GameLog.Players, ("logs_playerlogin", "players_") }, { GameLog.Scoreboard, ("logs_score", "scorelog_") },
        };

        // Where the log could be: in holdfastnaw-dedicated whether the server folder is that folder or holds it.
        public static List<string> Candidates(GameLog log, string config, string serverFolder)
        {
            var paths = new List<string>();
            string name = (config ?? string.Empty).Trim();
            string server = (serverFolder ?? string.Empty).Trim().Replace('\\', '/').TrimEnd('/');
            if (name.Length == 0 || server.Length == 0 || !Layout.TryGetValue(log, out (string Folder, string Prefix) place)) return paths;

            string root = server.EndsWith("/" + HostFolder, StringComparison.OrdinalIgnoreCase) ? server : $"{server}/{HostFolder}";
            paths.Add($"{root}/{place.Folder}/{place.Prefix}{name}{Extension}");
            return paths;
        }
    }
}
