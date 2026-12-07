using System;

namespace Xui.Features.Logs
{
    // What the Logs feature's server classes share, built once by LogsFeature.
    public sealed class LogsParts
    {
        public ModContext Context { get; set; }

        public LogBook Book { get; set; }

        public LogViews Views { get; set; }

        public LogsAccess Access { get; set; }

        public Func<LogRules> Rules { get; set; }

        public LogStore Store { get; set; }

        public DayFiles Days { get; set; }

        public DayRows DayRows { get; set; }

        public LogFiles Files { get; set; }

        public PathFinder Paths { get; set; }
    }
}
