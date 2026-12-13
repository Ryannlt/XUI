using System;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Pad;

namespace Xui.Features.KeyHint
{
    // Client only: tells the player which key opens the panel, beside the compass with the game's own hints.
    public sealed class KeyHintFeature : IDisposable
    {
        private readonly ModContext _context;
        private readonly Shapes _shapes;
        private readonly GameHints _game;
        private readonly KeyHintLine _line;
        private readonly PadReader _pad;

        public KeyHintFeature(ModContext context)
        {
            _context = context;
            if (context.IsServer) return;

            _shapes = new Shapes();
            _game = new GameHints();
            _line = new KeyHintLine(_shapes);
            _pad = new PadReader(context.ClientQueries);
            context.FrameTicked += OnFrame;
        }

        public void Dispose()
        {
            if (_line == null) return;

            _context.FrameTicked -= OnFrame;
            _line.Dispose();
            _shapes.Dispose();
        }

        private void OnFrame()
        {
            if (Look.Current.KeyHint && !_context.Panel.Presenter.IsOpen && _game.TryFind() && _game.AreShown) _line.Show(_game, _pad.IsActive);
            else _line.Hide();
        }
    }
}
