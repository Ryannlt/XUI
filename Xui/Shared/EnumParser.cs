using System;

namespace Xui.Shared
{
    public static class EnumParser
    {
        // Numbers are refused, so "3" can't silently pick the fourth value, and so are lists, which .NET reads as flags.
        public static bool TryParseStrict<T>(string input, out T result) where T : struct, Enum
        {
            result = default;
            return !int.TryParse(input, out _) && !(input ?? string.Empty).Contains(',') && Enum.TryParse(input, true, out result);
        }
    }
}
