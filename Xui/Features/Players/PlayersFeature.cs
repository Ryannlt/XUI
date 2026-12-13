using System;
using System.Collections;
using Xui.Features.Core;
using Xui.Features.Players.Client;
using Xui.Features.Players.Moves;
using Xui.Features.Players.View;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Players
{
    public sealed class PlayersFeature : IDisposable
    {
        private const float ResendSeconds = 1f;

        private readonly ModContext _context;
        private readonly PlayersPages _pages;
        private readonly PlayerMoves _moves;
        private readonly RosterPresenter _roster;
        private bool _changed;

        public PlayersFeature(ModContext context)
        {
            _context = context;
            if (!context.IsServer)
            {
                _roster = new RosterPresenter(context.Panel.Presenter);
                _roster.FormAsked += context.Panel.AskForm;
                context.Panel.AddLayout(RosterData.Layout, kit => new RosterView(kit, _roster));
                return;
            }

            CoreAccess access = context.Panel.Access;
            _pages = new PlayersPages(context.Players, access);
            context.Panel.AddPages(_pages);
            _moves = new PlayerMoves(context, access);
            context.AdminWords.Add(new MoveWord(PlayerMoves.ToRegimentWord, _moves.ToRegiment, context.Replies));
            context.AdminWords.Add(new MoveWord(PlayerMoves.ReturnWord, _moves.Return, context.Replies));
            Subscribe();
            context.Routines.Start(ResendWhenChanged(), "Players resend");
        }

        public void Dispose()
        {
            if (_roster != null) _roster.FormAsked -= _context.Panel.AskForm;
            if (_moves == null) return;

            _context.Players.PlayerSpawned -= OnChanged;
            _context.Players.PlayerDied -= OnChanged;
            _context.Players.PlayerLeft -= OnChanged;
            _context.Panel.Runner.Running -= _moves.NoteTeleport;
            _context.Players.IdFreed -= _moves.Forget;
        }

        private void Subscribe()
        {
            _context.Players.PlayerSpawned += OnChanged;
            _context.Players.PlayerDied += OnChanged;
            _context.Players.PlayerLeft += OnChanged;
            _context.Panel.Runner.Running += _moves.NoteTeleport;
            _context.Players.IdFreed += _moves.Forget;
        }

        private void OnChanged(IPlayer player) => _changed = true;

        // A round start spawns everyone at once, so the tab goes out at most once a second.
        private IEnumerator ResendWhenChanged()
        {
            while (true)
            {
                yield return Routines.Wait(ResendSeconds);
                if (!_changed) continue;

                _changed = false;
                _context.Panel.Resend(_pages);
            }
        }
    }
}
