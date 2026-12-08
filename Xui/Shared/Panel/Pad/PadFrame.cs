using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.View;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Pad
{
    // The pad selection outlines the selected control in its own shape (Ryan, 2026-12-07): a slanted button's slant, a pill's pill, a thumb's circle, a box's rounded box.
    // The outline is a child of the control's own graphic, so it moves and scrolls with it and goes when a rebuild takes the control away.
    // It sits just inside the control's edge, since a column's mask clipped an outline drawn outside it (Ryan, 2026-12-07).
    // Only the outline is Gold, never the text in the control; a row's own label beside its only control turns Gold.
    public sealed class PadFrame
    {
        private const float RingWidth = 1f;

        private readonly Widgets _w;
        private readonly List<TextMeshProUGUI> _tinted = new();
        private readonly List<Color> _tintedFrom = new();
        private Selectable _for;
        private GameObject _ring;

        public PadFrame(Widgets widgets)
        {
            _w = widgets;
        }

        public void Show(Selectable selected)
        {
            if (selected == _for && _ring != null) return;
            Hide();
            if (selected == null) return;

            _for = selected;
            TintRowLabel(selected);
            Graphic shape = selected.targetGraphic != null ? selected.targetGraphic : selected.GetComponent<Graphic>();
            _ring = shape is SlantedGraphic slanted ? SlantRing(slanted) : ImageRing(shape, selected.transform);
        }

        public void Hide()
        {
            Untint();
            if (_ring != null) Object.Destroy(_ring);
            _ring = null;
            _for = null;
        }

        private GameObject SlantRing(SlantedGraphic shape)
        {
            GameObject ring = Node(shape.transform);
            ring.AddComponent<CanvasRenderer>();
            var outline = ring.AddComponent<SlantedGraphic>();
            outline.Lean = shape.Lean;
            outline.Radius = shape.Radius;
            outline.Ring = RingWidth;
            outline.color = Palette.Gold;
            outline.raycastTarget = false;
            return ring;
        }

        private GameObject ImageRing(Graphic shape, Transform fallback)
        {
            var image = shape as Image;
            bool pill = image != null && image.sprite == _w.Shapes.Pill;
            GameObject ring = Node(shape != null ? shape.transform : fallback);
            Image outline = ring.AddComponent<Image>();
            outline.sprite = _w.Shapes.Ring(pill);
            outline.type = Image.Type.Sliced;
            if (pill) outline.pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier;
            outline.color = Palette.Gold;
            outline.raycastTarget = false;
            return ring;
        }

        private GameObject Node(Transform parent)
        {
            GameObject ring = _w.Node("PadRing", parent);
            ring.AddComponent<LayoutElement>().ignoreLayout = true;
            Widgets.Stretch((RectTransform)ring.transform, 0f);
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
