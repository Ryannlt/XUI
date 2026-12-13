using System;
using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Features.Access;
using Xui.Features.Appearance;
using Xui.Features.Bans;
using Xui.Features.Combat;
using Xui.Features.Core;
using Xui.Features.KeyHint;
using Xui.Features.Logs;
using Xui.Features.Maps;
using Xui.Features.Panel;
using Xui.Features.Players;
using Xui.Features.Settings;
using Xui.Features.Status;
using Xui.Shared;
using Xui.Shared.Access;
using Xui.Shared.Commands;
using Xui.Shared.Config;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Panel;
using Xui.Shared.Players;
using Xui.Shared.Rounds;
using Xui.Shared.Runtime;
using Xui.Shared.Settings;

namespace Xui
{
    // Nothing outlives the mod instance, so nothing leaks across a map change.
    // What needs the engine comes from the runtime, so the unit tests can build this whole context with their own.
    public sealed class ModContext : IDisposable
    {
        private const string ConfigPrefix = "XUI";
        private const string AdminCommand = "admin";

        private readonly List<IDisposable> _features = new();

        public ModContext(ModHandles handles, IRuntime runtime, GameSide side)
        {
            Log = new ModLog("Xui", runtime.CreateLogSink());
            Clock = runtime.CreateClock();
            IsServer = side == GameSide.Server;
            Runtime = runtime;
            Networking = handles.Networking;
            ClientQueries = handles.ClientQueries;
            Hud = handles.Hud;
            Console = new GameConsole(handles.Console, Log, Clock);
            Replies = new Replies(Console, handles.Networking, Log);
            Routines = new Routines(Log, Clock);
            Queries = new PlayerQueries(handles.ServerQueries);
            PlayerControl = handles.Player;
            Combat = handles.Combat;
            Round = new RoundTracker();
            Feed = new GameFeed();
            Players = new PlayerRegistry(Round, Queries, Log);
            Admins = new AdminRegistry(Players, Log);
            AdminFeed = new AdminFeed(Console, Players);
            Access = new AccessGate(Admins, Players, new AccessRules());
            CommandRules = new CommandRules(CommandsCatalog.Rules(), CommandsCatalog.Slots());
            Factions = new FactionResolver(Round, Log);
            Settings = new SettingsRegistry(Log);
            Commands = new CommandRouter(Replies, Admins, Log);
            AdminWords = new WordCommand(AdminCommand);
            Config = new ConfigRouter(ConfigPrefix, Log);

            BuildFeatures();
            LogSide(side);
        }

        public bool IsServer { get; }

        public IRuntime Runtime { get; }

        // The panel's own channel. Other code reaches clients through Replies.
        public IModNetworking Networking { get; }

        // Null on a server.
        public IClientModQueries ClientQueries { get; }

        // The game's HUD sprites, on clients only; null on a server and in tests.
        public IModHud Hud { get; }

        public PanelFeature Panel { get; private set; }

        // Raised every frame on both sides, after the routines step, for work that has to read input or move the panel.
        public event Action FrameTicked;

        // The game's report of an admin action on a player, server side: victim id, admin id (-1 for the server or a mod), the ServerAdminAction's name, and its reason.
        public event Action<int, int, string, string> AdminActed;

        // Every console command the server ran that worked, from the config, an rc or a mod, as typed.
        public event Action<string> ConsoleHeard;

        public ModLog Log { get; }

        public IClock Clock { get; }

        public GameConsole Console { get; }

        public Replies Replies { get; }

        public Routines Routines { get; }

        public PlayerQueries Queries { get; }

        // The game's player handle for moves the console can't make; null in unit tests.
        public IModPlayer PlayerControl { get; }

        // Null on a client.
        public IModCombat Combat { get; }

        public RoundTracker Round { get; }

        // Callbacks only the logs read: kills with their reason, hurts, chat, melee, rc use, round ends.
        public GameFeed Feed { get; }

        public PlayerRegistry Players { get; }

        public AdminRegistry Admins { get; }

        public AdminFeed AdminFeed { get; }

        public AccessGate Access { get; }

        public CommandRules CommandRules { get; }

        public FactionResolver Factions { get; }

        public SettingsRegistry Settings { get; }

        public CommandRouter Commands { get; }

        public RcLines TypedRc { get; } = new();

        public WordCommand AdminWords { get; }

        public ConfigRouter Config { get; }

        public void Dispose()
        {
            Routines.StopAll();
            for (int i = _features.Count - 1; i >= 0; i--) _features[i].Dispose();
            _features.Clear();
            Admins.Dispose();
            Players.Dispose();
        }

        private void BuildFeatures()
        {
            Commands.Register(new GetCommand(Settings));
            Commands.Register(new SetCommand(Settings));
            Commands.Register(AdminWords);
            Settings.Register(new DebugLoggingSetting(Log, Replies));
            Config.Register(new DebugLoggingVariable(Log));
            _features.Add(new StatusFeature(this));
            Panel = new PanelFeature(this);
            _features.Add(Panel);
            _features.Add(new PlayersFeature(this));
            _features.Add(new CombatFeature(this));
            var access = new AccessFeature(this, Panel.Modules);
            _features.Add(access);
            if (IsServer) Panel.AddPages(access.Pages);
            _features.Add(new BansFeature(this, access));
            var logs = new LogsFeature(this, access.Store);
            _features.Add(logs);
            _features.Add(new SettingsFeature(this));
            _features.Add(new AppearanceFeature(this));
            _features.Add(new KeyHintFeature(this));
            _features.Add(new MapsFeature(this, logs));
        }

        public void OnAdminPlayerAction(int victimId, int adminId, string action, string reason) => AdminActed?.Invoke(victimId, adminId, action, reason);

        public void OnConsoleCommand(string input) => ConsoleHeard?.Invoke(input);

        public void Tick()
        {
            Routines.Tick();
            FrameTicked?.Invoke();
        }

        private void LogSide(GameSide side)
        {
            if (side == GameSide.Unknown) Log.Error("The game did not say which side this is, so XUI stays client side.");
            else Log.Info($"XUI {XuiVersion.Text} is running on {(IsServer ? "the server" : "a client")}.");
        }
    }
}
