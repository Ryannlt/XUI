using System.Text;

namespace Xui.Features.Logs
{
    // IPs never show in the panel, whatever the viewer's rank, and the game's players file has one on every join line.
    public static class IpMask
    {
        public const string Hidden = "IP hidden";
        private const int Ipv4Parts = 4;
        private const int MinIpv6Colons = 2;
        private const int MaxOctetDigits = 3;

        public static string Hide(string line)
        {
            var text = new StringBuilder(line.Length);
            int start = 0;
            for (int i = 0; i <= line.Length; i++)
            {
                if (i < line.Length && !IsSplit(line[i])) continue;
                string token = line.Substring(start, i - start);
                text.Append(IsIpv6(token.TrimEnd('.')) ? Hidden : WithoutIpv4(token));
                if (i < line.Length) text.Append(line[i]);
                start = i + 1;
            }

            return text.ToString();
        }

        private static bool IsSplit(char c) => char.IsWhiteSpace(c) || "()[]<>{},;=|'\"".IndexOf(c) >= 0;

        // An IPv4 address anywhere in the word, as in "IP:1.2.3.4:20100".
        private static string WithoutIpv4(string word)
        {
            var text = new StringBuilder(word.Length);
            int at = 0;
            while (at < word.Length)
            {
                int end = at;
                while (end < word.Length && (IsDigit(word[end]) || word[end] == '.')) end++;
                string run = word.Substring(at, end - at);
                text.Append(IsIpv4(run.Trim('.')) ? Hidden : run);
                if (end < word.Length) text.Append(word[end]);
                at = end + 1;
            }

            return text.ToString();
        }

        private static bool IsIpv4(string token)
        {
            string[] parts = token.Split('.');
            return parts.Length == Ipv4Parts && System.Array.TrueForAll(parts, part => part.Length > 0 && part.Length <= MaxOctetDigits && int.Parse(part) <= byte.MaxValue);
        }

        // char.IsDigit also takes the digits of other scripts, which int.Parse throws on.
        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        // Hex groups and colons only, as 2a02:c7f:1234::1; a clock like 20:14:05 has digits only and too few groups to pass for one.
        private static bool IsIpv6(string token)
        {
            int colons = 0;
            bool letter = false;
            foreach (char c in token)
            {
                if (c == ':') colons++;
                else if (IsHexLetter(c)) letter = true;
                else if (!IsDigit(c)) return false;
            }
            return colons > MinIpv6Colons || (colons == MinIpv6Colons && (letter || token.Contains("::")));
        }

        private static bool IsHexLetter(char c) => (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
    }
}
