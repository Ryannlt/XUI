using System.Text;
using Holdfast.Modding;
using UnityEngine;

namespace Xui.Shared.Panel.Pad
{
    // The pad as the panel reads it, through the game's own input queries so remaps and the active device are the game's.
    public sealed class PadReader
    {
        // The panel holds shouldUnlockMouse, so every read must pass the cursor gate; chat and the console stay gated so typing there never drives the panel.
        private const InputStateFlags Gates =
            InputStateFlags.IncludeWhileMenuOpen | InputStateFlags.IncludeWhileCursorUnlocked | InputStateFlags.IncludeWhileDead |
            InputStateFlags.IncludeWhileSpectating | InputStateFlags.IncludeWhileScoreboardOpen | InputStateFlags.IncludeWhileWheelOpen;

        private const float StickPush = 0.5f;
        private const float StickNoise = 0.01f;
        private const string CrossLabel = "Cross";

        private const int ButtonCount = (int)PadButton.Shift + 1;

        private readonly IClientModQueries _queries;
        private readonly bool[] _held = new bool[ButtonCount];
        private readonly bool[] _pressed = new bool[ButtonCount];

        public PadReader(IClientModQueries queries)
        {
            _queries = queries;
        }

        public bool IsActive => _queries != null && _queries.ActiveInputDevice == InputDeviceKind.Gamepad;

        // Once a frame before any press is asked for: the press is worked out from held states here, since a trigger is an axis and its own press flag can't be relied on.
        public void Poll()
        {
            for (int i = 0; i < ButtonCount; i++)
            {
                bool held = Read(BindingOf((PadButton)i), out QueryInputState state) && state.IsHeld;
                _pressed[i] = held && !_held[i];
                _held[i] = held;
            }
        }

        public bool Pressed(PadButton button) => _pressed[(int)button];

        public bool Held(PadButton button) => _held[(int)button];

        // Whether this pad prints its face buttons as shapes, as a PlayStation pad does ("Cross"), rather than letters.
        public bool HasShapeButtons => Label(PadButton.Press) == CrossLabel;

        // 0 Up, 1 Down, 2 Left, 3 Right, or -1; the d-pad first, then the left stick past half travel.
        public int Direction()
        {
            for (int i = 0; i <= (int)PadButton.Right; i++)
                if (Held((PadButton)i)) return i;

            Vector2 stick = Stick((ModInputAction.Horizontal, ModInputAction.Vertical), (GamepadElement.LeftStickX, GamepadElement.LeftStickY));
            if (Mathf.Max(Mathf.Abs(stick.x), Mathf.Abs(stick.y)) < StickPush) return -1;
            if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) return stick.x > 0f ? (int)PadButton.Right : (int)PadButton.Left;
            return stick.y > 0f ? (int)PadButton.Up : (int)PadButton.Down;
        }

        // Up positive, -1 to 1.
        public float ScrollAxis() => Stick((ModInputAction.RotateCameraHorizontal, ModInputAction.RotateCameraVertical), (GamepadElement.RightStickX, GamepadElement.RightStickY)).y;

        // The button as the player's own pad prints it: "A" or "Cross", "LB" or "L1".
        public string Label(PadButton button) => Label(BindingOf(button), button.ToString());

        public string Label(GamepadBinding binding, string fallback)
        {
            if (_queries == null) return fallback;
            var text = new StringBuilder();
            _queries.AppendInputBindingLabel(binding, text);
            return text.Length > 0 ? text.ToString() : fallback;
        }

        // One case per button reads better whole than split.
        public static GamepadBinding BindingOf(PadButton button)
        {
            switch (button)
            {
                case PadButton.Up: return GamepadBinding.For(GamepadElement.DPadUp);
                case PadButton.Down: return GamepadBinding.For(GamepadElement.DPadDown);
                case PadButton.Left: return GamepadBinding.For(GamepadElement.DPadLeft);
                case PadButton.Right: return GamepadBinding.For(GamepadElement.DPadRight);
                case PadButton.Press: return GamepadBinding.For(GamepadElement.ActionBottomRow1);
                case PadButton.Back: return GamepadBinding.For(GamepadElement.ActionBottomRow2);
                case PadButton.PreviousTab: return GamepadBinding.For(GamepadElement.LeftShoulder1);
                case PadButton.NextTab: return GamepadBinding.For(GamepadElement.RightShoulder1);
                case PadButton.PreviousSection:
                case PadButton.Shift: return GamepadBinding.For(GamepadElement.LeftShoulder2);
                case PadButton.NextSection: return GamepadBinding.For(GamepadElement.RightShoulder2);
                case PadButton.Delete: return GamepadBinding.For(GamepadElement.ActionTopRow1);
                case PadButton.Find:
                case PadButton.Space: return GamepadBinding.For(GamepadElement.ActionTopRow2);
                default: return GamepadBinding.For(GamepadElement.Center2);
            }
        }

        private bool Read(GamepadBinding binding, out QueryInputState state)
        {
            state = default;
            return _queries != null && _queries.TryGetInputBindingState(binding, out state, Gates);
        }

        // The game's movement and camera actions first: reading the stick elements gave zero in game for ClosingCircle, so they are only the fallback.
        private Vector2 Stick((ModInputAction X, ModInputAction Y) actions, (GamepadElement X, GamepadElement Y) elements)
        {
            var value = new Vector2(ActionAxis(actions.X), ActionAxis(actions.Y));
            return value.sqrMagnitude > StickNoise * StickNoise ? value : new Vector2(Axis(elements.X), Axis(elements.Y));
        }

        private float ActionAxis(ModInputAction action)
        {
            if (_queries == null || !_queries.TryGetInputActionState(action, out QueryInputState state, Gates)) return 0f;
            return Mathf.Clamp(state.AxisValue, -1f, 1f);
        }

        // A whole-axis read came back unsigned in game, so each half is read on its own and subtracted.
        private float Axis(GamepadElement element) => Half(element, AxisDirection.Positive) - Half(element, AxisDirection.Negative);

        private float Half(GamepadElement element, AxisDirection direction)
        {
            if (!Read(GamepadBinding.For(element, GamepadModifier.None, direction), out QueryInputState state) || !state.IsHeld) return 0f;
            float value = Mathf.Abs(state.AxisValue);
            return value > StickNoise ? Mathf.Clamp01(value) : 1f;
        }
    }
}
