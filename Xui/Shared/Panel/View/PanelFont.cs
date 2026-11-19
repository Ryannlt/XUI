using TMPro;
using UnityEngine;

namespace Xui.Shared.Panel.View
{
    // The panel's face: TMP's own LiberationSans, which the client keeps in its Resources, a regular-weight Arial match like the mockup's.
    // The game's labels use NotoSans Medium, which reads bold beside the mockup (Ryan, 2026-11-18); it is only borrowed off a live label if LiberationSans is gone.
    // Only the font asset is taken, never a label's material, which would bring that label's color and outline along.
    public sealed class PanelFont
    {
        private const string Regular = "Fonts & Materials/LiberationSans SDF";
        private const float RetrySeconds = 1f;

        private readonly string _ownPrefix;
        private bool _triedRegular;
        private float _nextAttemptAt;

        public PanelFont(string ownPrefix)
        {
            _ownPrefix = ownPrefix;
        }

        public TMP_FontAsset Current { get; private set; }

        // True on the frame it is first found, so labels already built can take it.
        public bool TryFind()
        {
            if (Current != null) return false;
            if (!_triedRegular)
            {
                _triedRegular = true;
                Current = Resources.Load<TMP_FontAsset>(Regular);
                if (Current != null) return true;
            }
            return TryBorrow();
        }

        public void Apply(TextMeshProUGUI label)
        {
            if (label != null && Current != null) label.font = Current;
        }

        private bool TryBorrow()
        {
            if (Time.realtimeSinceStartup < _nextAttemptAt) return false;

            _nextAttemptAt = Time.realtimeSinceStartup + RetrySeconds;
            foreach (TextMeshProUGUI label in Object.FindObjectsOfType<TextMeshProUGUI>())
            {
                if (label == null || label.font == null || label.name.StartsWith(_ownPrefix)) continue;

                Current = label.font;
                return true;
            }
            return false;
        }
    }
}
