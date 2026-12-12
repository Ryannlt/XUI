using System;
using System.Collections.Generic;
using Xui.Features.Combat;
using Xui.Features.Core;
using Xui.Features.Modules;
using Xui.Features.Players;
using Xui.Features.Players.Client;
using Xui.Features.Players.Moves;
using Xui.Features.Players.View;
using Xui.Shared.Panel.Kit;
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
        private readonly RosterPresenter _roster;
        private readonly RightsBoard _rights;

        public PanelFeature(ModContext context)
        {
            if (context.IsServer)
            {
                _modules = new ModuleRegistry(context.Networking, context.Routines, context.Log.For("Modules"));
                _rights = new RightsBoard(context);
                var access = new CoreAccess(context.CommandRules, context.Access, context.Players);
                Access = access;
                Runner = new CoreRunner(access, context);
                _server = new PanelServer(new CorePages(context, access, _modules), Runner, context);
                AddMoves(context, access, Runner);
                AddCombat(context, access);
                context.AdminWords.Add(new MenuWord(_server));
            }
            else
            {
                _client = new PanelClient(context);
                _roster = new RosterPresenter(_client.Presenter);
                _roster.FormAsked += AskForm;
                _client.AddLayout(RosterData.Layout, kit => new RosterView(kit, _roster));
            }
        }

        // XUI's own teleports: the rc admin words, and a return point taken before every vanilla teleport the panel runs.
        private static void AddMoves(ModContext context, CoreAccess access, CoreRunner runner)
        {
            var moves = new PlayerMoves(context, access);
            runner.Running += moves.NoteTeleport;
            context.AdminWords.Add(new MoveWord(PlayerMoves.ToRegimentWord, moves.ToRegiment, context.Replies));
            context.AdminWords.Add(new MoveWord(PlayerMoves.ReturnWord, moves.Return, context.Replies));
        }

        private static void AddCombat(ModContext context, CoreAccess access)
        {
            var strikes = new Strikes(context, access);
            foreach (string word in new[] { CombatOrders.StrikeWord, CombatOrders.ExplodeWord, CombatOrders.HitWord }) context.AdminWords.Add(new CombatWord(word, strikes.Run, context.Replies));
        }

        // Null on a client.
        public ModuleRegistry Modules => _modules;

        // Who may run which vanilla command from the panel; null on a client.
        public CoreAccess Access { get; }

        // Runs the panel's vanilla commands; null on a client.
        public CoreRunner Runner { get; }

        // Null on a server.
        public PanelPresenter Presenter => _client?.Presenter;

        // Warn, Kick or Ban picked in the Players or Logs tab, which open the Bans tab's form: the word, the player id, their name; never raised on a server.
        public event Action<string, int, string> FormAsked;

        public void AskForm(string word, int playerId, string name) => FormAsked?.Invoke(word, playerId, name);

        // Each part of a panel run once done, server side: player id, command, whether it ran, the reply.
        public event Action<int, string, bool, string> PartRan
        {
            add
            {
                if (_server != null) _server.PartRan += value;
            }
            remove
            {
                if (_server != null) _server.PartRan -= value;
            }
        }

        // A run a player sent to a module, server side: player id, the module's key, the command.
        public event Action<int, string, string> ModuleRunHeard
        {
            add
            {
                if (_server != null) _server.ModuleRunHeard += value;
            }
            remove
            {
                if (_server != null) _server.ModuleRunHeard -= value;
            }
        }

        // A view of another feature for pages that name this layout, as Groups does; a server draws nothing.
        public void AddLayout(string layout, Func<UiKit, ILayoutView> make) => _client?.AddLayout(layout, make);

        // Another feature's tabs, such as Groups, sent after XUI's own; a client has no pages to send.
        public void AddPages(IPageSource source) => _server?.AddPages(source);

        // Sends a feature's tab again to everyone looking, after it changed.
        public void Resend(IPageSource source) => _server?.Resend(source);

        public void Resend(IPageSource source, int viewerId) => _server?.Resend(source, viewerId);

        public void Dispose()
        {
            _server?.Dispose();
            _rights?.Dispose();
            _modules?.Dispose();
            if (_roster != null) _roster.FormAsked -= AskForm;
            _client?.Dispose();
        }

        public void OnServerModMessage(int playerId, string messageName, byte[] data) => _server?.OnServerModMessage(playerId, messageName, data);

        public void OnServerStoreChanged(uint modId, string key) => _modules?.OnStoreChanged(modId, key);

        public void OnClientModMessage(uint modId, string messageName, byte[] data) => _client?.OnMessage(modId, messageName, data);

        public void OnClientStoreChanged(uint modId, string key, byte[] value) => _client?.OnStoreChanged(key, value);
    }
}
