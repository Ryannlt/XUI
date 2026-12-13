using System;

namespace Xui.Shared.Commands
{
    // Which command of a typed rc a callback is about: the game calls once per command joined with ";" but hands over the whole text each time.
    public sealed class RcLines
    {
        private const char Separator = ';';

        private (int Player, string Text) _last;
        private int _next;

        // Empty for an empty part, which the game still calls for.
        public string Next(int playerId, string text)
        {
            string[] lines = (text ?? string.Empty).Split(Separator);
            if (_last != (playerId, text) || _next >= lines.Length) _next = 0;

            _last = (playerId, text);
            return lines[_next++].Trim();
        }
    }
}
