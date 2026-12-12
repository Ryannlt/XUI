using System;
using Holdfast.Modding;
using Xui.Features.Core;
using Xui.Shared.Logging;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Panel
{
    // XUI's client half: learns the modules from the store, listens on their channels, and carries the presenter's requests to the servers.
    // Every request goes on XUI's own channel; each module's server hears it there and answers on its own.
    public sealed class PanelClient : IPanelChannel, IPanelHost, IDisposable
    {
        private const string QuietUnlock = "rc admin menu";
        private const string Prefix = "Xui";
        private const string CommandFavorites = "Favorites.Commands";

        private readonly ModContext _context;
        private readonly IModNetworking _networking;
        private readonly ModLog _log;
        private readonly PanelPresenter _presenter;
        private readonly PanelWindow _window;
        private readonly PanelHotkey _hotkey;
        private readonly ModuleChannels _channels = new();
        private readonly PageParts _parts = new();

        public PanelClient(ModContext context)
        {
            _context = context;
            _networking = context.Networking;
            _log = context.Log.For("Panel");
            _presenter = new PanelPresenter(this, context.Clock);
            _presenter.UseFavorites(new FavoriteList(context.Runtime.CreatePrefsStore(), CommandFavorites), CorePages.Module, SharedPlaces.CommandsTab);
            _window = new PanelWindow(_presenter, this, Prefix);
            _hotkey = new PanelHotkey(context.ClientQueries);
            context.FrameTicked += OnFrame;
        }

        public void Dispose()
        {
            _context.FrameTicked -= OnFrame;
            _window.Dispose();
        }

        public PanelPresenter Presenter => _presenter;

        public void AddLayout(string layout, Func<UiKit, ILayoutView> make) => _window.AddLayout(layout, make);

        public void SendHello() => _networking.SendModMessageToServer(PanelWire.Hello, PanelWire.Bytes(Compat.Text));

        public void SendBye() => _networking.SendModMessageToServer(PanelWire.Bye, Array.Empty<byte>());

        public bool SendRun(string module, int seq, string command)
        {
            byte[] data = PanelWire.WriteRun(module, seq, command);
            return data.Length <= PanelWire.MaxRunBytes && _networking.SendModMessageToServer(PanelWire.Run, data);
        }

        public IClientModQueries Queries => _context.ClientQueries;

        public IModHud Hud => _context.Hud;

        public void RunConsole(string command) => _context.Console.Execute(command, logResult: false);

        public void Unlock() => RunConsole(QuietUnlock);

        public void OnMessage(uint modId, string messageName, byte[] data)
        {
            if (messageName == PanelWire.Page) ReadPage(modId, PanelWire.Text(data));
            else if (messageName == PanelWire.PagePart && _parts.TryAdd(modId, data, out string json)) ReadPage(modId, json);
            else if (messageName == PanelWire.Reply && PanelWire.TryReadReply(data, out PanelReply reply)) _presenter.OnReply(reply.Seq, reply.Ok, reply.Text);
        }

        public void OnStoreChanged(string key, byte[] value)
        {
            if (key != PanelWire.ModulesKey || value == null) return;

            foreach (string line in PanelWire.Text(value).Split('\n'))
            {
                int split = line.IndexOf('=');
                if (split > 0 && uint.TryParse(line.Substring(split + 1), out uint id) && _channels.TryLearn(id, line.Substring(0, split))) Listen(line.Substring(0, split), id);
            }
        }

        private void Listen(string module, uint id)
        {
            _networking.RegisterModMessageListener(id);
            _log.Info($"Listening to module {module} on channel {id}.");
            if (_presenter.IsOpen) SendHello();
        }

        private void ReadPage(uint modId, string json)
        {
            string owner = _channels.OwnerOf(modId);
            if (!PanelCodec.TryRead(json, out PanelPage page)) _log.Warning($"A panel page from {owner} could not be read and was skipped.");
            else if (!_channels.MaySend(modId, page)) _log.Warning($"A panel page from {owner} says it is {page.Module}'s and was skipped.");
            else
            {
                if (SharedPlaces.IsPlaced(page)) LearnManifest(modId, page.Module);
                _presenter.OnPage(page);
            }
        }

        private void LearnManifest(uint modId, string module)
        {
            if (!_networking.SessionDataStore.TryGetValue(modId, PanelWire.ManifestKey, out byte[] value)) return;
            if (ModuleManifest.TryRead(PanelWire.Text(value), out ModuleManifest manifest)) _presenter.Book.Learn(module, manifest);
        }

        private void OnFrame()
        {
            if (_hotkey.KeyPressedThisFrame()) _presenter.Toggle();
            if (_hotkey.PadHeldLongEnough() && !_presenter.IsOpen) _presenter.Open();
            _presenter.Tick();
            _window.Step();
        }
    }
}
