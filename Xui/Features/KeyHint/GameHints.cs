using TMPro;
using UnityEngine;

namespace Xui.Features.KeyHint
{
    // The game's hint lines beside the compass, found by name since a mod can't reach its UI types.
    // A map change makes them anew, so they are looked for again whenever they are gone.
    public sealed class GameHints
    {
        private const string Panel = "Main Canvas/Game Elements Panel/Hud To Hide If Min/Minimap/Minimap Panel/Gameplay Hints";
        private const string Mute = "Player Mute Hint";
        private const string Camera = "First Person Gameplay Hint";
        private const string Weapon = "Dynamic Gameplay Hint";
        private const float LookAgainSeconds = 2f;
        private const float Half = 0.5f;
        private const int CornerCount = 4;
        private const int Opposite = 2;

        private readonly Vector3[] _corners = new Vector3[CornerCount];
        private CanvasGroup _mute;
        private CanvasGroup _camera;
        private CanvasGroup _weapon;
        private float _nextLookAt;

        public RectTransform Root { get; private set; }

        // The line whose font, size and key pictures ours copies; the game swaps the pictures on it when the player changes device.
        public TextMeshProUGUI Model { get; private set; }

        // The player turns these two off with the game's General Hints setting, and they go while dead or spectating.
        public bool AreShown => IsShown(_mute) || IsShown(_camera);

        public int Lines => (IsShown(_mute) ? 1 : 0) + (IsShown(_camera) ? 1 : 0) + (IsShown(_weapon) ? 1 : 0);

        public bool TryFind()
        {
            if (Root != null) return true;
            if (Time.unscaledTime < _nextLookAt) return false;

            _nextLookAt = Time.unscaledTime + LookAgainSeconds;
            GameObject panel = GameObject.Find(Panel);
            if (panel == null) return false;

            _mute = GroupOf(panel.transform, Mute);
            _camera = GroupOf(panel.transform, Camera);
            _weapon = GroupOf(panel.transform, Weapon);
            Model = _mute != null ? _mute.GetComponent<TextMeshProUGUI>() : null;
            if (Model != null) Root = (RectTransform)panel.transform;
            return Root != null;
        }

        // Which side of the screen the compass is on, from where it is, so a map that moves it counts too.
        public (bool Left, bool Bottom) Corner()
        {
            Root.GetWorldCorners(_corners);
            Vector3 middle = (_corners[0] + _corners[Opposite]) * Half;
            bool left = middle.x < Screen.width * Half;
            bool bottom = middle.y < Screen.height * Half;
            return (left, bottom);
        }

        private static CanvasGroup GroupOf(Transform panel, string name)
        {
            Transform line = panel.Find(name);
            return line != null ? line.GetComponent<CanvasGroup>() : null;
        }

        private static bool IsShown(CanvasGroup line) => line != null && line.alpha > 0f;
    }
}
