using System;
using UnityEngine;
using Xui.Features.Appearance.Client;
using Xui.Features.Appearance.View;

namespace Xui.Features.Appearance
{
    // XUI's look, picked by each player for themselves (phase 14): client only, kept in that player's PlayerPrefs.
    // The server's only part is Settings' Appearance section, which SettingsPages sends to everyone.
    public sealed class AppearanceFeature : IDisposable
    {
        private const int LeftButton = 0;

        private readonly ModContext _context;
        private readonly AppearancePresenter _presenter;

        public AppearanceFeature(ModContext context)
        {
            _context = context;
            if (context.IsServer) return;

            _presenter = new AppearancePresenter(context.Panel.Presenter, context.Runtime.CreatePrefsStore(), (context.Clock, () => Input.GetMouseButton(LeftButton)));
            context.Panel.AddLayout(AppearanceView.Layout, kit => new AppearanceView(kit, _presenter));
            context.FrameTicked += _presenter.Tick;
            _presenter.Load();
        }

        public void Dispose()
        {
            if (_presenter != null) _context.FrameTicked -= _presenter.Tick;
        }
    }
}
