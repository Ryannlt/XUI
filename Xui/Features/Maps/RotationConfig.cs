using System.Collections.Generic;

namespace Xui.Features.Maps
{
    public sealed class RotationConfig
    {
        public List<MapRotation> Rotations { get; } = new();

        public List<string> MissingImports { get; } = new();

        // With map_voting_enabled the players vote for the next map, so the rotation order is not what plays next.
        public bool HasMapVoting { get; set; }

        public bool HasRandomStart { get; set; }

        public bool IsFrontlines { get; set; }
    }
}
