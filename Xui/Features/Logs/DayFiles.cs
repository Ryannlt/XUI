using System;
using System.Collections.Generic;
using System.Text;
using Xui.Features.Access;
using Xui.Shared.Logging;
using Xui.Shared.Runtime;
using Xui.Shared.Storage;

namespace Xui.Features.Logs
{
    // XUI's own log, one file a day in XUI/logs beside the server, for what the game's own files don't keep.
    // A file can only be written whole (a WebClient PUT), so today's text stays in memory and the file is rewritten every flush.
    // The day's earlier file is read first, so a restart or map change adds to it instead of starting it over.
    public sealed class DayFiles
    {
        private readonly IRuntime _runtime;
        private readonly ModLog _log;
        private readonly List<LogRow> _pending = new();
        private StringBuilder _today;
        private DateTime _day;
        private bool _dirty;
        private bool _ready;
        private bool _warned;

        // Today's file is there but couldn't be read, so this map's rows stay out of it.
        private bool _isBlocked;

        public DayFiles(IRuntime runtime, ModLog log)
        {
            _runtime = runtime;
            _log = log;
        }

        private IServerFiles Files => _runtime.ServerFiles;

        private string FolderPath => $"{Files.Folder}/{CfgStore.FolderName}/{LogFileText.Folder}";

        public bool CanWrite => Files != null;

        // Makes the folder and reads today's file so far, handing its rows to earlier; rows added meanwhile wait and follow it.
        public void Open(DateTime now, Action<List<LogRow>> earlier)
        {
            _day = now.Date;
            if (!CanWrite) return;

            Files.MakeFolder(FolderPath, error =>
            {
                if (error.Length > 0) _log.Warning($"Could not make {CfgStore.FolderName}/{LogFileText.Folder} beside the server ({error}), so XUI keeps no day files.");
                Files.Read(PathOf(_day), text =>
                {
                    _isBlocked = Files.IsUnreadable(PathOf(_day));
                    if (_isBlocked) _log.Warning(UnreadableCfg.Refusal(LogFileText.NameOf(_day)));
                    earlier(LogFileText.Read(text, _day));
                    Start(text);
                });
            });
        }

        public void Add(LogRow row)
        {
            if (!CanWrite) return;
            if (!_ready)
            {
                _pending.Add(row);
                return;
            }
            if (row.At.Date != _day) NextDay(row.At.Date);
            LogFileText.Append(_today, row);
            _dirty = true;
        }

        public void Flush()
        {
            if (!_dirty || !_ready || !CanWrite || _isBlocked) return;

            _dirty = false;
            if (Files.Write(PathOf(_day), _today.ToString(), out string error) || _warned) return;

            _warned = true;
            _log.Warning($"Could not write {LogFileText.NameOf(_day)}: {error}");
        }

        // A day's rows: today's from memory, others from their file; done gets an empty list for a day with no file.
        public void ReadDay(DateTime day, Action<List<LogRow>> done)
        {
            if (day.Date == _day && _ready)
            {
                done(LogFileText.Read(_today.ToString(), day));
                return;
            }
            if (!CanWrite)
            {
                done(new List<LogRow>());
                return;
            }
            Files.Read(PathOf(day), text => done(LogFileText.Read(text, day)));
        }

        public string PathOf(DateTime day) => CanWrite ? $"{FolderPath}/{LogFileText.NameOf(day)}" : string.Empty;

        private void Start(string earlier)
        {
            _today = new StringBuilder(string.IsNullOrEmpty(earlier) ? LogFileText.Header : earlier.TrimEnd('\n') + "\n");
            _ready = true;
            foreach (LogRow row in _pending) Add(row);
            _pending.Clear();
        }

        // Past midnight the day's file is written a last time and the next one begins.
        private void NextDay(DateTime day)
        {
            Flush();
            _isBlocked = false;
            _day = day;
            _today = new StringBuilder(LogFileText.Header);
        }
    }
}
