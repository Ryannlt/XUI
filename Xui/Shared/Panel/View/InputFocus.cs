using System;
using UnityEngine;

namespace Xui.Shared.Panel.View
{
    // The game's own "a UI has focus" switch: while set, the character ignores the keyboard, so typing in a field doesn't move it.
    // One shared flag that the game itself never writes, so a missed release leaves the player unable to move: it is released on close, on every load and from the root's OnDestroy.
    public sealed class InputFocus
    {
        private const string Command = "set shouldUnlockMouse";

        private readonly Func<string, bool> _execute;
        private bool _held;

        public InputFocus(Func<string, bool> execute)
        {
            _execute = execute;
        }

        public void Take()
        {
            if (_held) return;
            _held = true;
            _execute($"{Command} true");
        }

        public void Release()
        {
            if (!_held) return;
            _held = false;
            _execute($"{Command} false");
        }

        // Unconditional: the assembly reloads on every map change and forgets that it held the flag.
        public void Reset()
        {
            _held = false;
            _execute($"{Command} false");
        }
    }
}
