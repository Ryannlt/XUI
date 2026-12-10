
namespace Xui.Shared.Panel.Pad
{
    // A held direction moves once on the push, then again after a pause, then steadily, as the game's menus do.
    public sealed class HoldRepeat
    {
        public const float Delay = 0.4f;

        // The game's UI repeats ten times a second (RewiredStandaloneInputModule.inputActionsPerSecond).
        public const float Every = 0.1f;

        private int _held = -1;
        private float _nextAt;

        // Direction is any code the caller picks for a way to push; -1 means nothing is held.
        public bool Due(int direction, float now)
        {
            if (direction < 0)
            {
                _held = -1;
                return false;
            }

            if (direction != _held)
            {
                _held = direction;
                _nextAt = now + Delay;
                return true;
            }

            if (now < _nextAt) return false;
            _nextAt = now + Every;
            return true;
        }
    }
}
