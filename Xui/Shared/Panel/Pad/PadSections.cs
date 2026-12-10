using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Pad
{
    // The tab's sections as the scope found them: the buttons of the topmost Sections group, in their drawn order.
    public sealed class PadSections
    {
        private readonly List<Selectable> _buttons = new();
        private readonly string _group;
        private readonly string _picked;

        public PadSections(string prefix, (string Group, string Picked) names)
        {
            _group = prefix + names.Group;
            _picked = prefix + names.Picked;
        }

        public bool CanStep => _buttons.Count > 1;

        public void Use(IReadOnlyList<Selectable> found)
        {
            _buttons.Clear();
            Transform top = Topmost(found);
            foreach (Selectable button in found)
                if (button.transform.parent == top) _buttons.Add(button);
            _buttons.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        }

        public Selectable Next(int step)
        {
            int next = SectionCycle.Next(PickedIndex(), _buttons.Count, step);
            return next == SectionCycle.None ? null : _buttons[next];
        }

        private int PickedIndex() => _buttons.FindIndex(b => b.transform.Find(_picked) != null);

        private Transform Topmost(IReadOnlyList<Selectable> found)
        {
            Transform top = null;
            foreach (Selectable button in found)
            {
                Transform group = button.transform.parent;
                if (group == null || group.name != _group) continue;
                if (top == null || group.position.y > top.position.y) top = group;
            }
            return top;
        }
    }
}
