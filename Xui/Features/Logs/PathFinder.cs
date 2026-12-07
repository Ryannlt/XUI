using System;
using System.Collections.Generic;
using Xui.Shared.Logging;
using Xui.Shared.Runtime;
using Xui.Shared.Storage;

namespace Xui.Features.Logs
{
    // Fills Setup's empty game log paths from the host config name, trying the files LogPaths guesses; a path already set is never changed, and nothing found sets nothing.
    public sealed class PathFinder
    {
        private readonly IRuntime _runtime;
        private readonly LogStore _store;
        private readonly ModLog _log;

        public PathFinder(IRuntime runtime, LogStore store, ModLog log)
        {
            _runtime = runtime;
            _store = store;
            _log = log;
        }

        // The config name from the LogsHostConfig mod_variable, which wins over Setup's field, since it comes with the server's own config.
        public string FromLaunchConfig { get; set; } = string.Empty;

        // The server config's name: the mod_variable's, else Setup's.
        public string ConfigName => FromLaunchConfig.Length > 0 ? FromLaunchConfig : _store.Rules.Host;

        private IServerFiles Files => _runtime.ServerFiles;

        public void FillEmpty()
        {
            string config = ConfigName;
            if (Files == null || config.Length == 0) return;

            foreach (GameLog log in (GameLog[])Enum.GetValues(typeof(GameLog)))
            {
                if (_store.Rules.FileOf(log).Length == 0) TryNext(log, LogPaths.Candidates(log, config, Files.Folder), 0);
            }
        }

        private void TryNext(GameLog log, List<string> guesses, int index)
        {
            if (index >= guesses.Count) return;

            Files.Read(guesses[index], text =>
            {
                if (text != null) Set(log, guesses[index]);
                else TryNext(log, guesses, index + 1);
            });
        }

        private void Set(GameLog log, string path)
        {
            if (!_store.Rules.TrySet(LogRules.FilePrefix + log.ToString().ToLowerInvariant(), path, out _)) return;

            _store.Save();
            _log.Info($"Found the game's {log.ToString().ToLowerInvariant()} log at {path}.");
        }
    }
}
