using System;
using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Features.Modules;
using Xui.Features.Players;
using Xui.Features.Players.Client;
using Xui.Features.Players.Moves;
using Xui.Features.Players.View;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Panel
{
    // The panel's two halves: on the server the module registry, XUI's own pages and runner; on a client the panel itself.
    // The host adapter hands every panel message and store change here, and this passes each to the half that exists.
    public sealed class PanelFeature : IDisposable
    {
        private readonly ModuleRegistry _modules;
        private readonly PanelServer _server;
        private readonly PanelClient _client;

        public PanelFeature(ModContext context)
        {
            if (context.IsServer)
            {
                _modules = new ModuleRegistry(context.Networking, context.Routines, context.Log.For("Modules"));
                var access = new CoreAccess(context.CommandRules, context.Access, context.Players);
                var runner = new CoreRunner(context.Console, access, context.Log.For("Run"));
                _server = new PanelServer(new CorePages(context.Players, context.Access, access), runner, context);
                AddMoves(context, access, runner);
                context.AdminWords.Add(new MenuWord(_server));
            }
            else
            {
                _client = new PanelClient(context);
                var roster = new RosterPresenter(_client.Presenter);
                _client.AddLayout(RosterData.Layout, (widgets, popup) => new RosterView(widgets, popup, roster));
            }
        }

        // XUI's own teleports: the rc admin words, and a return point taken before every vanilla teleport the panel runs.
        private static void AddMoves(ModContext context, CoreAccess access, CoreRunner runner)
        {
            var moves = new PlayerMoves(context, access);
            runner.Running += moves.NoteTeleport;
            context.AdminWords.Add(new MoveWord(PlayerMoves.ToRegimentWord, moves.ToRegiment));
            context.AdminWords.Add(new MoveWord(PlayerMoves.ReturnWord, moves.Return));
        }

        // Null on a client.
        public ModuleRegistry Modules => _modules;

        // Null on a server.
        public PanelPresenter Presenter => _client?.Presenter;

        // A view of another feature for pages that name this layout, as Groups does; a server draws nothing.
        public void AddLayout(string layout, Func<Widgets, Popup, ILayoutView> make) => _client?.AddLayout(layout, make);

        // Another feature's tabs, such as Groups, sent after XUI's own; a client has no pages to send.
        public void AddPages(IPageSource source) => _server?.AddPages(source);

        public void Dispose()
        {
            _server?.Dispose();
            _modules?.Dispose();
            _client?.Dispose();
        }

        public void OnServerModMessage(int playerId, string messageName, byte[] data) => _server?.OnServerModMessage(playerId, messageName, data);

        public void OnServerStoreChanged(uint modId, string key) => _modules?.OnStoreChanged(modId, key);

        public void OnClientModMessage(uint modId, string messageName, byte[] data) => _client?.OnMessage(modId, messageName, data);

        public void OnClientStoreChanged(uint modId, string key, byte[] value) => _client?.OnStoreChanged(key, value);
    }
}
