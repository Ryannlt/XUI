using System.Text;

namespace Xui.Features.Logs
{
    // IPs never show in the panel, whatever the viewer's rank (Ryan, 2026-12-02); the game's players file has one on every join line.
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
                text.Append(IsIp(token) ? Hidden : token);
                if (i < line.Length) text.Append(line[i]);
                start = i + 1;
            }
            return text.ToString();
        }

        private static bool IsSplit(char c) => char.IsWhiteSpace(c) || c == '(' || c == ')' || c == '[' || c == ']' || c == ',' || c == '"' || c == '=';

        private static bool IsIp(string token)
        {
            string bare = token.TrimEnd('.');
            return IsIpv4(StripPort(bare)) || IsIpv6(bare);
        }

        private static string StripPort(string token)
        {
            int colon = token.IndexOf(':');
            return colon > 0 && token.IndexOf(':', colon + 1) < 0 ? token.Substring(0, colon) : token;
        }

        private static bool IsIpv4(string token)
        {
            string[] parts = token.Split('.');
            if (parts.Length != Ipv4Parts) return false;

            foreach (string part in parts)
            {
                if (part.Length == 0 || part.Length > MaxOctetDigits || !int.TryParse(part, out int value) || value > byte.MaxValue) return false;
            }
            return true;
        }

        // Hex groups and colons only, as 2a02:c7f:1234::1; a clock like 20:14:05 has digits only and too few groups to pass for one.
        private static bool IsIpv6(string token)
        {
            int colons = 0;
            bool letter = false;
            foreach (char c in token)
            {
                if (c == ':') colons++;
                else if (IsHexLetter(c)) letter = true;
                else if (!char.IsDigit(c)) return false;
            }
            return colons > MinIpv6Colons || (colons == MinIpv6Colons && (letter || token.Contains("::")));
        }

        private static bool IsHexLetter(char c) => (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
    }
}
