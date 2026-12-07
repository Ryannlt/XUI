using System;
using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Logs
{
    // The Logs tab, one page drawn by the client's LogsView, built per viewer for the mode and round they look at.
    public sealed class LogsPages : IPageSource
    {
        public const int MaxRows = 250;
        private const string Tab = "Logs";
        private const string Icon = "L";
        private const int Order = 7;
        private const int DaysOffered = 7;

        private readonly LogsParts _parts;

        public LogsPages(LogsParts parts)
        {
            _parts = parts;
        }

        public List<PanelPage> For(int viewerId)
        {
            LogsAbilities may = _parts.Access.Abilities(viewerId);
            if (!may.Logs && !may.Chat && !may.Files) return new List<PanelPage> { PanelPages.Denied(CorePages.Module, Tab, Icon, Order) };

            var page = new PanelPage
            {
                Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Layout = LogsData.Layout, Data = LogsCodec.Write(Data(viewerId, may)),
                Empty = "Nothing logged yet.",
            };
            return new List<PanelPage> { page };
        }

        // The first mode this viewer may see, when the one they had is closed to them.
        public LogMode Allowed(int viewerId, LogMode wanted)
        {
            if (_parts.Access.MaySee(viewerId, wanted)) return wanted;

            foreach (LogMode mode in (LogMode[])Enum.GetValues(typeof(LogMode)))
            {
                if (_parts.Access.MaySee(viewerId, mode)) return mode;
            }
            return LogMode.Kills;
        }

        private LogsData Data(int viewerId, LogsAbilities may)
        {
            LogView view = _parts.Views.Of(viewerId);
            view.Mode = Allowed(viewerId, view.Mode);
            DateTime now = _parts.Context.Clock.UtcNow;
            var data = new LogsData
            {
                Now = LogsCodec.Unix(now), May = may, Mode = view.Mode, Scope = view.Scope, CurrentRound = _parts.Context.Round.Current.RoundId,
                Rounds = new List<RoundSummary>(_parts.Book.Rounds), Days = Days(now),
            };
            data.Rows = _parts.Access.Visible(viewerId, RowsOf(view, data.CurrentRound));
            if (view.Mode == LogMode.Kills) data.Targets = _parts.Access.TargetsOf(viewerId, data.Rows);
            if (may.Setup) data.Rules = Rules();
            if (view.Mode == LogMode.Files) data.File = FileOf(view);
            return data;
        }

        private List<LogRow> RowsOf(LogView view, int currentRound)
        {
            if (view.Mode == LogMode.Rounds || view.Mode == LogMode.Files || view.Mode == LogMode.Setup) return new List<LogRow>();
            if (view.IsDay) return _parts.DayRows.Rows(view.Scope, view.Mode, MaxRows);

            int round = int.TryParse(view.Scope, out int picked) ? picked : currentRound;
            return _parts.Book.Rows(view.Mode, round, MaxRows);
        }

        private static List<string> Days(DateTime now)
        {
            var days = new List<string>();
            for (int i = 0; i < DaysOffered; i++) days.Add(LogFileText.DayText(now.Date.AddDays(-i)));
            return days;
        }

        private List<KeyValuePair<string, string>> Rules()
        {
            var rules = new List<KeyValuePair<string, string>>();
            foreach (string line in _parts.Rules().Write().Split('\n'))
            {
                if (!line.StartsWith("rule ", StringComparison.Ordinal)) continue;

                string rest = line.Substring("rule ".Length);
                int space = rest.IndexOf(' ');
                rules.Add(new KeyValuePair<string, string>(space < 0 ? rest : rest.Substring(0, space), space < 0 ? string.Empty : rest.Substring(space + 1)));
            }
            AddMissingFiles(rules);
            return rules;
        }

        // Paths not set yet still show in Setup, empty.
        private static void AddMissingFiles(List<KeyValuePair<string, string>> rules)
        {
            foreach (GameLog log in (GameLog[])Enum.GetValues(typeof(GameLog)))
            {
                string name = LogRules.FilePrefix + log.ToString().ToLowerInvariant();
                if (!rules.Exists(r => r.Key == name)) rules.Add(new KeyValuePair<string, string>(name, string.Empty));
            }
            if (!rules.Exists(r => r.Key == LogRules.HostConfig)) rules.Add(new KeyValuePair<string, string>(LogRules.HostConfig, string.Empty));
        }

        private LogsFileView FileOf(LogView view)
        {
            var file = new LogsFileView { Source = view.FileSource, Page = view.FilePage };
            foreach (GameLog log in (GameLog[])Enum.GetValues(typeof(GameLog))) file.Paths.Add(_parts.Rules().FileOf(log));
            file.Path = _parts.Files.PathOf(view.FileSource);
            FileTail tail = view.File;
            if (tail == null) return file;

            file.Lines = tail.Lines;
            file.Pages = tail.Pages;
            file.Problem = tail.Problem;
            return file;
        }
    }
}
