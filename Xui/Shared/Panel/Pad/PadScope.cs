using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Kit;

namespace Xui.Shared.Panel.Pad
{
    // The controls a press may land on: only the panel's own, so the selection never wanders into the game's menus.
    // The tabs, the sections, the X and the favorite stars are left out: the shoulders, the triggers, the back button and Square do their jobs.
    public sealed class PadScope
    {
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopRight = 2;

        private readonly List<Selectable> _found = new();
        private readonly List<NavBox> _boxes = new();
        private readonly List<Selectable> _sections = new();
        private readonly Vector3[] _corners = new Vector3[CornerCount];
        private readonly string _catcher;
        private readonly string _close;
        private readonly string _tab;
        private readonly string _section;
        private readonly string _pin;

        public PadScope(string prefix)
        {
            _catcher = prefix + KitNames.Catcher;
            _close = prefix + KitNames.Close;
            _tab = prefix + KitNames.Tab;
            _section = prefix + KitNames.Section;
            _pin = prefix + KitNames.Pin;
        }

        public IReadOnlyList<Selectable> Found => _found;
        public IReadOnlyList<NavBox> Boxes => _boxes;

        // Left out of reach, but kept for L2 and R2.
        public IReadOnlyList<Selectable> Sections => _sections;

        public void Gather(Transform first, Transform second)
        {
            _found.Clear();
            _boxes.Clear();
            _sections.Clear();
            Add(first);
            Add(second);
        }

        public bool Contains(Selectable selectable) => selectable != null && _found.Contains(selectable);

        public NavBox BoxOf(Component component)
        {
            ((RectTransform)component.transform).GetWorldCorners(_corners);
            return new NavBox(_corners[BottomLeft].x, _corners[BottomLeft].y, _corners[TopRight].x, _corners[TopRight].y);
        }

        public Selectable First() => FirstWhere(_ => true);

        public Selectable FirstField() => FirstWhere(s => s.GetComponent<TMP_InputField>() != null);

        public Selectable Closest(Vector2 point)
        {
            int index = NavPick.Closest(point.x, point.y, _boxes);
            return index < 0 ? null : _found[index];
        }

        private Selectable FirstWhere(System.Predicate<Selectable> wanted)
        {
            int best = -1;
            for (int i = 0; i < _found.Count; i++)
                if (wanted(_found[i]) && (best < 0 || NavPick.ReadsBefore(_boxes[i], _boxes[best]))) best = i;
            return best < 0 ? null : _found[best];
        }

        private void Add(Transform root)
        {
            if (root == null) return;
            foreach (Selectable selectable in root.GetComponentsInChildren<Selectable>(false))
            {
                if (!selectable.IsInteractable() || !selectable.isActiveAndEnabled) continue;
                if (selectable.name == _section) _sections.Add(selectable);
                if (IsLeftOut(selectable.name)) continue;
                _found.Add(selectable);
                _boxes.Add(BoxOf(selectable));
            }
        }

        private bool IsLeftOut(string name) => name == _catcher || name == _close || name == _tab || name == _section || name == _pin;
    }
}
