using System.Collections.Generic;
using System.Globalization;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // One run of a command, handed to your method once the player's right to run it and every value have been checked.
    public sealed class CommandCall
    {
        private readonly Dictionary<string, string> _values;

        public CommandCall(int playerId, PlayerRights rights, Dictionary<string, string> values)
        {
            PlayerId = playerId;
            Rights = rights;
            _values = values;
        }

        // Who ran it.
        public int PlayerId { get; }

        // Ask Rights.SeesPositions before you tell this player where anyone is.
        public PlayerRights Rights { get; }

        // What the player is told, in XUI's bottom line or as a private message after a typed rc. "Done." when you leave it empty.
        public string Answer { get; private set; } = string.Empty;

        public bool IsRefused { get; private set; }

        // An optional value that was left out is empty text, 0 or off.
        public string Text(string option) => _values.TryGetValue(option, out string value) ? value : string.Empty;

        public double Number(string option) => OptionReader.TryNumber(Text(option), out double number) ? number : 0;

        public int Player(string option) => int.TryParse(Text(option), NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : -1;

        public bool IsOn(string option) => Text(option) == OptionReader.On;

        public void Reply(string answer) => Answer = answer;

        // Say what went wrong and what to do about it.
        public void Refuse(string why)
        {
            Answer = why;
            IsRefused = true;
        }
    }
}
