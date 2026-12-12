using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // A staged Apply cut into runs: one module per run, since a run names one, and each under the size a run may have.
    public sealed class StagedRuns
    {
        // Leaves room under PanelWire.MaxRunBytes for the module's key and the sequence number.
        private const int MaxCommandBytes = 440;
        private const string Separator = ";";

        private readonly List<StagedRun> _runs = new();

        public IReadOnlyList<StagedRun> All => _runs;

        public void Add(string module, string key, string command)
        {
            StagedRun run = _runs.FindLast(r => r.Module == module);
            if (run == null || PanelWire.Bytes(run.Command + Separator + command).Length > MaxCommandBytes) _runs.Add(run = new StagedRun(module));

            run.Command = run.Command.Length == 0 ? command : run.Command + Separator + command;
            run.Keys.Add(key);
        }
    }

    public sealed class StagedRun
    {
        public StagedRun(string module)
        {
            Module = module;
        }

        public string Module { get; }

        public string Command { get; set; } = string.Empty;

        // The entries whose changes it carries.
        public List<string> Keys { get; } = new();
    }
}
