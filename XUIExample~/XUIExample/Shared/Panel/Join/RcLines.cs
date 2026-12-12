using System;

namespace XUIExample.Shared.Panel.Join
{
    // Which command of a typed rc this callback is about. The game calls once per command joined with ";" but hands over the whole text each time, so running the text as it comes would run every command several times.
    public sealed class RcLines
    {
        private const char Separator = ';';

        private (int Player, string Text) _last;
        private int _next;

        public string Next(int playerId, string text)
        {
            string[] lines = (text ?? string.Empty).Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) return string.Empty;
            if (_last != (playerId, text) || _next >= lines.Length) _next = 0;

            _last = (playerId, text);
            return lines[_next++].Trim();
        }
    }
}
