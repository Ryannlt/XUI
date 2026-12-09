using System;
using System.Collections;
using Xui.Features.Access;
using Xui.Features.Bans.Client;
using Xui.Features.Bans.View;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Players;

namespace Xui.Features.Bans
{
    // XUI's own bans, mutes, warnings and record (phase 4), modeled on ULib's bans: its own list in the XUI folder, permanent bans mirrored into the game's.
    // On the server: the store, enforcement, the rc admin words and the Bans tab. On a client: the tab's view.
    public sealed class BansFeature : IDisposable
    {
        private const float ResendSeconds = 1f;
        private const float DefaultsWaitSeconds = 1f;
        private const int DefaultsTries = 30;

        private readonly ModContext _context;
        private readonly AccessStore _access;
        private readonly BansParts _parts;
        private readonly BanEnforcer _enforcer;
        private readonly BansPages _pages;
        private readonly BansPresenter _presenter;
        private string _gameListPath;
        private bool _dirty;

        public BansFeature(ModContext context, AccessFeature access)
        {
            _context = context;
            _access = access.Store;
            if (!context.IsServer)
            {
                _presenter = ClientView(context);
                return;
            }

            _parts = Parts(context, access.Listed);
            _enforcer = new BanEnforcer(_parts);
            _pages = new BansPages(_parts);
            context.Panel.AddPages(_pages);
            AddWords();
            Subscribe();
            context.Routines.Start(LoadNextFrame(), "Bans load");
            context.Routines.Start(ResendWhenChanged(), "Bans resend");
        }

        public void Dispose()
        {
            if (_presenter != null) _context.Panel.FormAsked -= _presenter.OpenFromPlayers;
            if (_parts == null) return;

            _parts.Store.Changed -= OnStoreChanged;
            _parts.GameList.Read -= MarkChanged;
            _context.AdminActed -= OnAdminPlayerAction;
            _context.Panel.Runner.Ran -= OnPanelRun;
            _context.Players.PlayerJoined -= OnJoined;
            _context.Players.IdFreed -= OnIdFreed;
            _enforcer.Dispose();
            _parts.Recent.Dispose();
        }

        private static BansPresenter ClientView(ModContext context)
        {
            var presenter = new BansPresenter(context.Panel.Presenter);
            context.Panel.AddLayout(BansData.Layout, (widgets, popup) => new BansView(new BansCells(widgets, popup), presenter));
            context.Panel.FormAsked += presenter.OpenFromPlayers;
            return presenter;
        }

        private static BansParts Parts(ModContext context, ListedAdmins listed)
        {
            ModLog log = context.Log.For("Bans");
            var store = new BanStore(AccessFeature.SettingsStore(context, log), log);
            var parts = new BansParts
            {
                Context = context, Store = store, Rights = new BanAccess(context.Panel.Access, context, listed),
                GameList = new GameBanList(context, () => store.Book.Rules.GameList, log), Recent = new RecentPlayers(context.Players, context.Clock),
            };
            parts.Recorder = new Recorder(parts);
            return parts;
        }

        private void AddWords()
        {
            var sanctions = new Sanctions(_parts);
            var lifts = new SanctionLifts(_parts);
            sanctions.MutesChanged += _enforcer.OnMutesChanged;
            lifts.MutesLifted += _enforcer.OnMutesLifted;
            var commands = new BanCommands(_parts, sanctions, lifts);
            Add("warn <id|ags> <reason>", commands.Warn);
            Add("kick <id|ags> <reason>", commands.Kick);
            Add("mute <id|ags> <chat|voice|both> <length> <reason>", commands.Mute);
            Add("ban <id|ags> <length> <reason>", commands.Ban);
            Add("unban <ags>", commands.Unban);
            Add("unmute <ags> [chat|voice|both]", commands.Unmute);
            Add("unwarn <ags> <number>", commands.Unwarn);
            Add("bans [set <rule> <value>]", commands.Bans);
            Add("record <id|ags>", commands.Record);
        }

        private void Add(string usage, Func<int, string[], WordReply> run) => _context.AdminWords.Add(new HandlerWord(usage, run, _context.Replies));

        private void Subscribe()
        {
            _parts.Store.Changed += OnStoreChanged;
            _parts.GameList.Read += MarkChanged;
            _context.AdminActed += OnAdminPlayerAction;
            _context.Panel.Runner.Ran += OnPanelRun;
            _context.Players.PlayerJoined += OnJoined;
            _context.Players.IdFreed += OnIdFreed;
        }

        // The [ServerOnly] part hands over file access from its own OnModLoaded, which may come after this mod's.
        private IEnumerator LoadNextFrame()
        {
            yield return null;
            _parts.Store.Load(_context.Clock.UtcNow);
            _context.Routines.Start(GiveDefaultsOnce(), "Bans defaults");
        }

        // The first run with bans gives the seeded moderator group its Bans grants, once the groups are read too.
        private IEnumerator GiveDefaultsOnce()
        {
            for (int i = 0; i < DefaultsTries && !(_parts.Store.IsLoaded && _access.IsLoaded); i++) yield return Routines.Wait(DefaultsWaitSeconds);
            if (_parts.Store.WasFresh && _access.IsLoaded) _access.TryEdit(BanDefaults.TryApply, out _);
        }

        private IEnumerator ResendWhenChanged()
        {
            while (true)
            {
                yield return Routines.Wait(ResendSeconds);
                if (!_dirty) continue;

                _dirty = false;
                _context.Panel.Resend(_pages);
            }
        }

        private void OnStoreChanged()
        {
            MarkChanged();
            string path = _parts.Store.Book.Rules.GameList;
            if (path == _gameListPath) return;

            _gameListPath = path;
            _parts.GameList.Refresh();
        }

        private void OnAdminPlayerAction(int victimId, int adminId, string action, string reason)
        {
            _parts.Recorder.OnAdminPlayerAction(victimId, adminId, action, reason);
            MarkChanged();
        }

        private void OnPanelRun(int actorId, string command)
        {
            _parts.Recorder.OnPanelRun(actorId, command);
            MarkChanged();
        }

        private void OnJoined(Player player) => MarkChanged();

        private void OnIdFreed(int playerId) => MarkChanged();

        private void MarkChanged() => _dirty = true;
    }
}
