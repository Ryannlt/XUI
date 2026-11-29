using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Holdfast.Modding;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Modules
{
    // XUI's server half announces itself in the scene and collects the modules that announce there, then tells every client their ids through the store.
    // Ids are public facts, so the store is the right channel; pages and replies never go there.
    public sealed class ModuleRegistry : IDisposable
    {
        private const float PollSeconds = 1f;

        private readonly IModNetworking _networking;
        private readonly ModLog _log;
        private readonly OwnChannel _own;
        private readonly Rendezvous _rendezvous = new();
        private readonly Dictionary<string, uint> _modules = new(StringComparer.OrdinalIgnoreCase);
        private bool _announced;

        public ModuleRegistry(IModNetworking networking, Routines routines, ModLog log)
        {
            _networking = networking;
            _log = log;
            _own = new OwnChannel(networking);
            routines.Start(Poll(), "module discovery");
        }

        public IReadOnlyDictionary<string, uint> Modules => _modules;

        // The rc command names the module wrote to its own store; empty until it has.
        public List<string> CommandsOf(string module)
        {
            var names = new List<string>();
            if (!_modules.TryGetValue(module, out uint id) || !_networking.SessionDataStore.TryGetValue(id, PanelWire.CommandsKey, out byte[] value)) return names;

            foreach (string name in PanelWire.Text(value).Split('\n'))
            {
                if (name.Length > 0) names.Add(name);
            }
            return names;
        }

        public void Dispose() => _rendezvous.Withdraw();

        public void OnStoreChanged(uint modId, string key)
        {
            if (_own.TryLearn(modId, key)) _log.Info($"XUI's channel is {modId}.");
        }

        private IEnumerator Poll()
        {
            while (true)
            {
                _own.Tick();
                if (_own.IsKnown && !_announced) Announce();
                if (_announced) _rendezvous.ForEachModule(Add);
                yield return Routines.Wait(PollSeconds);
            }
        }

        private void Announce()
        {
            _announced = true;
            _rendezvous.Announce(Rendezvous.HostEntry(_own.Id));
        }

        private void Add(string key, uint id)
        {
            if (_modules.TryGetValue(key, out uint known) && known == id) return;

            _modules[key] = id;
            _log.Info($"Module {key} joined the panel on channel {id}.");
            _networking.SessionDataStore.SetValue(PanelWire.ModulesKey, Encoding.UTF8.GetBytes(Describe()));
        }

        private string Describe()
        {
            var text = new StringBuilder();
            foreach (KeyValuePair<string, uint> module in _modules) text.Append(module.Key).Append('=').Append(module.Value).Append('\n');
            return text.ToString();
        }
    }
}
