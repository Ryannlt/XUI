using System;
using System.Collections.Generic;
using Xui.Features.Access;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Features.Logs
{
    public sealed class LogStore : IFirstRun
    {
        private readonly ISettingsStore _store;
        private readonly ModLog _log;

        public LogStore(ISettingsStore store, ModLog log)
        {
            _store = store;
            _log = log;
        }

        public event Action Changed;

        public LogRules Rules { get; private set; } = new();

        public bool IsLoaded { get; private set; }

        // There was no logs.cfg yet: the first run with logs.
        public bool WasFresh { get; private set; }

        public void Load() => _store.Prepare(() => _store.Read(LogRules.FileName, OnRead));

        // Why Setup can't be saved, empty when it can.
        public string Problem { get; private set; } = string.Empty;

        public bool Save()
        {
            bool saved = _store.Write(LogRules.FileName, Rules.Write());
            if (!saved) _log.Warning($"Could not save {LogRules.FileName}.");
            Changed?.Invoke();
            return saved;
        }

        private void OnRead(string text)
        {
            var problems = new List<string>();
            Rules = LogRules.Read(text, problems);
            foreach (string problem in problems) _log.Warning(problem);
            if (_store.IsUnreadable(LogRules.FileName))
            {
                Problem = UnreadableCfg.Refusal(LogRules.FileName);
                _log.Warning(Problem);
            }
            WasFresh = text == null && Problem.Length == 0;
            IsLoaded = true;
            if (WasFresh) Save();
            else Changed?.Invoke();
        }
    }
}
