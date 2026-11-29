using System;
using System.Collections.Generic;
using Xui.Shared.Access;
using Xui.Shared.Groups;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Access.Client
{
    public enum TickState
    {
        None,
        Own,
        Inherited,
        Some,
    }

    // The one-screen Groups tab's state on the client: which group, pills, member and command are picked, read from the page the server sent.
    // Every change becomes one rc admin line through the panel, and the server's next page shows the result.
    public sealed class GroupsPresenter
    {
        public const string CoreKey = "core";
        private const string CommandsTab = "Commands";
        private const string NewGroupName = "newgroup";
        private const int DefaultImmunity = 10;

        private readonly PanelPresenter _panel;
        private readonly HashSet<string> _open = new(StringComparer.OrdinalIgnoreCase);
        private readonly AccessRules _rules = new();
        private string _readData;

        public GroupsPresenter(PanelPresenter panel)
        {
            _panel = panel;
        }

        public GroupsData Data { get; private set; } = new();

        public PanelPage Page { get; private set; } = new();

        public string Group { get; private set; } = AccessBook.SuperadminName;

        public string PickedMember { get; private set; } = string.Empty;

        public string PickedAccess { get; private set; } = string.Empty;

        public AccessBook Book => _rules.Book;

        public AccessGroup Selected => Book.Find(Group);

        public bool IsSuperadminRank => Group == AccessBook.SuperadminName;

        public bool IsAdminRank => Group == AccessBook.AdminName;

        public bool IsFixedRank => IsSuperadminRank || IsAdminRank || IsUserRank;

        public bool IsUserRank => AccessBook.IsUser(Group);

        // Read again only when the server sent new data, so the picks survive a redraw.
        public void Show(PanelPage page)
        {
            Page = page;
            if (page.Data == _readData) return;

            _readData = page.Data;
            Data = GroupsCodec.Read(page.Data);
            _rules.Book = AccessText.Read(Data.GroupsCfg + "\n" + Data.MembersCfg, new List<string>());
            if (!IsFixedRank && Selected == null) Group = Book.Groups.Count > 0 ? Book.Groups[0].Name : AccessBook.SuperadminName;
        }

        // By power: the two fixed admin ranks, then the groups from the highest immunity down, then everyone else.
        public List<string> GroupNames()
        {
            var names = new List<string> { AccessBook.SuperadminName, AccessBook.AdminName };
            names.AddRange(GroupsByPower(string.Empty));
            names.Add(AccessBook.UserGroup);
            return names;
        }

        // What a group may inherit, strongest first: every other group, then user.
        public List<string> ParentNames(string group)
        {
            List<string> names = GroupsByPower(group);
            names.Add(AccessBook.UserGroup);
            return names;
        }

        private List<string> GroupsByPower(string leaveOut)
        {
            var groups = new List<AccessGroup>(Book.Groups);
            groups.RemoveAll(g => string.Equals(g.Name, leaveOut, StringComparison.OrdinalIgnoreCase));
            groups.Sort((a, b) => a.Immunity != b.Immunity ? b.Immunity.CompareTo(a.Immunity) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return groups.ConvertAll(g => g.Name);
        }

        public List<AccessMember> Members()
        {
            var members = new List<AccessMember>();
            foreach (AccessMember member in Book.Members)
            {
                if (string.Equals(member.Group, Group, StringComparison.OrdinalIgnoreCase)) members.Add(member);
            }
            return members;
        }

        public bool IsOnline(AccessMember member) => Data.Online.Contains(member.BackendId);

        public bool IsOpen(GrantCategory category) => _open.Contains(category.Name);

        public TickState StateOf(GrantCategory category, GrantCommand command)
        {
            string by = _rules.GrantedBy(Group, command.Access, category.Name);
            if (by.Length == 0) return TickState.None;
            return string.Equals(by, Group, StringComparison.OrdinalIgnoreCase) ? TickState.Own : TickState.Inherited;
        }

        public TickState StateOf(GrantCategory category)
        {
            int granted = category.Commands.FindAll(command => StateOf(category, command) != TickState.None).Count;
            if (granted == 0) return Selected != null && Selected.Grants.Contains(category.WholeGrant) ? TickState.Own : TickState.None;
            return granted == category.Commands.Count ? TickState.Own : TickState.Some;
        }

        public AccessRestriction RestrictionOf(string access) =>
            Selected != null && Selected.Restrictions.TryGetValue(access, out AccessRestriction restriction) ? restriction : null;

        // The picked command with its category, or nulls when nothing is picked.
        public (GrantCategory Category, GrantCommand Command) Picked()
        {
            foreach (GrantCategory category in Data.Catalog)
            {
                GrantCommand command = category.Commands.Find(c => c.Access == PickedAccess);
                if (command != null) return (category, command);
            }
            return (null, null);
        }

        // The Commands page's own option for a restrictable value, which has its range and choices; null when the client hasn't got it.
        public PanelOption OptionOf(GrantCategory category, GrantCommand command, string option)
        {
            PanelEntry entry = CommandsEntry(category.Name, command.Entry);
            return entry?.Options.Find(o => o.Name == option);
        }

        public void SelectGroup(string name)
        {
            Group = name;
            PickedMember = string.Empty;
            PickedAccess = string.Empty;
            _panel.Refresh();
        }

        public void ToggleOpen(GrantCategory category)
        {
            if (!_open.Remove(category.Name)) _open.Add(category.Name);
            _panel.Refresh();
        }

        public void PickMember(string backendId)
        {
            PickedMember = PickedMember == backendId ? string.Empty : backendId;
            _panel.Refresh();
        }

        public void PickCommand(string access)
        {
            PickedAccess = access;
            _panel.Refresh();
        }

        public void Toggle(GrantCategory category, GrantCommand command)
        {
            TickState state = StateOf(category, command);
            if (state == TickState.Inherited || Selected == null) return;

            Run($"admin group {Group} {(state == TickState.Own ? "revoke" : "grant")} {command.Access}");
        }

        public void ToggleWhole(GrantCategory category)
        {
            if (Selected == null) return;

            bool has = Selected.Grants.Contains(category.WholeGrant);
            Run($"admin group {Group} {(has ? "revoke" : "grant")} {category.WholeGrant}");
        }

        public void SetParent(string parent) => Run($"admin group {Group} set {parent} {Selected?.Immunity ?? DefaultImmunity}");

        public void SetImmunity(int immunity) => Run($"admin group {Group} set {Selected?.Parent ?? AccessBook.UserGroup} {immunity}");

        public void Rename(string name)
        {
            if (Selected == null || string.IsNullOrWhiteSpace(name) || name == Group) return;

            Run($"admin group {Group} rename {name}");
            Group = name;
        }

        public void NewGroup()
        {
            string name = FreeName();
            Run($"admin group {name} create {AccessBook.UserGroup} {DefaultImmunity}");
            Group = name;
        }

        public void Delete()
        {
            if (Selected == null) return;

            Run($"admin group {Group} delete");
            Group = AccessBook.SuperadminName;
        }

        public void AddPlayer(int playerId) => Run(IsSuperadminRank ? $"admin superadmin add {playerId}" : $"admin user add {playerId} {Group}");

        public void MoveMember(string group) => Run($"admin user set {PickedMember} {group}");

        public void RemoveMember()
        {
            Run($"admin user remove {PickedMember}");
            PickedMember = string.Empty;
        }

        public void SetSelfOnly(bool on) => Restrict($"self {(on ? "on" : "off")}");

        public void SetMax(string option, string value) => Restrict($"max {option} {(string.IsNullOrWhiteSpace(value) ? "none" : value.Trim())}");

        // Sends whichever list is shorter, since a run is capped at 512 bytes and a map list can be long.
        public void SetChoice(PanelOption option, string value, bool allowed)
        {
            AccessRestriction restriction = RestrictionOf(PickedAccess) ?? new AccessRestriction();
            List<string> all = option.Values.ConvertAll(choice => choice.Value).FindAll(v => v.Length > 0);
            List<string> allowedNow = all.FindAll(v => v == value ? allowed : restriction.Allows(option.Name, v));
            if (allowedNow.Count == all.Count) Restrict($"{AccessRestriction.All} {option.Name}");
            else if (allowedNow.Count <= all.Count - allowedNow.Count) Restrict($"{AccessRestriction.Only} {option.Name} {AccessRestriction.Joined(allowedNow)}");
            else Restrict($"{AccessRestriction.Except} {option.Name} {AccessRestriction.Joined(all.FindAll(v => !allowedNow.Contains(v)))}");
        }

        public bool PressConfirm(string label) => _panel.PressConfirm(ConfirmKey(label));

        public bool IsArmed(string label) => _panel.IsArmed(ConfirmKey(label));

        private void Restrict(string words) => Run($"admin group {Group} restrict {PickedAccess} {words}");

        private void Run(string text) => _panel.RunAction(new PanelAction { Text = text });

        private string ConfirmKey(string label) => $"groups|{Group}|{label}";

        private string FreeName()
        {
            int n = 1;
            while (Book.IsGroup(NewGroupName + n)) n++;
            return NewGroupName + n;
        }

        private PanelEntry CommandsEntry(string category, string label)
        {
            foreach (PanelTab tab in _panel.Book.Visible())
            {
                if (tab.Name != CommandsTab || tab.Pages.Count == 0) continue;

                PanelGroup group = tab.Pages[0].Groups.Find(g => g.Name == category);
                return group?.Entries.Find(e => e.Label == label);
            }
            return null;
        }
    }
}
