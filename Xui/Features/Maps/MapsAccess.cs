using Xui.Features.Core;

namespace Xui.Features.Maps
{
    public sealed class MapsAbilities
    {
        public bool Go { get; set; }

        public bool Load { get; set; }

        public bool Queue { get; set; }

        public bool Any => Go || Load || Queue;
    }

    // Who may use the Maps tab: each button checked as the rc it sends, so the Groups tab's Maps grants (game, mapRotation, admin maps) decide it.
    public sealed class MapsAccess
    {
        private const string GoSample = MapChangeText.RotationWord + " 1";
        private const string LoadSample = MapChangeText.GameWord + " FortImperial 1";
        private const string QueueSample = "admin " + MapsCommands.Word + " " + MapsCommands.QueueWord + " 1";

        private readonly CoreAccess _core;

        public MapsAccess(CoreAccess core)
        {
            _core = core;
        }

        public bool MayQueue(int playerId) => _core.Check(playerId, QueueSample).IsAllowed;

        public MapsAbilities Of(int playerId) => new()
        {
            Go = _core.Check(playerId, GoSample).IsAllowed, Load = _core.Check(playerId, LoadSample).IsAllowed, Queue = MayQueue(playerId),
        };
    }
}
