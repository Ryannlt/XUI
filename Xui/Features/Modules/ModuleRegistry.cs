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
        private const char PartSeparator = ';';

        private readonly IModNetworking _networking;
        private readonly ModLog _log;
        private readonly OwnChannel _own;
        private readonly Rendezvous _rendezvous = new();
        private readonly ModuleBook _book = new();
        private bool _announced;

        public ModuleRegistry(IModNetworking networking, Routines routines, ModLog log)
        {
            _networking = networking;
            _log = log;
            _own = new OwnChannel(networking);
            routines.Start(Poll(), "module discovery");
        }

        public IReadOnlyDictionary<string, uint> Modules => _book.Ids;

        // What the module says about itself, or null when it wrote no manifest, as a module from before 2.2.
        public ModuleManifest ManifestOf(string module) =>
            TryReadStore(module, PanelWire.ManifestKey, out string text) && ModuleManifest.TryRead(text, out ModuleManifest manifest) ? manifest : null;

        // The name players know the module by; its key in capitals until it has said.
        public string TitleOf(string module)
        {
            string title = ManifestOf(module)?.Title;
            return string.IsNullOrEmpty(title) ? module.ToUpperInvariant() : title;
        }

        // Whether everything in a run is open to every player; each part's second word names its command, as in "example greet 12".
        public bool IsForEveryone(string module, string run)
        {
            ModuleManifest manifest = ManifestOf(module);
            return manifest != null && Array.TrueForAll(run.Split(PartSeparator), part => IsForEveryone(manifest, part.Trim().Split(' ')));
        }

        private static bool IsForEveryone(ModuleManifest manifest, string[] words) => words.Length > 1 && manifest.Find(words[1])?.Access == ModuleAccess.Everyone;

        // The rc command names the module wrote to its own store; empty until it has.
        public List<string> CommandsOf(string module)
        {
            var names = new List<string>();
            if (!TryReadStore(module, PanelWire.CommandsKey, out string text)) return names;

            foreach (string name in text.Split('\n'))
            {
                if (name.Length > 0) names.Add(name);
            }
            return names;
        }

        private bool TryReadStore(string module, string key, out string text)
        {
            text = string.Empty;
            if (!_book.Ids.TryGetValue(module, out uint id) || !_networking.SessionDataStore.TryGetValue(id, key, out byte[] value)) return false;

            text = PanelWire.Text(value);
            return true;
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
                if (_announced) _rendezvous.ForEachModule(OnFound);
                yield return Routines.Wait(PollSeconds);
            }
        }

        private void Announce()
        {
            _announced = true;
            _rendezvous.Announce(Rendezvous.HostEntry(_own.Id));
        }

        // Called again every second for every module still announced.
        public void OnFound(string key, uint id)
        {
            if (!_book.TryTake(key, id, out string problem))
            {
                if (problem.Length > 0) _log.Warning(problem);
                return;
            }

            _log.Info($"Module {key} joined the panel on channel {id}.");
            _networking.SessionDataStore.SetValue(PanelWire.ModulesKey, Encoding.UTF8.GetBytes(Describe()));
        }

        private string Describe()
        {
            var text = new StringBuilder();
            foreach (KeyValuePair<string, uint> module in _book.Ids) text.Append(module.Key).Append('=').Append(module.Value).Append('\n');
            return text.ToString();
        }
    }
}
