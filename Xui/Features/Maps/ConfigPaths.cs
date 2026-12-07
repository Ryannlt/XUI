using System;
using System.Collections.Generic;
using Xui.Features.Logs;

namespace Xui.Features.Maps
{
    // Most hosts name the file after the config itself (Ryan, 2026-12-06), so the name as given comes first, then with .txt, then the stock serverconfig_ prefix.
    public static class ConfigPaths
    {
        private const string Extension = ".txt";
        private const string StockPrefix = "serverconfig_";
        private static readonly string[] Folders = { string.Empty, "/configs" };

        public static List<string> Candidates(string config, string serverFolder)
        {
            var paths = new List<string>();
            string name = (config ?? string.Empty).Trim();
            string server = (serverFolder ?? string.Empty).Trim().Replace('\\', '/').TrimEnd('/');
            if (name.Length == 0 || server.Length == 0) return paths;

            foreach (string root in Roots(server))
            {
                foreach (string folder in Folders)
                {
                    foreach (string file in FileNames(name)) Add(paths, $"{root}{folder}/{file}");
                }
            }
            return paths;
        }

        private static IEnumerable<string> Roots(string server)
        {
            string host = "/" + LogPaths.HostFolder;
            if (server.EndsWith(host, StringComparison.OrdinalIgnoreCase)) return new[] { server };

            return new[] { server, server + host };
        }

        private static IEnumerable<string> FileNames(string name)
        {
            bool hasExtension = name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
            string bare = hasExtension ? name.Substring(0, name.Length - Extension.Length) : name;
            return new[] { name, bare + Extension, StockPrefix + bare + Extension };
        }

        private static void Add(List<string> paths, string path)
        {
            if (!paths.Contains(path)) paths.Add(path);
        }
    }
}
