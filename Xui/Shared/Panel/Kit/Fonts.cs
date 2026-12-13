using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Kit
{
    // The default is TMP's own LiberationSans, which the client keeps in its Resources.
    // The game's labels use NotoSans Medium, which reads bold, so it is only borrowed off a live label if LiberationSans is gone.
    // A face is picked by its family, since the game has several assets of one and which are loaded depends on the scene.
    // A picked family that isn't loaded yet is looked for again every few seconds.
    public sealed class Fonts : IDisposable
    {
        public const string Liberation = "LiberationSans";
        private const string Princeps = "OptimusPrinceps";
        private const string Regular = "Fonts & Materials/LiberationSans SDF";
        private const string MainTexture = "_MainTex";
        private const string TextureWidth = "_TextureWidth";
        private const string TextureHeight = "_TextureHeight";
        private const string GradientScale = "_GradientScale";
        private const string FaceColor = "_FaceColor";
        private const string FaceDilate = "_FaceDilate";
        private const string OutlineWidth = "_OutlineWidth";
        private const float RetrySeconds = 1f;
        private const float LookAgainSeconds = 5f;

        // Princeps has hairline strokes, so it starts as thick as the game's own options menu draws it.
        private const float PrincepsDilate = 0.07f;
        private const char LatinSample = 'A';

        private static readonly string[] FamilyEnds = { " SDF", " Font Asset", " - ", " (" };

        private readonly string _ownPrefix;
        private readonly Dictionary<string, TMP_FontAsset> _families = new();
        private readonly Dictionary<int, Material> _materials = new();
        private readonly List<Material> _retired = new();
        private int _retiredAt;
        private float _nextListAt;
        private bool _triedRegular;
        private float _nextAttemptAt;
        private float _nextSearchAt;
        private string _wantedText = string.Empty;
        private string _wantedHeading = string.Empty;
        private float _dilate;
        private TMP_FontAsset _regular;

        public Fonts(string ownPrefix)
        {
            _ownPrefix = ownPrefix;
        }

        public TMP_FontAsset Current { get; private set; }

        // Null while headings use the text face.
        public TMP_FontAsset Heading { get; private set; }

        public void Dispose()
        {
            Retire();
            DestroyRetired();
        }

        // The labels of the old look go at the end of this frame and still reach for their material as they do, so it outlives them.
        private void Retire()
        {
            _retired.AddRange(_materials.Values);
            _materials.Clear();
            _retiredAt = Time.frameCount;
        }

        private void DestroyRetired()
        {
            foreach (Material material in _retired)
            {
                if (material != null) Object.Destroy(material);
            }
            _retired.Clear();
        }

        // Families named by the player's look, an empty name being the default, and how much thicker every stroke is drawn.
        public void Want(string textFamily, string headingFamily, float dilate)
        {
            _wantedText = textFamily ?? string.Empty;
            _wantedHeading = headingFamily ?? string.Empty;
            _nextSearchAt = 0f;
            _dilate = dilate;
            Retire();
            Current = _regular;
            Heading = null;
        }

        // True on the frame a face is first found, so labels already built can take it.
        public bool TryFind()
        {
            if (_retired.Count > 0 && Time.frameCount > _retiredAt + 1) DestroyRetired();
            bool found = TryFindRegular();
            if (!IsWanted(Current, _wantedText) || !IsWanted(Heading, _wantedHeading)) found |= TrySearch();
            return found;
        }

        // Bold labels are the headings, group names and primary labels, so they take the heading face when one is picked.
        public void Apply(TextMeshProUGUI label, bool bold = false)
        {
            if (label == null) return;
            TMP_FontAsset face = bold && Heading != null ? Heading : Current;
            if (face == null) return;

            label.font = face;
            label.fontSharedMaterial = MaterialOf(face);
        }

        // Every loaded family with Latin letters, in order.
        // The list is made again every few seconds at most, since some faces load late.
        public List<string> Families()
        {
            if (_families.Count == 0 || Time.realtimeSinceStartup >= _nextListAt) ReadFamilies();
            var names = new List<string>(_families.Keys);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }

        // "OptimusPrinceps SDF" and "OptimusPrinceps - Size 55" are one family.
        public static string FamilyOf(string name)
        {
            string family = name ?? string.Empty;
            foreach (string end in FamilyEnds)
            {
                int at = family.IndexOf(end, StringComparison.Ordinal);
                if (at > 0) family = family.Substring(0, at);
            }
            return family.Trim();
        }

        private void ReadFamilies()
        {
            _nextListAt = Time.realtimeSinceStartup + LookAgainSeconds;
            _families.Clear();
            foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font == null || !IsUsable(font)) continue;

                string family = FamilyOf(font.name);
                if (!_families.TryGetValue(family, out TMP_FontAsset known) || IsSharper(font, known)) _families[family] = font;
            }
        }

        // The asset drawn from the larger letters keeps more of each shape.
        private static bool IsSharper(TMP_FontAsset font, TMP_FontAsset other) => font.faceInfo.pointSize > other.faceInfo.pointSize;

        // The CJK, Arabic and Thai sets the game loads have no Latin letters of their own, and would draw every label as boxes.
        // A bitmap face has no stroke width to set and breaks up at panel sizes.
        private static bool IsUsable(TMP_FontAsset font) =>
            font.characterLookupTable != null && font.characterLookupTable.ContainsKey(LatinSample) && font.material != null && font.material.HasProperty(FaceDilate);

        private static bool IsWanted(TMP_FontAsset face, string wanted) => wanted.Length == 0 || face != null && FamilyOf(face.name) == wanted;

        // The game styles a face's own material for one menu, so Princeps' is thin, see-through and outlined in black, and a font the mod ships brings a shader of its own.
        // The panel draws every face with the default font's material instead, given the face's letters.
        private Material MaterialOf(TMP_FontAsset face)
        {
            int key = face.GetInstanceID();
            if (_materials.TryGetValue(key, out Material plain) && plain != null) return plain;

            plain = new Material(_regular != null ? _regular.material : face.material) { name = _ownPrefix + face.name };
            plain.SetTexture(MainTexture, face.atlasTexture);
            plain.SetFloat(TextureWidth, face.atlasWidth);
            plain.SetFloat(TextureHeight, face.atlasHeight);
            plain.SetFloat(GradientScale, face.material.GetFloat(GradientScale));
            plain.SetColor(FaceColor, Color.white);
            plain.SetFloat(OutlineWidth, 0f);
            plain.SetFloat(FaceDilate, _dilate + (FamilyOf(face.name) == Princeps ? PrincepsDilate : 0f));
            _materials[key] = plain;
            return plain;
        }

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
            ReadFamilies();
            bool found = false;
            if (!IsWanted(Current, _wantedText) && _families.TryGetValue(_wantedText, out TMP_FontAsset text))
            {
                Current = text;
                found = true;
            }
            if (!IsWanted(Heading, _wantedHeading) && _families.TryGetValue(_wantedHeading, out TMP_FontAsset heading))
            {
                Heading = heading;
                found = true;
            }
            return found;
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
