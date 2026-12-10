
namespace Xui.Shared.Panel.Pad
{
    // Fires once when a button has been held long enough, and not again until it is let go.
    // Every pad button already does something in the game, so a hold is what tells the panel apart from the game's tap (Ryan, 2026-12-07).
    public sealed class HoldTrigger
    {
        private readonly float _seconds;
        private float _heldSince = -1f;
        private bool _fired;

        public HoldTrigger(float seconds)
        {
            _seconds = seconds;
        }

        public bool Fires(bool held, float now)
        {
            if (!held)
            {
                _heldSince = -1f;
                _fired = false;
                return false;
            }

            if (_heldSince < 0f) _heldSince = now;
            if (_fired || now - _heldSince < _seconds) return false;
            _fired = true;
            return true;
        }
    }
}
