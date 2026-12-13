using System;
using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Features.Modules;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Panel
{
    public sealed class PanelFeature : IDisposable
    {
        private readonly ModuleRegistry _modules;
        private readonly PanelServer _server;
        private readonly PanelClient _client;
        private readonly RightsBoard _rights;

        public PanelFeature(ModContext context)
        {
            if (context.IsServer)
            {
                _modules = new ModuleRegistry(context.Networking, context.Routines, context.Log.For("Modules"));
                _rights = new RightsBoard(context);
                Access = new CoreAccess(context.CommandRules, context.Access, context.Players);
                Runner = new CoreRunner(Access, context);
                _server = new PanelServer(new CorePages(context, Access, _modules), Runner, context);
                context.AdminWords.Add(new MenuWord(_server));
            }
            else
            {
                _client = new PanelClient(context);
            }
        }

        // Null on a client.
        public ModuleRegistry Modules => _modules;

        // Null on a client.
        public CoreAccess Access { get; }

        // Null on a client.
        public CoreRunner Runner { get; }

        // Null on a server.
        public PanelPresenter Presenter => _client?.Presenter;

        // Warn, Kick or Ban picked in the Players or Logs tab, which open the Bans tab's form: the word, the player id, their name; never raised on a server.
        public event Action<string, int, string> FormAsked;

        public void AskForm(string word, int playerId, string name) => FormAsked?.Invoke(word, playerId, name);

        // Server side: player id, command, whether it ran, the reply.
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

        // Server side: player id, the module's key, the command.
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

        // Does nothing on a server, which draws nothing.
        public void AddLayout(string layout, Func<UiKit, ILayoutView> make) => _client?.AddLayout(layout, make);

        // Does nothing on a client, which has no pages to send.
        public void AddPages(IPageSource source) => _server?.AddPages(source);

        public void Resend(IPageSource source) => _server?.Resend(source);

        public void Resend(IPageSource source, int viewerId) => _server?.Resend(source, viewerId);

        public void Dispose()
        {
            _server?.Dispose();
            _rights?.Dispose();
            _modules?.Dispose();
            _client?.Dispose();
        }

        public void OnServerModMessage(int playerId, string messageName, byte[] data) => _server?.OnServerModMessage(playerId, messageName, data);

        public void OnServerStoreChanged(uint modId, string key) => _modules?.OnStoreChanged(modId, key);

        public void OnClientModMessage(uint modId, string messageName, byte[] data) => _client?.OnMessage(modId, messageName, data);

        public void OnClientStoreChanged(uint modId, string key, byte[] value) => _client?.OnStoreChanged(key, value);
    }
}
