using System;
using System.Collections;
using System.Collections.Generic;
using Xui.Features.Access.Client;
using Xui.Features.Access.View;
using Xui.Features.Core;
using Xui.Features.Modules;
using Xui.Shared.Access;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Groups;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Storage;

namespace Xui.Features.Access
{
    // The groups below superadmin: kept in the XUI folder's cfgs beside the server, edited with rc admin group, user and superadmin and the Groups tab.
    public sealed class AccessFeature : IDisposable
    {
        private readonly AccessStore _store;
        private readonly ModContext _context;

        // On the server: the store, the rc words and the Groups page. On a client: the Groups tab's own view in XUI's window.
        // modules is XUI's registry of the modules it has found, whose commands the Groups tab offers; null on a client.
        public AccessFeature(ModContext context, ModuleRegistry modules)
        {
            _context = context;
            if (!context.IsServer)
            {
                var presenter = new GroupsPresenter(context.Panel.Presenter);
                context.Panel.AddLayout(GroupsData.Layout, (widgets, popup) => new GroupsView(widgets, popup, presenter));
                return;
            }

            var settings = new FallbackStore(() => CfgOrNone(context), context.Runtime.CreatePrefsStore(), context.Log.For("Access"));
            _store = new AccessStore(context.Access.Rules, settings, context.Log.For("Access"));
            var grants = new GrantCatalog(context.CommandRules, CommandsCatalog.Covers(), modules);
            Pages = new GroupsPages(_store, grants, context);
            AddSuperadminWord(context, new GroupWord(_store, grants, context.Replies));
            AddSuperadminWord(context, new UserWord(_store, context));
            AddSuperadminWord(context, new SuperadminWord(new SuperadminList(_store, context), context.Players, context.Replies));
            _store.Saved += OnSaved;
            context.Routines.Start(LoadNextFrame(), "Access load");
        }

        // Null on a client.
        public IPageSource Pages { get; }

        public void Dispose()
        {
            if (_store != null) _store.Saved -= OnSaved;
        }

        // The [ServerOnly] part hands over file access from its own OnModLoaded, which may come after this mod's.
        private IEnumerator LoadNextFrame()
        {
            yield return null;
            _store.Load();
        }

        private static void AddSuperadminWord(ModContext context, IConsoleCommand word) =>
            context.AdminWords.Add(new SuperadminOnly(word, context.Access, context.Replies));

        private static ISettingsStore CfgOrNone(ModContext context) => context.Runtime.ServerFiles is IServerFiles files ? new CfgStore(files, context.Log.For("Access")) : null;

        // A new value each time, even across map loads, which start this mod over.
        private void OnSaved() => _context.Networking?.SessionDataStore.SetValue(PanelWire.AccessVersionKey, PanelWire.Bytes(DateTime.UtcNow.Ticks.ToString()));
    }
}
