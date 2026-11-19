using System;
using Xui.Features.Core;
using Xui.Features.Modules;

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
                _server = new PanelServer(new CorePages(context.Players, context.Admins), new CoreRunner(context.Console, context.Admins), context);
                context.Commands.Register(new AdminMenuCommand(_server));
            }
            else
            {
                _client = new PanelClient(context);
            }
        }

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
