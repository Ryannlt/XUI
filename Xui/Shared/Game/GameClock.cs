using System;
using UnityEngine;

namespace Xui.Shared.Game
{
    public sealed class GameClock : IClock
    {
        public float GameSeconds => Time.time;

        public float RealSeconds => Time.realtimeSinceStartup;

        public DateTime UtcNow => DateTime.UtcNow;
    }
}
