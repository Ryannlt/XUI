using System;
using System.Collections.Generic;
using Xui.Shared.Storage;

namespace Xui.Features.Maps
{
    public sealed class ConfigRead
    {
        public static readonly ConfigRead Missing = new(string.Empty, null);

        public ConfigRead(string path, RotationConfig config)
        {
            Path = path;
            Config = config;
        }

        public string Path { get; }

        // Null when no candidate file could be read.
        public RotationConfig Config { get; }
    }

    // The game takes an import relative to the config's own folder (ServerConfigurationFileManager.HandleImportCommand), and a full path as it is.
    public sealed class RotationSource
    {
        private readonly IServerFiles _files;

        public RotationSource(IServerFiles files)
        {
            _files = files;
        }

        public void Read(string configName, Action<ConfigRead> done) => TryNext(ConfigPaths.Candidates(configName, _files.Folder), 0, done);

        public static string ImportPath(string configPath, string name)
        {
            string value = name.Replace('\\', '/');
            if (value.StartsWith("/", StringComparison.Ordinal) || value.Contains(":")) return value;

            int slash = configPath.LastIndexOf('/');
            return slash < 0 ? value : configPath.Substring(0, slash + 1) + value;
        }

        private void TryNext(List<string> paths, int index, Action<ConfigRead> done)
        {
            if (index >= paths.Count)
            {
                done(ConfigRead.Missing);
                return;
            }
            _files.Read(paths[index], text =>
            {
                if (text == null) TryNext(paths, index + 1, done);
                else ReadImports(paths[index], text, done);
            });
        }

        private void ReadImports(string path, string text, Action<ConfigRead> done)
        {
            var imported = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            List<string> names = RotationParser.ImportsOf(text);
            ReadImport((path, names, 0), imported, () => done(new ConfigRead(path, RotationParser.Parse(text, imported))));
        }

        private void ReadImport((string Path, List<string> Names, int Index) next, Dictionary<string, string> imported, Action finished)
        {
            if (next.Index >= next.Names.Count)
            {
                finished();
                return;
            }
            string name = next.Names[next.Index];
            _files.Read(ImportPath(next.Path, name), text =>
            {
                if (text != null) imported[name] = text;
                ReadImport((next.Path, next.Names, next.Index + 1), imported, finished);
            });
        }
    }
}
