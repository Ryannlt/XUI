using System;
using Xui.Shared.Game;

namespace Xui.Shared.Panel.Client
{
    // One button at a time is armed, whichever tab it is on.
    public sealed class ConfirmArming
    {
        public const float Seconds = 3f;

        private readonly IClock _clock;
        private string _key = string.Empty;
        private float _until;

        public ConfirmArming(IClock clock)
        {
            _clock = clock;
        }

        // The arming ran out, acted or passed to another button.
        public event Action Ended;

        // The first press of a button only arms it; a second press of the same button in time acts.
        public bool Press(string key)
        {
            bool acts = _key == key && _clock.RealSeconds <= _until;
            End();
            if (acts) return true;

            _key = key;
            _until = _clock.RealSeconds + Seconds;
            return false;
        }

        public bool IsArmed(string key) => _key == key;

        public void Tick()
        {
            if (_key.Length > 0 && _clock.RealSeconds > _until) End();
        }

        private void End()
        {
            if (_key.Length == 0) return;

            _key = string.Empty;
            Ended?.Invoke();
        }
    }
}
