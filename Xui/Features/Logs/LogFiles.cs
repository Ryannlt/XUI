using System;
using Xui.Shared.Runtime;
using Xui.Shared.Storage;

namespace Xui.Features.Logs
{
    // The Server files mode: a page of the game's own log files, or of XUI's day file, read on request and never live.
    // The game writes its files only when the server's launch line names them, and a mod can't read the launch line, so Setup holds each path.
    public sealed class LogFiles
    {
        private readonly IRuntime _runtime;
        private readonly Func<LogRules> _rules;
        private readonly DayFiles _days;

        public LogFiles(IRuntime runtime, Func<LogRules> rules, DayFiles days)
        {
            _runtime = runtime;
            _rules = rules;
            _days = days;
        }

        private IServerFiles Files => _runtime.ServerFiles;

        // The full path a source reads, or empty while it isn't set.
        public string PathOf(string source)
        {
            if (LogFileText.TryDay(source, out DateTime day)) return _days.PathOf(day);
            if (Files == null || !Enum.TryParse(source, true, out GameLog log) || int.TryParse(source, out _)) return string.Empty;

            return FileTail.FullPath(_rules().FileOf(log), Files.Folder);
        }

        // One channel's lines from the game's chat file; nothing when its path isn't set or it can't be read.
        public void ReadChat(string channel, Action<System.Collections.Generic.List<LogRow>> done)
        {
            string path = PathOf(GameLog.Chat.ToString());
            if (path.Length > 0) Files.Read(path, text => done(GameChatFile.Read(text, channel)));
        }

        public void Read(string source, int page, Action<FileTail> done)
        {
            string path = PathOf(source);
            if (path.Length == 0)
            {
                done(FileTail.Failed(Files == null ? "XUI can't reach files on this server." : $"No path is set for {source}. Add it in Setup."));
                return;
            }
            Files.Read(path, text => done(text == null ? FileTail.Failed($"Could not read {path}.") : FileTail.Of(text, page)));
        }
    }
}
