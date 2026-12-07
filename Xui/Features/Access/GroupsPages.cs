using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Access;
using Xui.Shared.Groups;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Access
{
    // The Groups tab (mockup Mockups\XUI\groups.html), one screen drawn by XUI's own GroupsView, for superadmins only.
    // Every change on it runs an rc admin group, user or superadmin line, so the panel and rc stay one path.
    public sealed class GroupsPages : IPageSource
    {
        private const string Tab = "Groups";
        private const string Icon = "G";
        private const int Order = 5;

        private readonly AccessStore _store;
        private readonly GrantCatalog _grants;
        private readonly AccessGate _gate;
        private readonly PlayerRegistry _players;

        public GroupsPages(AccessStore store, GrantCatalog grants, ModContext context)
        {
            _store = store;
            _grants = grants;
            _gate = context.Access;
            _players = context.Players;
        }

        public List<PanelPage> For(int playerId)
        {
            if (!_gate.IsSuperadmin(playerId)) return new List<PanelPage> { PanelPages.Denied(CorePages.Module, Tab, Icon, Order) };

            var page = new PanelPage { Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Layout = GroupsData.Layout };
            page.Data = GroupsCodec.Write(Data());
            page.Players = Candidates();
            return new List<PanelPage> { page };
        }

        private GroupsData Data()
        {
            var data = new GroupsData { AdminsFile = _store.Book.AdminsFile, Catalog = _grants.Categories() };
            foreach ((string name, string text) in AccessText.Write(_store.Book))
            {
                if (name == AccessText.GroupsFile) data.GroupsCfg = text;
                else if (name == AccessText.MembersFile) data.MembersCfg = text;
            }
            foreach (IPlayer player in _players.All) AddOnline(data, player);
            return data;
        }

        private void AddOnline(GroupsData data, IPlayer player)
        {
            if (player is not Player human) return;

            if (_gate.IsSuperadmin(human.PlayerId)) data.Superadmins.Add(human.Name);
            else if (_gate.IsAdmin(human.PlayerId)) data.Admins.Add(human.Name);
            data.Online.Add(human.BackendId);
        }

        // Only humans below superadmin can be put in a group or added to the list.
        private List<PanelPlayer> Candidates()
        {
            var list = new List<PanelPlayer>();
            foreach (IPlayer player in _players.All)
            {
                if (player is Player && !_gate.IsSuperadmin(player.PlayerId)) list.Add(PlayerRow.Describe(player));
            }
            return list;
        }
    }
}
