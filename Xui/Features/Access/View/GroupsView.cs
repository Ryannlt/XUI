using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Access.Client;
using Xui.Shared.Access;
using Xui.Shared.Groups;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Access.View
{
    // The one-screen Groups tab (mockup Mockups\XUI\groups.html): the group bar on top, members left, access pills in the middle, restrictions on the right.
    // It draws what the presenter holds and sends every click back to it; each column keeps its scroll through a redraw.
    public sealed class GroupsView : ILayoutView
    {
        private const float MembersWidth = 300f;
        private const float RestrictWidth = 360f;
        private const float BarHeight = 64f;
        private const float Spacing = Sizes.Gap * 2f;
        private const int BarPadding = 8;
        // The bar's controls add up to about 1,030 of the window's 1,100, so the group's name is edited in the members column instead.
        private const float GroupPick = 200f;
        private const float ParentPick = 150f;
        private const float ImmunityLabel = 84f;
        private const float ImmunityBox = 56f;
        private const float BoxSize = 20f;
        private const float MarkInset = 5f;
        private const float BarThickness = 3f;

        // A part-ticked box's bar sits centered in it, and the member buttons wrap inside the members column's padding.
        private const float BarInset = (BoxSize - BarThickness) / 2f;
        private const float MembersInner = MembersWidth - Sizes.Pad - Sizes.Pad;
        private const float Dot = 8f;
        private const float ShortLabel = 64f;
        private const int CommandIndent = 18;
        private const string MembersName = "Members";
        private const string AccessName = "Access";
        private const string RestrictName = "Restrict";
        private const string NoOne = "No one is here...";

        private readonly Widgets _w;
        private readonly Popup _popup;
        private readonly GroupsPresenter _presenter;
        private readonly Dictionary<string, ScrollRect> _scrolls = new();

        public GroupsView(Widgets widgets, Popup popup, GroupsPresenter presenter)
        {
            _w = widgets;
            _popup = popup;
            _presenter = presenter;
        }

        public void Build(Transform body, PanelPage page)
        {
            Dictionary<string, float> kept = KeptScroll();
            _presenter.Show(page);
            GameObject screen = _w.Node("Groups", body);
            Widgets.Size(screen, 0f, 0f).flexibleWidth = 1f;
            _w.Column(screen, 0f).childForceExpandHeight = false;
            Bar(screen.transform);
            GameObject columns = _w.Node("GroupColumns", screen.transform);
            Widgets.Size(columns, 0f, 0f).flexibleHeight = 1f;
            _w.Row(columns, 0f).childForceExpandHeight = true;
            Members(Column(columns.transform, MembersName, MembersWidth));
            Access(Column(columns.transform, AccessName, 0f));
            Restrict(Column(columns.transform, RestrictName, RestrictWidth));
            Restore(kept);
        }

        private void Bar(Transform screen)
        {
            GameObject bar = _w.Node("GroupBar", screen);
            Widgets.Size(bar, 0f, BarHeight);
            bar.AddComponent<Image>().color = Palette.Rail;
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            _w.Row(bar, Spacing, new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Spacing + Sizes.Group), BarPadding, BarPadding)).childAlignment = TextAnchor.MiddleLeft;
            Dropdown(bar.transform, GroupPick, Request(_presenter.GroupNames(), _presenter.Group, _presenter.SelectGroup));
            if (_presenter.Selected != null) GroupSettings(bar.transform, _presenter.Selected);
            else Label(bar.transform, FixedRankText(), 0f);
            Widgets.Size(_w.Node("Spacer", bar.transform), 0f, 0f).flexibleWidth = 1f;
            _w.Press(bar.transform, new ButtonSpec("New group", _presenter.NewGroup));
            if (_presenter.Selected != null) Confirmable(bar.transform, "Delete", _presenter.Delete);
        }

        private void GroupSettings(Transform bar, AccessGroup group)
        {
            Label(bar, "Inherits", ShortLabel);
            Dropdown(bar, ParentPick, Request(_presenter.ParentNames(group.Name), group.Parent, _presenter.SetParent));
            Label(bar, "Immunity", ImmunityLabel);
            _w.Step(bar, "-", () => _presenter.SetImmunity(Mathf.Max(0, group.Immunity - 1)));
            TMP_InputField immunity = _w.Field(bar, string.Empty, text => { if (int.TryParse(text, out int value)) _presenter.SetImmunity(Mathf.Clamp(value, 0, AccessBook.MaxImmunity)); });
            immunity.text = group.Immunity.ToString();
            Widgets.Size(immunity.gameObject, ImmunityBox, Sizes.Control).flexibleWidth = 0f;
            _w.Step(bar, "+", () => _presenter.SetImmunity(Mathf.Min(AccessBook.MaxImmunity, group.Immunity + 1)));
        }

        private void Members(Transform column)
        {
            if (_presenter.Selected != null) NameRow(column, _presenter.Selected);
            Heading(column, MembersHeading());
            if (_presenter.IsUserRank)
            {
                Note(column, "Every player in no group. Nothing to list.");
                return;
            }
            if (_presenter.IsSuperadminRank) OnlineRows(column, _presenter.Data.Superadmins);
            else if (_presenter.IsAdminRank) OnlineRows(column, _presenter.Data.Admins);
            else foreach (AccessMember member in _presenter.Members()) MemberRow(column, member, _presenter.IsOnline(member));
            if (_presenter.IsAdminRank) Note(column, "Anyone who logs in with rc, for that session. They join this rank themselves.");
            else MemberButtons(column);
        }

        // Renames on Enter or when the field loses focus, as every text field in the panel commits.
        private void NameRow(Transform column, AccessGroup group)
        {
            Heading(column, "Name");
            TMP_InputField name = _w.Field(column, "group name", _presenter.Rename);
            name.text = group.Name;
        }

        private void OnlineRows(Transform column, List<string> names)
        {
            foreach (string name in names) MemberRow(column, new AccessMember(string.Empty, _presenter.Group, name), true);
            if (names.Count == 0) Note(column, "Nobody of this rank is on the server.");
        }

        private string MembersHeading()
        {
            if (_presenter.IsSuperadminRank) return "Superadmins online";
            if (_presenter.IsAdminRank) return "Logged in with rc";
            return _presenter.IsUserRank ? "Everyone else" : "Members";
        }

        private string FixedRankText()
        {
            if (_presenter.IsSuperadminRank) return "Fixed: the server's admin list.";
            return _presenter.IsAdminRank ? "Fixed: logged in with rc, not on the list." : "Fixed: everyone in no group.";
        }

        // A fixed rank's row has no AGS id, so it can't be picked.
        private void MemberRow(Transform column, AccessMember member, bool online)
        {
            string backendId = member.BackendId;
            string name = member.Name.Length > 0 ? member.Name : backendId;
            GameObject row = _w.Node("Member", column);
            Widgets.Size(row, 0f, Sizes.Row);
            bool picked = backendId.Length > 0 && backendId == _presenter.PickedMember;
            _w.Clickable(row, picked ? Palette.AccentFill : Color.clear, backendId.Length > 0 ? () => _presenter.PickMember(backendId) : null);
            _w.Row(row, Spacing, new RectOffset((int)Spacing, (int)Sizes.Gap, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            GameObject dot = _w.Node("Online", row.transform);
            Widgets.Size(dot, Dot, Dot);
            _w.Box(dot, online ? Palette.Ok : Palette.Faint, Color.clear);
            Widgets.Size(_w.Text(row.transform, name, TextStyle.Body).gameObject, 0f, Sizes.Row).flexibleWidth = 1f;
        }

        private void MemberButtons(Transform column)
        {
            var flow = new Flow(_w, column, MembersInner);
            GameObject add = null;
            add = _w.Press(flow.Box, new ButtonSpec("Add...", () => PickPlayer(add))).gameObject;
            flow.Add(add);
            if (_presenter.IsSuperadminRank)
            {
                Note(column, "Adding writes them into the server's admins file. Only someone on the server box can take them off it.");
                return;
            }
            if (_presenter.PickedMember.Length == 0) return;

            GameObject move = null;
            move = _w.Press(flow.Box, new ButtonSpec("Move...", () => PickGroup(move))).gameObject;
            flow.Add(move);
            flow.Add(Confirmable(flow.Box, "Remove", _presenter.RemoveMember));
        }

        private void Access(Transform column)
        {
            Heading(column, "Has access to");
            if (_presenter.IsSuperadminRank || _presenter.IsAdminRank)
            {
                Note(column, _presenter.IsSuperadminRank
                    ? "Everything, always. A superadmin can't be restricted."
                    : "Every command and every tab but this one, and what admins see. Can't change groups or add superadmins, and only a superadmin can act on them.");
                return;
            }
            foreach (GrantCategory category in _presenter.Data.Catalog) Category(column, category);
        }

        private void Category(Transform column, GrantCategory category)
        {
            bool open = _presenter.IsOpen(category);
            GameObject slot = _w.Node("Category", column);
            Widgets.Size(slot, 0f, Sizes.PillRow + Sizes.PillGap);
            _w.Row(slot, 0f, new RectOffset(0, 0, 0, (int)Sizes.PillGap));
            GameObject pill = _w.Node("Pill", slot.transform);
            Widgets.Size(pill, 0f, Sizes.PillRow).flexibleWidth = 1f;
            _w.Pill(pill, open ? Palette.AccentFill : Palette.Raised, () => _presenter.ToggleOpen(category));
            _w.Row(pill, Spacing, new RectOffset((int)Spacing, (int)Spacing, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            Tick(pill.transform, _presenter.StateOf(category), () => _presenter.ToggleWhole(category));
            Widgets.Size(_w.Text(pill.transform, category.Name, TextStyle.Body.Strong()).gameObject, 0f, Sizes.PillRow).flexibleWidth = 1f;
            _w.FoldMark(pill.transform, BoxSize, open);
            if (!open) return;

            foreach (GrantCommand command in category.Commands) CommandRow(column, category, command);
        }

        private void CommandRow(Transform column, GrantCategory category, GrantCommand command)
        {
            GameObject row = _w.Node("Command", column);
            Widgets.Size(row, 0f, Sizes.Row);
            bool picked = command.Access == _presenter.PickedAccess;
            _w.Clickable(row, picked ? Palette.Hover : Color.clear, () => _presenter.PickCommand(command.Access));
            _w.Row(row, Spacing, new RectOffset(CommandIndent, (int)Sizes.Gap, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            Tick(row.transform, _presenter.StateOf(category, command), () => _presenter.Toggle(category, command));
            bool restricted = _presenter.RestrictionOf(command.Access) != null;
            Widgets.Size(_w.Text(row.transform, command.Label, restricted ? TextStyle.Body.Colored(Palette.Gold) : TextStyle.Body).gameObject, 0f, Sizes.Row).flexibleWidth = 1f;
        }

        // A full Accent box is granted here, a ringed box comes from the inherited group, a bar is part of a category.
        private void Tick(Transform parent, TickState state, System.Action toggled)
        {
            GameObject box = _w.Node("Tick", parent);
            Widgets.Size(box, BoxSize, BoxSize);
            bool locked = _presenter.IsUserRank;
            _w.Box(box, state == TickState.Own ? Palette.Accent : Color.clear, state == TickState.None ? Palette.Dim : Palette.Accent);
            if (state == TickState.Inherited) Mark(box.transform, MarkInset, MarkInset);
            if (state == TickState.Some) Mark(box.transform, MarkInset, BarInset);
            if (!locked) _w.Hoverable(box, toggled);
        }

        private void Mark(Transform box, float sides, float topAndBottom)
        {
            GameObject mark = _w.Node("Mark", box);
            mark.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)mark.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(sides, topAndBottom);
            rect.offsetMax = new Vector2(-sides, -topAndBottom);
            mark.AddComponent<Image>().color = Palette.Accent;
        }

        private void Restrict(Transform column)
        {
            Heading(column, "Restrict");
            (GrantCategory category, GrantCommand command) = _presenter.Picked();
            if (_presenter.Selected == null || command == null)
            {
                Note(column, _presenter.Selected != null ? "Pick a command's name to narrow what this group may do with it." : "Nothing to restrict here.");
                return;
            }

            _w.Text(column, command.Label, TextStyle.Heading);
            if (_presenter.StateOf(category, command) == TickState.None) Note(column, $"{_presenter.Group} can't run {command.Label}. Tick it first.");
            else RestrictRows(column, category, command);
        }

        private void RestrictRows(Transform column, GrantCategory category, GrantCommand command)
        {
            AccessRestriction restriction = _presenter.RestrictionOf(command.Access) ?? new AccessRestriction();
            if (command.Targets)
            {
                Note(column, $"Acts only on players below immunity {_presenter.Selected.Immunity}, and never on a superadmin.");
                CheckRow(column, new CheckSpec("Only on themselves", restriction.SelfOnly, () => _presenter.SetSelfOnly(!restriction.SelfOnly)));
            }
            foreach (string slot in command.Slots)
            {
                PanelOption option = _presenter.OptionOf(category, command, slot);
                if (option != null) SlotRows(column, option, restriction);
            }
            if (!command.Targets && command.Slots.Count == 0) Note(column, "Nothing in this command can be narrowed.");
        }

        // The option comes from the Commands page, which holds its range and choices.
        private void SlotRows(Transform column, PanelOption option, AccessRestriction restriction)
        {
            if (option.Type == OptionTypes.Number) MaxRow(column, option, restriction);
            else ChoiceRows(column, option, restriction);
        }

        private void MaxRow(Transform column, PanelOption option, AccessRestriction restriction)
        {
            Label(column, $"{option.Label} at most", 0f);
            TMP_InputField field = _w.Field(column, $"No limit ({option.Max})", text => _presenter.SetMax(option.Name, text));
            if (restriction.Maximums.TryGetValue(option.Name, out double max)) field.text = max.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private void ChoiceRows(Transform column, PanelOption option, AccessRestriction restriction)
        {
            Label(column, $"{option.Label}: only the ticked", 0f);
            foreach (PanelChoice choice in option.Values)
            {
                if (choice.Value.Length == 0) continue;

                bool allowed = restriction.Allows(option.Name, choice.Value);
                CheckRow(column, new CheckSpec(choice.Label.Length > 0 ? choice.Label : choice.Value, allowed, () => _presenter.SetChoice(option, choice.Value, !allowed)));
            }
        }

        private void CheckRow(Transform column, CheckSpec spec)
        {
            GameObject row = _w.Node("Check", column);
            Widgets.Size(row, 0f, Sizes.Row);
            _w.Clickable(row, Color.clear, spec.Toggled);
            _w.Row(row, Spacing).childAlignment = TextAnchor.MiddleLeft;
            GameObject box = _w.Node("Tick", row.transform);
            Widgets.Size(box, BoxSize, BoxSize);
            _w.Box(box, spec.On ? Palette.Accent : Color.clear, spec.On ? Palette.Accent : Palette.Dim);
            Widgets.Size(_w.Text(row.transform, spec.Label, TextStyle.Body).gameObject, 0f, Sizes.Row).flexibleWidth = 1f;
        }

        private void PickPlayer(GameObject anchor)
        {
            var choices = _presenter.Page.Players.ConvertAll(p => new PanelChoice { Value = p.Id.ToString(), Label = p.Name });
            if (choices.Count == 0) choices.Add(new PanelChoice { Value = string.Empty, Label = NoOne });
            _popup.Open((RectTransform)anchor.transform, new PopupRequest { Choices = choices, Picked = value => { if (int.TryParse(value, out int id)) _presenter.AddPlayer(id); } });
        }

        private void PickGroup(GameObject anchor)
        {
            var names = new List<string>();
            foreach (AccessGroup group in _presenter.Book.Groups) names.Add(group.Name);
            names.Remove(_presenter.Group);
            _popup.Open((RectTransform)anchor.transform, Request(names, string.Empty, _presenter.MoveMember));
        }

        private void Dropdown(Transform parent, float width, PopupRequest request)
        {
            GameObject face = _w.Node("Dropdown", parent);
            Widgets.Size(face, width, Sizes.Control);
            ChoiceFace shown = _w.DropdownFace(face, () => _popup.Open((RectTransform)face.transform, request));
            shown.Show(request.Current, false, null);
        }

        private GameObject Confirmable(Transform parent, string label, System.Action confirmed)
        {
            var spec = new ButtonSpec(label, confirmed);
            Button button = null;
            button = _w.Press(parent, new ButtonSpec(label, () =>
            {
                if (_presenter.PressConfirm(label)) confirmed();
                else Widgets.Arm(button, spec, true);
            }));
            if (_presenter.IsArmed(label)) Widgets.Arm(button, spec, true);
            return button.gameObject;
        }

        private static PopupRequest Request(List<string> values, string current, System.Action<string> picked) =>
            new() { Choices = values.ConvertAll(value => new PanelChoice { Value = value, Label = value }), Current = current, Picked = picked };

        // The members column sits on Rail like the list column of other tabs.
        private Transform Column(Transform columns, string name, float width)
        {
            GameObject node = _w.Node(name, columns);
            if (name == MembersName) node.AddComponent<Image>().color = Palette.Rail;
            else _w.Edge(node.transform, Palette.Line, Side.Left);
            LayoutElement size = Widgets.Size(node, width, 0f);
            size.flexibleHeight = 1f;
            if (width <= 0f) size.flexibleWidth = 1f;
            ScrollRect scroll = _w.Scroll(node, 0f);
            _scrolls[name] = scroll;
            _w.Column(scroll.content.gameObject, Sizes.Gap, Widgets.Even(Sizes.Pad));
            return scroll.content;
        }

        private void Heading(Transform column, string text) => _w.Text(column, text.ToUpperInvariant(), TextStyle.SmallDim.Strong());

        private void Note(Transform column, string text) => _w.Paragraph(column, text, TextStyle.SmallDim);

        private void Label(Transform parent, string text, float width)
        {
            TextMeshProUGUI label = _w.Text(parent, text, TextStyle.BodyDim);
            if (width > 0f) Widgets.Size(label.gameObject, width, Sizes.Control);
        }

        private Dictionary<string, float> KeptScroll()
        {
            var kept = new Dictionary<string, float>();
            foreach (KeyValuePair<string, ScrollRect> column in _scrolls)
            {
                if (column.Value != null) kept[column.Key] = column.Value.content.anchoredPosition.y;
            }
            return kept;
        }

        private void Restore(Dictionary<string, float> kept)
        {
            foreach (KeyValuePair<string, float> column in kept)
            {
                if (_scrolls.TryGetValue(column.Key, out ScrollRect scroll)) scroll.content.anchoredPosition = new Vector2(0f, column.Value);
            }
        }
    }

    public readonly struct CheckSpec
    {
        public CheckSpec(string label, bool on, System.Action toggled)
        {
            Label = label;
            On = on;
            Toggled = toggled;
        }

        public string Label { get; }

        public bool On { get; }

        public System.Action Toggled { get; }
    }
}
