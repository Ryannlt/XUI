using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // What a dropdown face shows: the picked choice's label, Dim while it is the setting's default, and its color swatch when it has one (an arena).
    public sealed class ChoiceFace
    {
        private readonly TextMeshProUGUI _value;
        private readonly Image _swatch;

        public ChoiceFace(TextMeshProUGUI value, Image swatch)
        {
            _value = value;
            _swatch = swatch;
        }

        // Where a theme strip is drawn; the kit's Choices sets it, and a face built elsewhere has none.
        public Transform Strip { get; set; }

        public KitParts Parts { get; set; }

        public void Show(string label, bool isDefault, Color? swatch)
        {
            ClearStrip();
            _swatch.gameObject.SetActive(swatch.HasValue);
            if (swatch.HasValue) _swatch.color = swatch.Value;
            Write(label, isDefault, swatch.HasValue ? Sizes.Swatch : 0f);
        }

        public void ShowStrip(string label, bool isDefault, Color[] colors)
        {
            _swatch.gameObject.SetActive(false);
            ClearStrip();
            if (Strip == null || Parts == null) return;
            Parts.ColorStrip(Strip, colors);
            ((RectTransform)Strip).sizeDelta = new Vector2(KitParts.StripWidth(colors.Length), Sizes.Swatch);
            Write(label, isDefault, KitParts.StripWidth(colors.Length));
        }

        private void ClearStrip()
        {
            if (Strip != null) KitParts.Clear(Strip);
        }

        // The caller draws its own strip of swatches this wide at the face's left, as the many-arenas face does.
        public void ShowBeside(string label, bool isDefault, float stripWidth)
        {
            _swatch.gameObject.SetActive(false);
            Write(label, isDefault, stripWidth);
        }

        private void Write(string label, bool isDefault, float stripWidth)
        {
            _value.text = label;
            _value.color = isDefault ? Palette.Dim : Palette.Ink;
            float left = Sizes.FaceInset + (stripWidth > 0f ? stripWidth + Sizes.SwatchGap : 0f);
            _value.rectTransform.offsetMin = new Vector2(left, 0f);
        }
    }
}
