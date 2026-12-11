using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // The panel's faces: TMP's own LiberationSans, which the client keeps in its Resources, a regular-weight Arial match like the mockup's.
    // The game's labels use NotoSans Medium, which reads bold beside the mockup (Ryan, 2026-11-18); it is only borrowed off a live label if LiberationSans is gone.
    // A player may pick one of the game's loaded faces instead, and one for headings and group names (phase 14); a face not loaded yet is looked for again every few seconds.
    // Only the font asset is taken, never a label's material, which would bring that label's color and outline along.
    public sealed class Fonts
    {
        public const string Liberation = "LiberationSans SDF";
        public const string Noto = "Noto Font Asset - Latin";
        public const string Optimus = "OptimusPrinceps - Size 55";
        private const string Regular = "Fonts & Materials/LiberationSans SDF";
        private const float RetrySeconds = 1f;
        private const float LookAgainSeconds = 5f;

        private const char LatinSample = 'A';

        private readonly string _ownPrefix;
        private readonly List<TMP_FontAsset> _available = new();
        private float _nextListAt;
        private bool _triedRegular;
        private float _nextAttemptAt;
        private float _nextSearchAt;
        private string _wantedText = string.Empty;
        private string _wantedHeading = string.Empty;
        private TMP_FontAsset _regular;

        public Fonts(string ownPrefix)
        {
            _ownPrefix = ownPrefix;
        }

        public TMP_FontAsset Current { get; private set; }

        // Null while headings use the text face.
        public TMP_FontAsset Heading { get; private set; }

        // Faces named by the player's look; an empty name is the default.
        public void Want(string textFace, string headingFace)
        {
            _wantedText = textFace ?? string.Empty;
            _wantedHeading = headingFace ?? string.Empty;
            _nextSearchAt = 0f;
            Current = _regular;
            Heading = null;
        }

        // True on the frame a face is first found, so labels already built can take it.
        public bool TryFind()
        {
            bool found = TryFindRegular();
            if (!IsWanted(Current, _wantedText) || !IsWanted(Heading, _wantedHeading)) found |= TrySearch();
            return found;
        }

        // Bold labels are the headings, group names and primary labels, so they take the heading face when one is picked.
        public void Apply(TextMeshProUGUI label, bool bold = false)
        {
            if (label == null) return;
            TMP_FontAsset face = bold && Heading != null ? Heading : Current;
            if (face != null) label.font = face;
        }

        // Every face the game has loaded that has Latin letters, by name, so a player can pick any of them (Ryan, 2026-12-10).
        // The list is made again every few seconds at most, since some faces load late.
        public IReadOnlyList<TMP_FontAsset> Available()
        {
            if (_available.Count > 0 && Time.realtimeSinceStartup < _nextListAt) return _available;

            _nextListAt = Time.realtimeSinceStartup + LookAgainSeconds;
            _available.Clear();
            var seen = new HashSet<string>();
            foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font != null && seen.Add(font.name) && HasLatin(font)) _available.Add(font);
            }
            _available.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return _available;
        }

        // A face's asset name without TMP's suffixes, for a dropdown.
        public static string LabelOf(string name) => (name ?? string.Empty).Replace(" SDF", string.Empty).Replace(" Font Asset", string.Empty).Trim();

        // The CJK, Arabic and Thai sets the game loads have no Latin letters of their own, and would draw every label as boxes.
        private static bool HasLatin(TMP_FontAsset font) => font.characterLookupTable != null && font.characterLookupTable.ContainsKey(LatinSample);

        private static bool IsWanted(TMP_FontAsset face, string wanted) => wanted.Length == 0 || face != null && face.name == wanted;

        private bool TryFindRegular()
        {
            if (Current != null) return false;
            if (!_triedRegular)
            {
                _triedRegular = true;
                _regular = Resources.Load<TMP_FontAsset>(Regular);
                Current = _regular;
                if (Current != null) return true;
            }
            return TryBorrow();
        }

        private bool TrySearch()
        {
            if (Time.realtimeSinceStartup < _nextSearchAt) return false;

            _nextSearchAt = Time.realtimeSinceStartup + LookAgainSeconds;
            bool found = false;
            foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font == null) continue;
                if (_wantedText.Length > 0 && font.name == _wantedText && Current != font) found = Take(font, true);
                if (_wantedHeading.Length > 0 && font.name == _wantedHeading && Heading != font) found = Take(font, false);
            }
            return found;
        }

        private bool Take(TMP_FontAsset font, bool isText)
        {
            if (isText) Current = font;
            else Heading = font;
            return true;
        }

        private bool TryBorrow()
        {
            if (Time.realtimeSinceStartup < _nextAttemptAt) return false;

            _nextAttemptAt = Time.realtimeSinceStartup + RetrySeconds;
            foreach (TextMeshProUGUI label in Object.FindObjectsOfType<TextMeshProUGUI>())
            {
                if (label == null || label.font == null || label.name.StartsWith(_ownPrefix)) continue;

                _regular = label.font;
                Current = _regular;
                return true;
            }
            return false;
        }
    }
}
