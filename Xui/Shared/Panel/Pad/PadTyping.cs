using System.Collections.Generic;
using System.Text;

namespace Xui.Shared.Panel.Pad
{
    // What the pad keyboard has typed; the field only hears it as the text changes and on Done.
    public sealed class PadTyping
    {
        // Letters for names and reasons, then a page of the punctuation rc arguments, tags and messages use.
        public static readonly IReadOnlyList<string> Letters = new[] { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.-" };
        public static readonly IReadOnlyList<string> Symbols = new[] { "1234567890", "!?@#&()[]_", ":;/\\+=*\"%~", "<>{}|^$`,." };

        // The longest run text the wire takes is 512 bytes, so no field needs more.
        public const int MaxLength = 200;

        private readonly StringBuilder _text = new();

        public PadTyping(string start)
        {
            Append(start ?? string.Empty);
        }

        public string Text => _text.ToString();
        public bool IsShifted { get; private set; }
        public bool ShowsSymbols { get; private set; }

        public IReadOnlyList<string> Rows => ShowsSymbols ? Symbols : Letters;

        // Shift lasts one letter, as on a phone keyboard.
        public void Type(char key)
        {
            Append((IsShifted && !ShowsSymbols ? char.ToUpperInvariant(key) : key).ToString());
            IsShifted = false;
        }

        public void Delete()
        {
            if (_text.Length > 0) _text.Length--;
        }

        public void Clear() => _text.Length = 0;

        public void ToggleShift() => IsShifted = !IsShifted;

        public void ToggleSymbols() => ShowsSymbols = !ShowsSymbols;

        public string KeyLabel(char key) => IsShifted && !ShowsSymbols ? char.ToUpperInvariant(key).ToString() : key.ToString();

        private void Append(string text)
        {
            int room = MaxLength - _text.Length;
            if (room > 0) _text.Append(text.Length <= room ? text : text.Substring(0, room));
        }
    }
}
