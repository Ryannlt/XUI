using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Access.Client;
using Xui.Shared.Access;
using Xui.Shared.Groups;
using Xui.Shared.Panel.Kit;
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
        private static float Spacing => Sizes.Gap + Sizes.Gap;

        // The bar has no room for a name field, so the group's name is edited in the members column instead.
        private const float GroupPick = 200f;
        private const float ParentPick = 150f;
        private const float ImmunityLabel = 84f;

        // The member buttons wrap inside the members column's padding.
        private static float MembersInner => MembersWidth - Sizes.Pad - Sizes.Pad;
        private const float ShortLabel = 64f;
        private const string MembersName = "Members";
        private const string AccessName = "Access";
        private const string RestrictName = "Restrict";
        private const string NoOne = "No one is here...";

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly Popup _popup;
        private readonly GroupsPresenter _presenter;
        private readonly ScrollMemory _scrolls = new();

        public GroupsView(UiKit kit, GroupsPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _popup = kit.Popup;
            _presenter = presenter;
        }

        public void Build(Transform body, PanelPage page)
        {
            _presenter.Show(page);
            _scrolls.Begin(page.Tab);
            Transform screen = _kit.Frames.Screen(body, "Groups");
            Bar(screen);
            Transform columns = _kit.Frames.Split(screen);
            Members(Column(columns, new ColumnSpec(MembersName, MembersWidth, true)));
            Access(Column(columns, new ColumnSpec(AccessName, 0f)));
            Restrict(Column(columns, new ColumnSpec(RestrictName, RestrictWidth)));
            _scrolls.Restore();
        }

        private void Bar(Transform screen)
        {
            Transform bar = _kit.Frames.Bar(screen, "GroupBar");
            PopupRequest groups = Request(_presenter.GroupNames(), _presenter.Group, _presenter.SelectGroup);
            groups.Width = GroupPick;
            _kit.Choices.Dropdown(bar, groups);
            if (_presenter.Selected != null) GroupSettings(bar, _presenter.Selected);
            else Label(bar, FixedRankText(), 0f);
            _kit.Frames.Spacer(bar);
            _kit.Buttons.Press(bar, new ButtonSpec("New group", _presenter.NewGroup));
            if (_presenter.Selected != null) _kit.Buttons.Press(bar, new ButtonSpec("Delete", _presenter.Delete, false, $"groups/{_presenter.Group}/delete"));
        }

        private void GroupSettings(Transform bar, AccessGroup group)
        {
            Label(bar, "Inherits", ShortLabel);
            PopupRequest parents = Request(_presenter.ParentNames(group.Name), group.Parent, _presenter.SetParent);
            parents.Width = ParentPick;
            parents.EmptyLabel = "None";
            _kit.Choices.Dropdown(bar, parents);
            Label(bar, "Immunity", ImmunityLabel);
            var range = new NumberRange(0, AccessBook.MaxImmunity, AccessBook.MaxImmunity, 1);
            _kit.Numbers.Count(bar, new CountSpec(range, group.Immunity, immunity => _presenter.SetImmunity((int)immunity)));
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
            _kit.Fields.Text(column, new FieldSpec(group.Name, "group name"), _presenter.Rename);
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
            KitParts.Size(row, 0f, Sizes.Row);
            bool picked = backendId.Length > 0 && backendId == _presenter.PickedMember;
            _kit.Tables.Pickable(row, picked, backendId.Length > 0 ? () => _presenter.PickMember(backendId) : null);
            _w.Row(row, Spacing, new RectOffset((int)Spacing, (int)Sizes.Gap, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            _w.Dot(row.transform, online ? Palette.Ok : Palette.Dim);
            KitParts.Grow(_w.Text(row.transform, name, TextStyle.Body).gameObject, Sizes.Row);
        }

        private void MemberButtons(Transform column)
        {
            var flow = new Flow(_w, column, MembersInner);
            GameObject add = null;
            add = _kit.Buttons.Press(flow.Box, new ButtonSpec("Add...", () => PickPlayer(add))).gameObject;
            flow.Add(add);
            if (_presenter.IsSuperadminRank)
            {
                Note(column, "Adding writes them into the server's admins file. Only someone on the server box can take them off it.");
                return;
            }
            if (_presenter.PickedMember.Length == 0) return;

            GameObject move = null;
            move = _kit.Buttons.Press(flow.Box, new ButtonSpec("Move...", () => PickGroup(move))).gameObject;
            flow.Add(move);
            flow.Add(_kit.Buttons.Press(flow.Box, new ButtonSpec("Remove", _presenter.RemoveMember, false, $"groups/{_presenter.Group}/remove/{_presenter.PickedMember}")).gameObject);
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
            Transform pill = _kit.Lists.GroupPill(column, new ButtonSpec(category.Name, () => _presenter.ToggleOpen(category), open), Palette.Ink);
            Tick(pill, _presenter.StateOf(category), () => _presenter.ToggleWhole(category)).transform.SetAsFirstSibling();
            if (!open) return;

            foreach (GrantCommand command in category.Commands) CommandRow(column, category, command);
            _kit.Lists.GroupEnd(column);
        }

        private void CommandRow(Transform column, GrantCategory category, GrantCommand command)
        {
            // A command sits under its category's pill like every list's rows: inside the pill's width, Raised while picked.
            GameObject row = _kit.Lists.EntryRow(column, command.Access == _presenter.PickedAccess, () => _presenter.PickCommand(command.Access));
            _w.Row(row, Spacing, KitParts.Sides(Sizes.Gap, 0f)).childAlignment = TextAnchor.MiddleLeft;
            Tick(row.transform, _presenter.StateOf(category, command), () => _presenter.Toggle(category, command));
            KitParts.Grow(_w.Text(row.transform, command.Label, TextStyle.Body).gameObject, Sizes.Row);
            if (_presenter.RestrictionOf(command.Access) != null) _w.Text(row.transform, "restricted", TextStyle.SmallDim);
        }

        // A full Accent box is granted here, a ringed box comes from the inherited group, a bar is part of a category; the user rank's ticks can't change.
        private GameObject Tick(Transform parent, TickState state, System.Action toggled)
        {
            CheckMark mark = state switch { TickState.Own => CheckMark.On, TickState.Inherited => CheckMark.Inherited, TickState.Some => CheckMark.Partial, _ => CheckMark.Off };
            return _kit.Choices.Check(parent, mark, _presenter.IsUserRank ? null : toggled);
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
                _kit.Choices.CheckRow(column, "Only on themselves", (restriction.SelfOnly, () => _presenter.SetSelfOnly(!restriction.SelfOnly)));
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
            string text = restriction.Maximums.TryGetValue(option.Name, out double max) ? max.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            _kit.Fields.Text(column, new FieldSpec(text, $"No limit ({option.Max})"), typed => _presenter.SetMax(option.Name, typed));
        }

        private void ChoiceRows(Transform column, PanelOption option, AccessRestriction restriction)
        {
            Label(column, $"{option.Label}: only the ticked", 0f);
            foreach (PanelChoice choice in option.Values)
            {
                if (choice.Value.Length == 0) continue;

                bool allowed = restriction.Allows(option.Name, choice.Value);
                _kit.Choices.CheckRow(column, choice.Label.Length > 0 ? choice.Label : choice.Value, (allowed, () => _presenter.SetChoice(option, choice.Value, !allowed)));
            }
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

        private static PopupRequest Request(List<string> values, string current, System.Action<string> picked) =>
            new() { Choices = values.ConvertAll(value => new PanelChoice { Value = value, Label = value }), Current = current, Picked = picked };

        private Transform Column(Transform columns, ColumnSpec spec) => _scrolls.Keep(spec.Name, _kit.Frames.Column(columns, spec)).content;

        private void Heading(Transform column, string text) => _kit.Lists.Heading(column, new HeadingSpec(text));

        private void Note(Transform column, string text) => _kit.Frames.Note(column, text, TextStyle.SmallDim);

        private void Label(Transform parent, string text, float width)
        {
            TextMeshProUGUI label = _w.Text(parent, text, TextStyle.BodyDim);
            if (width > 0f) KitParts.Size(label.gameObject, width, Sizes.Control);
        }
    }
}
