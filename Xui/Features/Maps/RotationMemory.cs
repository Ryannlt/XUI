using Xui.Shared.Storage;

namespace Xui.Features.Maps
{
    // What the Maps tab keeps across map loads, since the mod starts over at each: the rotation XUI last asked for, and the last one it saw playing.
    // Server PlayerPrefs hold it, as nothing here is a setting anyone edits.
    public sealed class RotationMemory
    {
        // Expected after a game command, which loads a map without moving the server's rotation index.
        public const int ByGame = -1;
        private const string Name = "Maps.Rotation";
        private const char Separator = ' ';

        private readonly ISettingsStore _store;

        public RotationMemory(ISettingsStore store)
        {
            _store = store;
        }

        public int Expected { get; private set; }

        public int Last { get; private set; }

        public bool IsLoaded { get; private set; }

        public void Load(System.Action done) => _store.Read(Name, text =>
        {
            Read(text);
            IsLoaded = true;
            done();
        });

        public void Expect(int number)
        {
            Expected = number;
            Save();
        }

        // The rotation found playing; 0 after a game command, which leaves the server's own index where it was.
        public void Saw(int current)
        {
            if (current > 0) Last = current;
            Expected = 0;
            Save();
        }

        public static string Write(int expected, int last) => $"{expected}{Separator}{last}";

        private void Read(string text)
        {
            string[] parts = (text ?? string.Empty).Trim().Split(Separator);
            Expected = parts.Length > 0 && int.TryParse(parts[0], out int expected) ? expected : 0;
            Last = parts.Length > 1 && int.TryParse(parts[1], out int last) ? last : 0;
        }

        private void Save() => _store.Write(Name, Write(Expected, Last));
    }
}
