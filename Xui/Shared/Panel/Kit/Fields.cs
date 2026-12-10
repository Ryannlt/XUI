using System;
using TMPro;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // Every typed value: a text field, a tab's search, and the centered number box of steppers and sliders.
    // A field commits on Enter or on leaving it, never per keystroke, unless the caller asks for Typed.
    public sealed class Fields
    {
        private const int CaretWidth = 2;
        private const float TextInset = 10f;

        private readonly KitParts _p;

        public Fields(KitParts parts)
        {
            _p = parts;
        }

        public TMP_InputField Text(Transform parent, FieldSpec spec, Action<string> committed)
        {
            TMP_InputField field = Build(parent, spec.Hint, (Palette.Raised, Corners.All));
            KitParts.Size(field.gameObject, spec.Width, Sizes.Control).flexibleWidth = spec.Width > 0f ? 0f : 1f;
            field.SetTextWithoutNotify(spec.Text);
            if (committed != null) _p.Listen(field.onEndEdit, v => committed(v));
            return field;
        }

        // A tab's search: the house width unless the spec gives one.
        public TMP_InputField Search(Transform parent, FieldSpec spec, Action<string> committed) =>
            Text(parent, new FieldSpec(spec.Text, spec.Hint, spec.Width > 0f ? spec.Width : Sizes.Search), committed);

        // A number, centered, the house box width; read only when the spec has no Typed, as an ordered choice's stepper is.
        // corners are the ones the box rounds: All alone, None between a stepper's buttons, where it sits on Rail.
        public TMP_InputField Number(Transform parent, BoxSpec spec, Corners corners)
        {
            Color fill = corners == Corners.All ? Palette.Raised : Palette.Rail;
            TMP_InputField box = Build(parent, spec.Hint, (fill, corners));
            KitParts.Size(box.gameObject, Sizes.NumberBox, Sizes.Control).flexibleWidth = 0f;
            box.SetTextWithoutNotify(spec.Text);
            box.textComponent.alignment = TextAlignmentOptions.Center;
            ((TextMeshProUGUI)box.placeholder).alignment = TextAlignmentOptions.Center;
            box.contentType = TMP_InputField.ContentType.DecimalNumber;
            box.readOnly = spec.Typed == null;
            if (spec.Typed != null) _p.Listen(box.onEndEdit, v => spec.Typed(v));
            if (spec.Unit.Length > 0) _p.Unit(parent, spec.Unit);
            return box;
        }

        // Every keystroke, for a field that shows matches while the player types; the field itself is never rebuilt by it.
        public void Typed(TMP_InputField field, Action<string> typed) => _p.Listen(field.onValueChanged, v => typed(v));

        // Enter alone, where leaving the field must not act.
        public void Submitted(TMP_InputField field, Action<string> submitted) => _p.Listen(field.onSubmit, v => submitted(v));

        private TMP_InputField Build(Transform parent, string hint, (Color Fill, Corners Corners) look)
        {
            GameObject node = _p.Node("Field", parent);
            _p.Fill(node, _p.Shapes.Fill(look.Corners), look.Fill);
            _p.Border(node.transform, Palette.Line, look.Corners);
            var field = node.AddComponent<TMP_InputField>();
            BuildTextArea(field, hint);
            return field;
        }

        // TMP makes its caret in OnEnable, which ran inside AddComponent before the text existed, so the field is enabled again once it has its text.
        private void BuildTextArea(TMP_InputField field, string hint)
        {
            GameObject area = _p.Node("Area", field.transform);
            RectTransform areaRect = KitParts.Inset(area.GetComponent<RectTransform>(), TextInset);
            area.AddComponent<UnityEngine.UI.RectMask2D>();
            TextMeshProUGUI placeholder = _p.Text(area.transform, hint, TextStyle.BodyDim);
            KitParts.Stretch(placeholder.rectTransform, 0f);
            TextMeshProUGUI value = _p.Text(area.transform, string.Empty, TextStyle.Body);
            KitParts.Stretch(value.rectTransform, 0f);
            field.textViewport = areaRect;
            field.textComponent = value;
            field.placeholder = placeholder;
            field.customCaretColor = true;
            field.caretColor = Palette.Ink;
            field.caretWidth = CaretWidth;
            field.selectionColor = Palette.Selection;
            field.enabled = false;
            field.enabled = true;
        }
    }
}
