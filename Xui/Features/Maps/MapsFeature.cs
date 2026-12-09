using System;
using System.Collections;
using Xui.Features.Logs;
using Xui.Features.Maps.Client;
using Xui.Features.Maps.View;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Logging;

namespace Xui.Features.Maps
{
    public sealed class MapsFeature : IDisposable
    {
        private const float WaitSeconds = 1f;
        private const int WaitTries = 30;

        private readonly ModContext _context;
        private readonly LogsFeature _logs;
        private readonly MapsState _state = new();
        private readonly RotationMemory _memory;
        private readonly MapsCommands _commands;
        private readonly MapsPages _pages;
        private readonly ModLog _log;
        private bool _isPlacedThisMap;
        private float? _roundEndedAt;
        private Routine _queueRun;

        public MapsFeature(ModContext context, LogsFeature logs)
        {
            _context = context;
            if (!context.IsServer)
            {
                ClientView(context);
                return;
            }

            _logs = logs;
            _log = context.Log.For("Maps");
            _memory = new RotationMemory(context.Runtime.CreatePrefsStore());
            var access = new MapsAccess(context.Panel.Access);
            _commands = new MapsCommands(_state, access, (context.Console, context.Players, _log));
            _pages = new MapsPages(_state, access);
            context.Panel.AddPages(_pages);
            context.AdminWords.Add(new HandlerWord(MapsCommands.Usage, _commands.Maps, context.Replies));
            Subscribe();
            context.Routines.Start(ReadWhenReady(), "Maps read");
        }

        public void Dispose()
        {
            if (_commands == null) return;

            _context.ConsoleHeard -= OnHeard;
            _context.Feed.RoundEnded -= OnRoundEnded;
            _context.Round.RoundStarted -= OnRoundStarted;
            _commands.Changed -= Resend;
            _commands.Changed -= StartQueue;
        }

        private void Subscribe()
        {
            _context.ConsoleHeard += OnHeard;
            _context.Feed.RoundEnded += OnRoundEnded;
            _context.Round.RoundStarted += OnRoundStarted;
            _commands.Changed += Resend;
            _commands.Changed += StartQueue;
        }

        private static void ClientView(ModContext context)
        {
            var presenter = new MapsPresenter(context.Panel.Presenter);
            var pictures = new MapPictures(context.Log.For("Maps"));
            context.Panel.AddLayout(MapsData.Layout, (widgets, popup) => new MapsView(new MapsCells(widgets, popup, pictures), presenter));
        }

        // The config name comes with Logs' rules, and the file reads with the [ServerOnly] part, either of which may load after this mod.
        private IEnumerator ReadWhenReady()
        {
            _memory.Load(Place);
            for (int i = 0; i < WaitTries && !(_logs.IsHostConfigKnown && _context.Runtime.ServerFiles != null); i++) yield return Routines.Wait(WaitSeconds);

            string name = _logs.HostConfig;
            if (name.Length == 0 || _context.Runtime.ServerFiles == null)
            {
                _state.Status = ConfigStatus.NoName;
                if (_context.Runtime.ServerFiles == null) _log.Warning("XUI's server part never gave file access, so the Maps tab can't read the config.");
                else _log.Info("No host config name in Logs > Setup or XUI:LogsHostConfig, so the Maps tab can't list the rotations.");
                Resend();
                yield break;
            }
            new RotationSource(_context.Runtime.ServerFiles).Read(name, OnRead);
        }

        private void OnRead(ConfigRead read)
        {
            _state.Status = read.Config == null ? ConfigStatus.NotFound : ConfigStatus.Found;
            if (read.Config != null)
            {
                _state.Config = read.Config;
                _state.FileName = read.Path.Substring(read.Path.LastIndexOf('/') + 1);
                Report(read);
            }
            else _log.Warning($"Found no server config named {_logs.HostConfig}, so the Maps tab can't list the rotations.");
            Place();
            Resend();
        }

        private void Report(ConfigRead read)
        {
            _log.Info($"Read {read.Config.Rotations.Count} rotations from {read.Path}.");
            foreach (string missing in read.Config.MissingImports) _log.Warning($"The config imports {missing}, which XUI couldn't read, so the list may be short.");
            foreach (MapRotation rotation in read.Config.Rotations)
            {
                if (MapNames.Resolve(rotation.Map).Length == 0) _log.Warning($"Rotation {rotation.Number} names a map this server can't load: {rotation.Map}.");
            }
        }

        private void OnRoundStarted(Xui.Shared.Rounds.RoundInfo round)
        {
            Place();
            Resend();
        }

        // Which rotation is playing, once the config, the memory and the round's map are all known; worked out once per map, since it moves the memory on.
        private void Place()
        {
            string map = _context.Round.Current.MapName;
            if (_isPlacedThisMap || _state.Status != ConfigStatus.Found || !_memory.IsLoaded || map.Length == 0) return;

            _isPlacedThisMap = true;
            int expected = _memory.Expected;
            _state.LoadedMap = map;
            _state.Last = _memory.Last;
            _state.IsByGame = expected == RotationMemory.ByGame;
            _state.Current = _state.IsByGame ? 0 : CurrentRotation.Find(_state.Config.Rotations, (map, _context.Round.Current.GameMode.ToString()), (expected, _state.Last));
            _memory.Saw(_state.Current);
            _log.Debug($"{map} is rotation {_state.Current} (expected {expected}, last {_state.Last}).");
        }

        private void OnHeard(string input)
        {
            MapChange change = MapChangeText.Read(input, out int number);
            if (change == MapChange.Rotation) _memory.Expect(number);
            else if (change == MapChange.Game) _memory.Expect(RotationMemory.ByGame);
        }

        private void OnRoundEnded(string winner, string reason)
        {
            _roundEndedAt = _context.Clock.GameSeconds;
            StartQueue();
        }

        // A rotation queued during the results screen runs in what is left of it, at once if the usual moment has passed.
        private void StartQueue()
        {
            if (_state.Queued == null || !_roundEndedAt.HasValue || (_queueRun != null && !_queueRun.IsFinished)) return;

            float waited = _context.Clock.GameSeconds - _roundEndedAt.Value;
            _queueRun = _context.Routines.Start(RunQueued(Math.Max(0f, MapsRules.QueueDelay(_context.Round.Current.GameMode.ToString()) - waited)), "Maps queue");
        }

        private IEnumerator RunQueued(float delay)
        {
            yield return Routines.Wait(delay);
            if (_state.Queued == null) yield break;

            string command = MapChangeText.Rotation(_state.Queued);
            _memory.Expect(_state.Queued.Number);
            if (_context.Console.Execute(command)) _log.Info($"Ran the queued {command}.");
            else _log.Warning($"The game refused the queued {command}.");
        }

        private void Resend() => _context.Panel.Resend(_pages);
    }
}
