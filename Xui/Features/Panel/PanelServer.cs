using System;
using System.Collections;
using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Access;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Panel
{
    // XUI's own answers to its clients: its pages on Hello, the result of a Run for the module xui.
    // Modules hear the same Hello and Run on this channel and answer on theirs, so nothing here knows about them.
    public sealed class PanelServer : IDisposable
    {
        private const char Separator = ';';
        private const string Done = "Done.";
        private const float PlayersResendSeconds = 1f;

        private readonly CorePages _core;
        private readonly List<IPageSource> _sources = new();
        private readonly CoreRunner _runner;
        private readonly CommandRouter _commands;
        private readonly Replies _replies;
        private readonly PlayerRegistry _players;
        private readonly AccessGate _access;
        private readonly ModLog _log;
        private readonly HashSet<int> _viewers = new();
        private bool _playersChanged;

        public PanelServer(CorePages core, CoreRunner runner, ModContext context)
        {
            _core = core;
            _sources.Add(core);
            _runner = runner;
            _commands = context.Commands;
            _replies = context.Replies;
            _players = context.Players;
            _access = context.Access;
            _log = context.Log.For("Panel");
            _players.PlayerSpawned += OnPlayersChanged;
            _players.PlayerDied += OnPlayersChanged;
            _players.PlayerLeft += OnPlayersChanged;
            _players.IdFreed += OnIdFreed;
            _access.Rules.Changed += OnAccessChanged;
            context.Routines.Start(ResendPlayers(), "Players resend");
        }

        public void Dispose()
        {
            _players.PlayerSpawned -= OnPlayersChanged;
            _players.PlayerDied -= OnPlayersChanged;
            _players.PlayerLeft -= OnPlayersChanged;
            _players.IdFreed -= OnIdFreed;
            _access.Rules.Changed -= OnAccessChanged;
        }

        // Each part of a panel run once it is done: player id, the command, whether it ran, and what the player was told.
        public event Action<int, string, bool, string> PartRan;

        // A run meant for a module, which hears it on this channel itself: player id, the module's key, the command.
        // Its answer goes straight to the player, so nothing here knows whether it ran.
        public event Action<int, string, string> ModuleRunHeard;

        // Another feature's tabs, sent after the ones added before it.
        public void AddPages(IPageSource source) => _sources.Add(source);

        public void OnServerModMessage(int playerId, string messageName, byte[] data)
        {
            if (messageName == PanelWire.Hello) SendPages(playerId);
            else if (messageName == PanelWire.Bye) _viewers.Remove(playerId);
            else if (messageName == PanelWire.Run) Run(playerId, data);
        }

        public void SendPages(int playerId)
        {
            _viewers.Add(playerId);
            foreach (IPageSource source in _sources)
            {
                foreach (PanelPage page in source.For(playerId)) Send(playerId, page);
            }
        }

        private void Run(int playerId, byte[] data)
        {
            if (!PanelWire.TryReadRun(data, out PanelRun run)) return;

            if (run.Module == CorePages.Module) RunOwn(playerId, run);
            else ModuleRunHeard?.Invoke(playerId, run.Module, run.Command);
        }

        private void RunOwn(int playerId, PanelRun run)
        {
            var answers = new List<string>();
            bool ok = true;
            foreach (string part in run.Command.Split(Separator))
            {
                string command = part.Trim();
                if (command.Length > 0) ok &= RunOne(playerId, command, answers);
            }
            string reply = answers.Count > 0 ? string.Join(" ", answers) : Done;
            _log.Debug($"Player {playerId} ran '{run.Command}' from the panel: {(ok ? "ok" : "refused")}.");
            _replies.SendToClient(playerId, PanelWire.Reply, PanelWire.WriteReply(run.Seq, ok, reply));
        }

        // XUI's own commands go through its router, as a typed rc would, and every other text is a vanilla command for the game.
        private bool RunOne(int playerId, string command, List<string> answers)
        {
            HandleResult result = HandleResult.NotMine;
            string said = _replies.Capture(playerId, () => result = _commands.Handle(playerId, command));
            if (result == HandleResult.NotMine)
            {
                bool ran = _runner.TryRun(playerId, command, out string reply);
                answers.Add(reply);
                PartRan?.Invoke(playerId, command, ran, reply);
                return ran;
            }
            string answer = said.Length > 0 ? said : Done;
            answers.Add(answer);
            PartRan?.Invoke(playerId, command, result == HandleResult.Ran, answer);
            return result == HandleResult.Ran;
        }

        private void OnPlayersChanged(IPlayer player) => _playersChanged = true;

        // A round start spawns everyone at once, so the Players pages go out at most once a second.
        private IEnumerator ResendPlayers()
        {
            while (true)
            {
                yield return Routines.Wait(PlayersResendSeconds);
                if (!_playersChanged) continue;

                _playersChanged = false;
                Resend(_core.PlayersTab);
            }
        }

        // Another feature's tab changed, so everyone looking gets its pages again.
        public void Resend(IPageSource source)
        {
            foreach (int viewer in new List<int>(_viewers))
            {
                foreach (PanelPage page in source.For(viewer)) Send(viewer, page);
            }
        }

        // One viewer's copy of a feature's tab, after they asked it for something else to show.
        public void Resend(IPageSource source, int viewerId)
        {
            if (!_viewers.Contains(viewerId)) return;

            foreach (PanelPage page in source.For(viewerId)) Send(viewerId, page);
        }

        // A group change can open or close tabs for anyone looking, so everyone viewing gets their pages again.
        private void OnAccessChanged()
        {
            foreach (int viewer in new List<int>(_viewers)) SendPages(viewer);
        }

        private void OnIdFreed(int playerId) => _viewers.Remove(playerId);

        // A send the game refuses is logged, since nothing else would show it.
        private void Send(int playerId, PanelPage page)
        {
            foreach ((string name, byte[] data) in PanelWire.PageMessages(PanelCodec.Write(page)))
            {
                if (_replies.SendToClient(playerId, name, data)) continue;

                _log.Warning($"The {page.Page} page could not be sent to player {playerId} ({data.Length} bytes in one message).");
                return;
            }
        }
    }
}
