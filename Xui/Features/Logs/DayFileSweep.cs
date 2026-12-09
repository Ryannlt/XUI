using System;
using Xui.Shared.Logging;
using Xui.Shared.Runtime;
using Xui.Shared.Storage;

namespace Xui.Features.Logs
{
    // Deletes XUI's day files older than Setup's Keep day files, once a map load.
    // A mod can't list a folder, so each day since the last sweep is tried by name, and the server's PlayerPrefs remember how far the sweep got.
    public sealed class DayFileSweep
    {
        private const string SweptName = "Logs.SweptTo";
        // A first sweep, or one after the server sat idle, looks no further back than this past the oldest day kept.
        private const int MostDays = 400;

        private readonly IRuntime _runtime;
        private readonly ISettingsStore _memory;
        private readonly DayFiles _days;
        private readonly ModLog _log;

        public DayFileSweep(IRuntime runtime, DayFiles days, ModLog log)
        {
            _runtime = runtime;
            _memory = runtime.CreatePrefsStore();
            _days = days;
            _log = log;
        }

        public void Run(DateTime today, int keepDays)
        {
            if (keepDays <= 0 || !_days.CanWrite) return;

            DateTime oldestKept = today.Date.AddDays(-keepDays);
            _memory.Read(SweptName, text =>
            {
                DateTime from = LogFileText.TryDay(text ?? string.Empty, out DateTime swept) ? swept.AddDays(1) : DateTime.MinValue;
                for (DateTime day = Max(from, oldestKept.AddDays(-MostDays)); day < oldestKept; day = day.AddDays(1)) DeleteIfThere(day);
                _memory.Write(SweptName, LogFileText.DayText(oldestKept.AddDays(-1)));
            });
        }

        private void DeleteIfThere(DateTime day)
        {
            string path = _days.PathOf(day);
            _runtime.ServerFiles.Read(path, text =>
            {
                if (text != null) _runtime.ServerFiles.Delete(path, error => Report(day, error));
            });
        }

        private void Report(DateTime day, string error)
        {
            if (error.Length == 0) _log.Info($"Deleted the day file {LogFileText.NameOf(day)}, older than Keep day files.");
            else _log.Warning($"Could not delete the day file {LogFileText.NameOf(day)}: {error}");
        }

        private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
    }
}
