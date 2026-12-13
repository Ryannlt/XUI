using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Kit;

namespace Xui.Shared.Panel.Pad
{
    // Every control is named by where it sits, so the pad works the same on any tab without knowing the tab.
    // A zone is a scrolling column, a band of a column layout (a top bar, a chip row), an open group's rows, a dropdown's list or the keyboard.
    // A key is the zone plus the control's label, which survives a rebuild; a slot is its place by node names, for a control whose label changed.
    public sealed class PadZones
    {
        private const string PopupZone = "popup";
        private const string KeyboardZone = "keyboard";
        private const string GroupMark = "|group:";
        private const char Step = '/';
        private const char Count = '#';
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopRight = 2;

        private readonly string _groupSlot;
        private readonly string _rows;
        private readonly string _pill;
        private readonly string _pin;
        private readonly string _divider;
        private readonly Vector3[] _corners = new Vector3[CornerCount];
        private Transform _window;
        private Transform _overlay;
        private Transform _keyboard;

        public PadZones(string prefix)
        {
            _groupSlot = prefix + KitNames.Group;
            _rows = prefix + KitNames.Rows;
            _pill = prefix + KitNames.Pill;
            _pin = prefix + KitNames.Pin;
            _divider = prefix + KitNames.Divider;
        }

        public void Use(Transform window, Transform overlay, Transform keyboard)
        {
            _window = window;
            _overlay = overlay;
            _keyboard = keyboard;
        }

        public NavItem ItemOf(Selectable control, NavBox box)
        {
            string zone = ZoneOf(control);
            NavFlags flags = zone.Contains(GroupMark) ? NavFlags.GroupZone : NavFlags.None;
            if (IsOutOfView(control, box)) flags |= NavFlags.OutOfView;
            return new NavItem(box, zone, flags, OpensOf(control));
        }

        public string ZoneOf(Selectable control)
        {
            Transform node = control.transform;
            if (_keyboard != null && node.IsChildOf(_keyboard)) return KeyboardZone;
            if (_overlay != null && node.IsChildOf(_overlay)) return PopupZone;

            ScrollRect column = control.GetComponentInParent<ScrollRect>();
            if (column == null) return PathOf(BandOf(node));
            Selectable pill = OpenGroupAbove(control);
            return pill == null ? PathOf(column.transform) : GroupZone(column, pill);
        }

        public string KeyOf(Selectable control) => ZoneOf(control) + Step + LabelOf(control);

        public string SlotOf(Selectable control) => PathOf(control.transform);

        public bool IsGroupZone(string zone) => zone.Contains(GroupMark);

        // Entries follow their group's pill in the same list, and only an open group has entries after it, so the nearest group slot above a row is the open group it sits in.
        public Selectable OpenGroupAbove(Selectable control)
        {
            Transform row = SlotInList(control.transform);
            if (row == null || row.name == _groupSlot) return null;
            for (int i = row.GetSiblingIndex() - 1; i >= 0; i--)
            {
                Transform sibling = row.parent.GetChild(i);
                if (sibling.name == _groupSlot && sibling.gameObject.activeSelf) return sibling.GetComponentInChildren<Selectable>();
            }
            return null;
        }

        // The favorite star in the selection's row, which Square presses instead of the d-pad reaching it.
        public Selectable PinOf(Selectable control)
        {
            Transform row = RowInList(control.transform);
            if (row == null) return null;
            foreach (Selectable candidate in row.GetComponentsInChildren<Selectable>(false))
                if (candidate.name == _pin) return candidate;
            return null;
        }

        // A pill heads a zone when its group is open, which shows as rows right after its slot.
        public string OpensOf(Selectable control)
        {
            if (control.name != _pill) return string.Empty;
            Transform slot = SlotInList(control.transform);
            if (slot == null) return string.Empty;
            int after = slot.GetSiblingIndex() + 1;
            Transform next = after < slot.parent.childCount ? slot.parent.GetChild(after) : null;
            bool open = next != null && next.gameObject.activeSelf && next.name != _groupSlot && next.name != _divider;
            return open ? GroupZone(control.GetComponentInParent<ScrollRect>(), control) : string.Empty;
        }

        // The zone a pill's rows will have once it opens.
        public string ZoneOpenedBy(Selectable pill) => GroupZone(pill.GetComponentInParent<ScrollRect>(), pill);

        private string GroupZone(ScrollRect column, Selectable pill) => PathOf(column.transform) + GroupMark + LabelOf(pill);

        private bool IsOutOfView(Selectable control, NavBox box)
        {
            ScrollRect column = control.GetComponentInParent<ScrollRect>();
            if (column == null || column.viewport == null) return false;
            column.viewport.GetWorldCorners(_corners);
            return box.YMax <= _corners[BottomLeft].y || box.YMin >= _corners[TopRight].y;
        }

        // A control with no text of its own, such as a switch, takes its row's first text, the setting's or option's name.
        private string LabelOf(Selectable control)
        {
            string own = FirstText(control.transform);
            if (own.Length > 0) return own;
            Transform row = RowInList(control.transform);
            return row != null ? FirstText(row) : string.Empty;
        }

        private static string FirstText(Transform node)
        {
            foreach (TMP_Text text in node.GetComponentsInChildren<TMP_Text>(false))
                if (!string.IsNullOrEmpty(text.text)) return text.text;
            return string.Empty;
        }

        // A band is a direct child of a column layout: a top bar, a chip row, a note with a button.
        private Transform BandOf(Transform node)
        {
            Transform at = node;
            while (at.parent != null && at.parent != _window && at.parent.GetComponent<VerticalLayoutGroup>() == null) at = at.parent;
            return at;
        }

        // Node names from the window down, each with its count among same-named siblings before it.
        private string PathOf(Transform node)
        {
            var path = new StringBuilder();
            for (Transform at = node; at != null && at != _window; at = at.parent)
                path.Insert(0, Step + at.name + Count + SameNamedBefore(at));
            return path.ToString();
        }

        private static int SameNamedBefore(Transform node)
        {
            int count = 0;
            Transform parent = node.parent;
            if (parent == null) return 0;
            for (int i = 0; i < node.GetSiblingIndex(); i++)
                if (parent.GetChild(i).name == node.name && parent.GetChild(i).gameObject.activeSelf) count++;
            return count;
        }

        // The row itself, also in a long list, which keeps its rows in blocks.
        private Transform RowInList(Transform node)
        {
            Transform slot = SlotInList(node);
            if (slot == null || slot.name != _rows || node == slot) return slot;

            Transform at = node;
            while (at.parent != slot) at = at.parent;
            return at;
        }

        // What stands directly in the list: a group's pill, a row, or a block of them.
        private static Transform SlotInList(Transform node)
        {
            ScrollRect scroll = node.GetComponentInParent<ScrollRect>();
            if (scroll == null) return null;
            Transform at = node;
            while (at != null && at.parent != scroll.content) at = at.parent;
            return at;
        }
    }
}
