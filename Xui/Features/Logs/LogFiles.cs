using System;
using Xui.Shared;
using Xui.Shared.Runtime;
using Xui.Shared.Storage;

namespace Xui.Features.Logs
{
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
            if (Files == null || !EnumParser.TryParseStrict(source, out GameLog log)) return string.Empty;

            return FileTail.FullPath(_rules().FileOf(log), Files.Folder);
        }

        // One channel's lines from the game's chat file; nothing when its path isn't set or it can't be read.
        public void ReadChat(string channel, Action<System.Collections.Generic.List<LogRow>> done)
        {
            string path = PathOf(GameLog.Chat.ToString());
            if (path.Length > 0) Files.Read(path, text => done(GameChatFile.Read(text, channel)));
        }

        // shows picks the lines this reader may see.
        public void Read((string Source, int Page) wanted, Predicate<string> shows, Action<FileTail> done)
        {
            string path = PathOf(wanted.Source);
            if (path.Length == 0)
            {
                done(FileTail.Failed(Files == null ? "XUI can't reach files on this server." : $"No path is set for {wanted.Source}. Add it in Setup."));
                return;
            }
            Files.Read(path, text => done(text == null ? FileTail.Failed($"Could not read {path}.") : FileTail.Of(text, wanted.Page, shows)));
        }
    }
}
