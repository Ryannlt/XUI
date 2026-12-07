using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Maps
{
    public sealed class MapsPages : IPageSource
    {
        private const string Tab = "Maps";
        private const string Icon = "M";
        private const int Order = 4;

        private readonly MapsState _state;
        private readonly MapsAccess _access;

        public MapsPages(MapsState state, MapsAccess access)
        {
            _state = state;
            _access = access;
        }

        public List<PanelPage> For(int viewerId)
        {
            MapsAbilities may = _access.Of(viewerId);
            if (!may.Any) return new List<PanelPage> { PanelPages.Denied(CorePages.Module, Tab, Icon, Order) };

            var page = new PanelPage
            {
                Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Layout = MapsData.Layout, Data = MapsCodec.Write(Data(may)),
                Empty = "Your group can't change maps. A superadmin can grant Maps in the Groups tab.",
            };
            return new List<PanelPage> { page };
        }

        private MapsData Data(MapsAbilities may) => new()
        {
            Status = _state.Status, FileName = _state.FileName, Rotations = _state.Config.Rotations, MissingImports = _state.Config.MissingImports,
            HasMapVoting = _state.Config.HasMapVoting, IsFrontlines = _state.Config.IsFrontlines, LoadedMap = _state.LoadedMap, Current = _state.Current, Next = _state.Next,
            Queued = _state.Queued ?? new QueuedRotation(), May = may,
        };
    }
}
