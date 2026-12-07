namespace Xui.Features.Maps
{
    public enum ConfigStatus
    {
        Reading,
        NoName,
        NotFound,
        Found,
    }

    public sealed class QueuedRotation
    {
        public int Number { get; set; }

        // Both empty, or both a faction the rotation's mode allows.
        public string Attacking { get; set; } = string.Empty;

        public string Defending { get; set; } = string.Empty;

        public bool HasSides => Attacking.Length > 0 && Defending.Length > 0;
    }

    public sealed class MapsState
    {
        public ConfigStatus Status { get; set; } = ConfigStatus.Reading;

        public string FileName { get; set; } = string.Empty;

        public RotationConfig Config { get; set; } = new();

        public string LoadedMap { get; set; } = string.Empty;

        // 0 while unknown, and when the map was loaded with game.
        public int Current { get; set; }

        // The last rotation seen playing before this map, where the game goes on from after a game command.
        public int Last { get; set; }

        public bool IsByGame { get; set; }

        // Null when nothing is queued; lost at the next map load, as it is used by then.
        public QueuedRotation Queued { get; set; }

        public int Count => Config.Rotations.Count;

        public int Next => Queued?.Number ?? CurrentRotation.After(Current > 0 ? Current : Last, Count);

        public MapRotation Rotation(int number) => number >= 1 && number <= Count ? Config.Rotations[number - 1] : null;
    }
}
