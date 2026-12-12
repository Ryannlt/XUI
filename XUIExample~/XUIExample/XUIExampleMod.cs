using Holdfast.Modding;
using UnityEngine;
using XUIExample.Features.Greeter;
using XUIExample.Features.Showcase;
using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Players;

namespace XUIExample
{
    // The game's callbacks, each handed on to who needs it. ModuleLink and your features never see a callback you forget to forward here.
    public class XUIExampleMod : IHoldfastMod
    {
        private const string Tag = "[XUIExample] ";

        // Null on a client: everything this mod does runs on the server.
        private ModuleLink _xui;
        private GreeterFeature _greeter;
        private PlayerBook _players;

        // Declare everything here. The config lines and the first player both come after this callback.
        public void OnModLoaded(ModHandles handles, ModLoadReason reason)
        {
            if (!ModuleLink.IsServer(handles)) return;

            var info = new ModuleInfo("example", "Example", "1.0") { Support = "https://github.com/Ryannlt/XUI", ConfigPrefix = "XUIExample" };
            _xui = new ModuleLink(handles, info, text => Debug.Log(Tag + text));
            _players = new PlayerBook();
            _greeter = new GreeterFeature(_xui, _players);
            _ = new ShowcaseFeature(_xui, _players);
        }

        public void OnModUnloaded(ModUnloadReason reason)
        {
            _xui?.Dispose();
            _xui = null;
            _greeter = null;
            _players = null;
        }

        public void OnUpdateElapsedTime(float time)
        {
            _xui?.Tick(time);
            _greeter?.Tick(time);
        }

        public void PassConfigVariables(string[] value) => _xui?.OnConfig(value);

        public void OnRCCommand(int playerId, string input, string output, bool success) => _xui?.OnRc(playerId, input);

        public void OnServerModMessage(int playerId, uint modId, string messageName, byte[] data) => _xui?.OnMessage(playerId, modId, messageName, data);

        public void OnServerModSyncedSessionDataChanged(uint modId, string key, byte[] value) => _xui?.OnStoreChanged(modId, key);

        public void OnServerPlayerJoined(int playerId, PlayerPlatform platform, ulong steamId, string backendId, ServerPlayerDetails details) =>
            _players?.OnJoined(playerId, details.DisplayName, details.RegimentTag);

        public void OnPlayerSpawned(int playerId, GameObject playerObject, PlayerSpawnDetails details)
        {
            _players?.OnSpawned(playerId, details.Faction, details.PlayerClass);
            _greeter?.OnSpawned(playerId);
        }

        public void OnPlayerDisconnected(int playerId)
        {
            _xui?.OnPlayerLeft(playerId);
            _greeter?.OnLeft(playerId);
            _players?.OnLeft(playerId);
        }
    }
}
