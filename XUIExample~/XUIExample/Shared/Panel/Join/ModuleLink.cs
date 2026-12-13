using System;
using System.Collections.Generic;
using Holdfast.Modding;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // Joins your mod to XUI. Make one on the server when the mod loads, declare your commands and settings, and forward the callbacks listed in AGENTS.md.
    // The join: learn the mod's own channel, announce it where XUI looks, find XUI, then listen on XUI's channel for what its players press.
    public sealed class ModuleLink : IDisposable
    {
        private const float PollSeconds = 1f;

        private readonly IModNetworking _networking;
        private readonly IModConsole _console;
        private readonly ModuleInfo _info;
        private readonly Action<string> _log;
        private readonly IMeeting _meeting;
        private readonly ModuleDeclarations _declared;
        private readonly OwnChannel _own;
        private readonly RcLines _rcLines = new();
        private readonly Dictionary<int, Viewer> _viewers = new();
        private Func<PlayerRights, List<PanelPage>> _tab;
        private uint _hostId;
        private bool _announced;
        private float _polledAt = float.MinValue;

        public ModuleLink(ModHandles handles, ModuleInfo info, Action<string> log)
            : this(handles, info, (log, new SceneMeeting(), id => IsOnServer(handles.ServerQueries, id)))
        {
        }

        public ModuleLink(ModHandles handles, ModuleInfo info, (Action<string> Log, IMeeting Meeting, Func<int, bool> IsHere) parts)
        {
            _networking = handles.Networking;
            _console = handles.Console;
            _info = info;
            _log = parts.Log;
            _meeting = parts.Meeting;
            _declared = new ModuleDeclarations(info, (_meeting.RightsOf, parts.IsHere), _log);
            _own = new OwnChannel(_networking);
        }

        // Only the server joins; XUI draws everything on the clients by itself.
        public static bool IsServer(ModHandles handles) => handles.ServerQueries != null && handles.ServerQueries.TryGetLocalIdentity(out QueryLocalIdentity identity) && identity.IsServer;

        // Who may change the settings: Granted when you don't say, or AdminsOnly.
        public ModuleAccess SettingsAccess
        {
            set => _declared.OpenSettingsTo(value);
        }

        public ModuleCommand Command(string name, string label, Action<CommandCall> run) => Command(new ModuleCommand(name, label, run));

        public ModuleCommand Command(ModuleCommand command) => _declared.Add(command);

        // A declared command as a row for a page of your own tab. It is a copy, so change it freely.
        public PanelEntry RowOf(ModuleCommand command) => command.Entry(_info.Key);

        public ModuleSetting Switch(string name, string label, bool start, string description) =>
            Setting(new PanelOption { Name = name, Label = label, Description = description, Type = OptionTypes.Flag, Value = start ? OptionReader.On : OptionReader.Off });

        public ModuleSetting Number(string name, string label, double start, Limits limits, string description) => Setting(ModuleCommand.Numbers(name, label, limits, (start, description)));

        public ModuleSetting Text(string name, string label, string start, string description) =>
            Setting(new PanelOption { Name = name, Label = label, Description = description, Type = OptionTypes.Text, Value = start });

        // A setting of any type the protocol has; its Value is what it starts at.
        public ModuleSetting Setting(PanelOption option) => _declared.Add(new ModuleSetting(option));

        // A tab of your own, for what doesn't fit a list of commands: your pages for a player with these rights, or none to hide the tab from them.
        // Its buttons run commands you declared, so they are checked like any other.
        public void Tab(Func<PlayerRights, List<PanelPage>> pages) => _tab = pages;

        // A private message on this player's screen.
        public void Tell(int playerId, string text) => _console.Execute($"serverAdmin privateMessage {playerId} {OneLine(text)}", out _, out _);

        // A message on every player's screen, in one command however many play.
        // The game's quietBroadcastMessage and quietPrivateMessage only reach other mods and show players nothing.
        public void TellAll(string text) => _console.Execute($"broadcast {OneLine(text)}", out _, out _);

        // For a console command you build yourself: the console reads ";" as the start of a new command and runs it as the server, so whatever a player typed has to lose its own first.
        public static string OneLine(string text) => text.Replace(";", ",").Replace("\n", " ").Replace("\r", " ");

        // Sends every open panel your pages again. Call it when something they show has changed.
        public void Refresh()
        {
            foreach (int playerId in new List<int>(_viewers.Keys)) Send(playerId);
        }

        public void Dispose() => _meeting.Withdraw();

        // GetConnectedPlayers leaves bots out, and a status is only there for someone who has spawned, so it takes both.
        private static bool IsOnServer(IServerModQueries queries, int playerId)
        {
            var players = new List<int>();
            queries.GetConnectedPlayers(players);
            return players.Contains(playerId) || queries.TryGetPlayerStatus(playerId, out _);
        }

        // Forward OnUpdateElapsedTime.
        public void Tick(float seconds)
        {
            if (Math.Abs(seconds - _polledAt) < PollSeconds) return;

            _polledAt = seconds;
            if (_hostId == 0) Join();
            else ResendChangedRights();
        }

        // Forward OnServerModSyncedSessionDataChanged.
        public void OnStoreChanged(uint modId, string key)
        {
            if (_own.TryLearn(modId, key)) _log($"This mod's channel is {modId}.");
        }

        // Forward OnPlayerDisconnected.
        public void OnPlayerLeft(int playerId) => _viewers.Remove(playerId);

        // Forward PassConfigVariables.
        public void OnConfig(string[] lines) => _declared.Configure(lines);

        // Forward OnRCCommand. The game only passes on an admin's rc, and the right to run it is checked all the same.
        public void OnRc(int playerId, string text)
        {
            string line = _rcLines.Next(playerId, text);
            if (!_declared.IsMine(line)) return;

            Run(playerId, line, true, out string answer);
            Tell(playerId, answer);
            Refresh();
        }

        // Forward OnServerModMessage. Everything in data comes from a client and may be forged.
        public void OnMessage(int playerId, uint modId, string name, byte[] data)
        {
            if (_hostId == 0 || modId != _hostId) return;

            if (name == PanelWire.Hello) Greet(playerId, PanelWire.Text(data));
            else if (name == PanelWire.Bye) _viewers.Remove(playerId);
            else if (name == PanelWire.Run && PanelWire.TryReadRun(data, out PanelRun run) && run.Module == _info.Key) RunFromPanel(playerId, run);
        }

        private void Join()
        {
            _own.Tick();
            if (_own.IsKnown && !_announced)
            {
                _announced = true;
                _networking.SessionDataStore.SetValue(PanelWire.ManifestKey, PanelWire.Bytes(_declared.Manifest().Write()));
                _meeting.Announce(Rendezvous.ModuleEntry(_info.Key, _own.Id));
            }
            if (!_announced || !_meeting.TryFindHost(out uint hostId)) return;

            _hostId = hostId;
            _networking.RegisterModMessageListener(hostId);
            _log($"Joined XUI on channel {hostId} as '{_info.Key}'.");
        }

        private void Greet(int playerId, string hello)
        {
            _viewers[playerId] = new Viewer { Hello = hello };
            Send(playerId);
        }

        private void RunFromPanel(int playerId, PanelRun run)
        {
            var answers = new List<string>();
            bool ran = true;
            foreach (string line in ModuleDeclarations.Lines(_info.Key, run.Command))
            {
                ran &= Run(playerId, line, false, out string answer);
                answers.Add(answer);
            }
            _networking.SendModMessageToPlayer(playerId, PanelWire.Reply, PanelWire.WriteReply(run.Seq, ran, string.Join(" ", answers)));
            Refresh();
        }

        // An exception in your method stays here, so one bad command can't stop the rest of the mod.
        private bool Run(int playerId, string line, bool asked, out string answer)
        {
            try
            {
                bool ran = _declared.Run(playerId, line, asked, out answer);
                _log($"Player {playerId}: '{line}' {(ran ? "ran" : "refused")}: {answer}");
                return ran;
            }
            catch (Exception e)
            {
                _log($"'{line}' from player {playerId} failed: {e}");
                answer = $"{_info.Title} hit an error. The server log has the details.";
                return false;
            }
        }

        // A group change or an rc login opens and closes pages without the player asking.
        private void ResendChangedRights()
        {
            foreach (int playerId in new List<int>(_viewers.Keys))
            {
                if (_viewers[playerId].Rights != _meeting.RightsOf(playerId).Write(playerId)) Send(playerId);
            }
        }

        private void Send(int playerId)
        {
            Viewer viewer = _viewers[playerId];
            PlayerRights rights = _meeting.RightsOf(playerId);
            viewer.Rights = rights.Write(playerId);
            foreach (PanelPage page in Compat.CanRead(viewer.Hello) ? PagesFor(rights) : TooOld(viewer.Hello))
            {
                foreach ((string name, byte[] data) in PanelWire.PageMessages(PanelCodec.Write(page)))
                {
                    if (_networking.SendModMessageToPlayer(playerId, name, data)) continue;

                    _log($"The {page.Tab} page could not be sent to player {playerId} ({data.Length} bytes in one message).");
                    return;
                }
            }
        }

        private List<PanelPage> PagesFor(PlayerRights rights)
        {
            List<PanelPage> pages = _declared.Pills(rights);
            if (_tab == null) return pages;

            List<PanelPage> tab = _tab(rights);
            for (int i = 0; i < tab.Count; i++)
            {
                tab[i].PageIndex = i;
                tab[i].PageCount = tab.Count;
                pages.Add(InTab(tab[i]));
            }
            if (tab.Count == 0) pages.Add(InTab(new PanelPage { Denied = true }));
            return pages;
        }

        private PanelPage InTab(PanelPage page)
        {
            page.Module = _info.Key;
            page.Tab = _info.Title;
            page.Icon = _info.Title.Substring(0, 1);
            return page;
        }

        private List<PanelPage> TooOld(string hello) => new()
        {
            InTab(new PanelPage { Page = _info.Title, Empty = $"{_info.Title} needs a newer XUI. It uses protocol {Compat.Text} and this server has {hello}." }),
        };

        private sealed class Viewer
        {
            public string Hello { get; set; } = string.Empty;

            // The rights the pages were last built for.
            public string Rights { get; set; } = string.Empty;
        }
    }
}
