using System;
using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Panel
{
    // XUI's own answers to its clients: its pages on Hello, the result of a Run for the module xui.
    // Modules hear the same Hello and Run on this channel and answer on theirs, so nothing here knows about them.
    public sealed class PanelServer : IDisposable
    {
        private readonly CorePages _pages;
        private readonly CoreRunner _runner;
        private readonly Replies _replies;
        private readonly PlayerRegistry _players;
        private readonly AdminRegistry _admins;
        private readonly ModLog _log;
        private readonly HashSet<int> _viewers = new();

        public PanelServer(CorePages pages, CoreRunner runner, ModContext context)
        {
            _pages = pages;
            _runner = runner;
            _replies = context.Replies;
            _players = context.Players;
            _admins = context.Admins;
            _log = context.Log.For("Panel");
            _players.PlayerSpawned += OnPlayersChanged;
            _players.PlayerDied += OnPlayersChanged;
            _players.PlayerLeft += OnPlayersChanged;
            _players.IdFreed += OnIdFreed;
        }

        public void Dispose()
        {
            _players.PlayerSpawned -= OnPlayersChanged;
            _players.PlayerDied -= OnPlayersChanged;
            _players.PlayerLeft -= OnPlayersChanged;
            _players.IdFreed -= OnIdFreed;
        }

        public void OnServerModMessage(int playerId, string messageName, byte[] data)
        {
            if (messageName == PanelWire.Hello) SendPages(playerId);
            else if (messageName == PanelWire.Bye) _viewers.Remove(playerId);
            else if (messageName == PanelWire.Run) Run(playerId, data);
        }

        public void SendPages(int playerId)
        {
            _viewers.Add(playerId);
            foreach (PanelPage page in _pages.For(playerId)) Send(playerId, page);
        }

        private void Run(int playerId, byte[] data)
        {
            if (!PanelWire.TryReadRun(data, out PanelRun run) || run.Module != CorePages.Module) return;

            bool ok = _runner.TryRun(playerId, run.Command, out string reply);
            _log.Debug($"Player {playerId} ran '{run.Command}' from the panel: {(ok ? "ok" : "refused")}.");
            _replies.SendToClient(playerId, PanelWire.Reply, PanelWire.WriteReply(run.Seq, ok, reply));
        }

        private void OnPlayersChanged(IPlayer player)
        {
            PanelPage page = _pages.Players();
            foreach (int viewer in _viewers)
            {
                if (_admins.IsAdmin(viewer)) Send(viewer, page);
            }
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
