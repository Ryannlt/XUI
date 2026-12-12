using System;
using System.Collections;
using System.Collections.Generic;
using Xui.Features.Panel;
using Xui.Features.Settings.Client;
using Xui.Features.Settings.View;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Panel.Client;

namespace Xui.Features.Settings
{
    // XUI's Settings tab (phase 6): the game's server variables by category, read with get and changed with one staged Apply.
    // On the server: the config lines heard while the map loads, the values, the rc admin set word and the tab. On a client: the tab's view.
    public sealed class SettingsFeature : IDisposable
    {
        public const string FavoritesName = "Favorites.Settings";
        private const int ReadsPerFrame = 20;
        private const float StaleSeconds = 1f;
        private const string GetCommand = "get ";

        private readonly ModContext _context;
        private readonly SettingsParts _parts;
        private readonly SettingsCommands _commands;
        private readonly SettingsPages _pages;

        public SettingsFeature(ModContext context)
        {
            _context = context;
            var index = SettingsIndex.FromCatalog();
            if (!context.IsServer)
            {
                ClientView(context, index);
                return;
            }

            _parts = Parts(context, index);
            _commands = new SettingsCommands(_parts);
            _pages = new SettingsPages(_parts.State, _parts.Access);
            context.Panel.AddPages(_pages);
            context.AdminWords.Add(new HandlerWord(SetLine.Usage, _commands.Set, context.Replies));
            context.ConsoleHeard += _parts.State.Hear;
            _commands.Applied += Resend;
            context.Routines.Start(ReadAfterLoad(), "Settings read");
        }

        public void Dispose()
        {
            if (_parts == null) return;

            _context.ConsoleHeard -= _parts.State.Hear;
            _commands.Applied -= Resend;
        }

        private static SettingsParts Parts(ModContext context, SettingsIndex index) => new()
        {
            Index = index, State = new SettingsState(index), Access = new SettingsAccess(context.Access, index), Console = context.Console, Players = context.Players,
            Log = context.Log.For("Settings"),
        };

        private static void ClientView(ModContext context, SettingsIndex index)
        {
            var favorites = new FavoriteList(context.Runtime.CreatePrefsStore(), FavoritesName);
            var presenter = new SettingsPresenter(context.Panel.Presenter, index, favorites);
            context.Panel.AddLayout(SettingsData.Layout, kit => new SettingsView(kit, presenter));
            context.Panel.AddLayout(SharedPlaces.ModSettingsLayout, kit => new ModSettingsView(kit, context.Panel.Presenter, new ModSettingsPresenter(context.Panel.Presenter)));
        }

        // The config's set lines for this rotation run before the first frame, so the window closes there.
        // Every value is then read a few per frame, and anything set later is read again within a second.
        private IEnumerator ReadAfterLoad()
        {
            yield return null;
            _parts.State.EndLoading();
            int count = 0;
            foreach (SettingSpec setting in _parts.Index.All)
            {
                Read(setting);
                if (++count % ReadsPerFrame == 0) yield return null;
            }
            _parts.State.IsRead = true;
            _parts.Log.Debug($"Read {count} settings; the config set {_parts.State.Config.Count}.");
            Resend();
            _context.Routines.Start(ReadStale(), "Settings stale");
        }

        private IEnumerator ReadStale()
        {
            while (true)
            {
                yield return Routines.Wait(StaleSeconds);
                if (_parts.State.Stale.Count == 0) continue;

                foreach (string name in new List<string>(_parts.State.Stale)) Read(_parts.Index.Find(name));
                Resend();
            }
        }

        // The per-side settings print nothing get can read, so XUI shows what it set itself.
        private void Read(SettingSpec setting)
        {
            if (SettingsState.IsPerSide(setting)) return;

            if (_parts.Console.TryExecute(GetCommand + setting.Name, out string output) && ConsoleText.TryReadGet(output, setting.Name, out string value)) _parts.State.Read(setting, value);
            else _parts.State.Read(setting, string.Empty);
        }

        private void Resend() => _context.Panel.Resend(_pages);
    }
}
