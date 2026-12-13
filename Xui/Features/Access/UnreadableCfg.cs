namespace Xui.Features.Access
{
    // XUI writes each cfg whole, so one it couldn't read is left alone rather than written over with what little it knows.
    public static class UnreadableCfg
    {
        public static string Refusal(string name) =>
            $"XUI can't read {name}, so it saves nothing over it. Close whatever has the file open or fix its permissions, then change the map.";
    }
}
