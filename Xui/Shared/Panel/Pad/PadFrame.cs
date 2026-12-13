using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.View;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Pad
{
    // The outline takes the selected control's own shape: a slanted button's slant, a pill's pill, a thumb's circle, a box's rounded box.
    // The outline is a child of the control's own graphic, so it moves and scrolls with it and goes when a rebuild takes the control away.
    // It sits just inside the control's edge, since a column's mask would clip an outline drawn outside it.
    // Only the outline is Gold, never the text in the control; a row's own label beside its only control turns Gold.
    public sealed class PadFrame
    {
        private const float PillRound = 1000f;

        private readonly KitParts _w;
        private readonly List<TextMeshProUGUI> _tinted = new();
        private readonly List<Color> _tintedFrom = new();
        private Selectable _for;
        private GameObject _ring;

        public PadFrame(KitParts parts)
        {
            _w = parts;
        }

        public void Show(Selectable selected)
        {
            if (selected == _for && _ring != null) return;
            Hide();
            if (selected == null) return;

            _for = selected;
            TintRowLabel(selected);
            Graphic shape = selected.targetGraphic != null ? selected.targetGraphic : selected.GetComponent<Graphic>();
            _ring = shape is SlantedGraphic slanted ? SlantRing(slanted) : RoundRing(shape, selected.transform);
        }

        public void Hide()
        {
            Untint();
            if (_ring != null) Object.Destroy(_ring);
            _ring = null;
            _for = null;
        }

        private GameObject SlantRing(SlantedGraphic slanted)
        {
            SlantedGraphic outline = Ring(slanted.transform);
            outline.Boxed = false;
            outline.Lean = slanted.Lean;
            outline.Radius = slanted.Radius;
            return outline.gameObject;
        }

        // The ring rounds the same corners as the control's own sprite, so a box rounded only at the bottom gets square top corners.
        private GameObject RoundRing(Graphic shape, Transform fallback)
        {
            Sprite sprite = shape is Image image ? image.sprite : null;
            SlantedGraphic outline = Ring(shape != null ? shape.transform : fallback);
            if (sprite == _w.Shapes.Pill) outline.Radius = PillRound;
            outline.Rounded = _w.Shapes.CornersOf(sprite);
            return outline.gameObject;
        }

        private SlantedGraphic Ring(Transform parent)
        {
            SlantedGraphic ring = _w.Ring(parent, Palette.Gold);
            ring.transform.SetAsLastSibling();
            return ring;
        }

        private void TintRowLabel(Selectable selected)
        {
            Transform row = RowOf(selected.transform);
            if (row == null) return;
            foreach (TextMeshProUGUI text in row.GetComponentsInChildren<TextMeshProUGUI>(false))
            {
                if (text.transform.IsChildOf(selected.transform)) continue;
                _tinted.Add(text);
                _tintedFrom.Add(text.color);
                text.color = Palette.Gold;
            }
        }

        // The widest row around a control that still holds no other control: an option's label sits a level or two above its slider or switch.
        private static Transform RowOf(Transform control)
        {
            Transform row = null;
            for (Transform at = control.parent; at != null && at.GetComponent<HorizontalLayoutGroup>() != null; at = at.parent)
            {
                if (at.GetComponentsInChildren<Selectable>(false).Length != 1) break;
                row = at;
            }
            return row;
        }

        private void Untint()
        {
            for (int i = 0; i < _tinted.Count; i++)
                if (_tinted[i] != null) _tinted[i].color = _tintedFrom[i];
            _tinted.Clear();
            _tintedFrom.Clear();
        }
    }
}
