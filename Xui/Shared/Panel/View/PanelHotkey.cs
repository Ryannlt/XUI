using Holdfast.Modding;
using UnityEngine;

namespace Xui.Shared.Panel.View
{
    // F5 opens and closes the panel (Ryan, 2026-11-17), read through the game's input gates so typing in chat or the console never toggles it.
    // XUI and a module's own fallback panel both bind F5; only one of them is ever listening.
    public sealed class PanelHotkey
    {
        private const InputStateFlags Gates =
            InputStateFlags.IncludeWhileMenuOpen | InputStateFlags.IncludeWhileCursorUnlocked | InputStateFlags.IncludeWhileDead |
            InputStateFlags.IncludeWhileSpectating | InputStateFlags.IncludeWhileScoreboardOpen | InputStateFlags.IncludeWhileWheelOpen;

        private readonly IClientModQueries _queries;
        private readonly InputBindingSet _keys = new() { Desktop = KeyboardMouseBinding.ForKey(KeyCode.F5) };

        public PanelHotkey(IClientModQueries queries)
        {
            _queries = queries;
        }

        public bool PressedThisFrame() =>
            _queries != null && _queries.TryGetInputBindingState(_keys, out QueryInputState state, Gates) && state.PressedThisFrame;
    }
}
