namespace Xui.Features.KeyHint
{
    // Written as the game writes its own hints, with the key as a picture from the sheet its lines use, or as a word when that sheet has none.
    public static class HintText
    {
        public const int NoPicture = -1;
        private const string KeyWord = "F5";
        private const string PadWord = "D-pad down";

        public static string Of(bool pad, int picture)
        {
            string key = picture >= 0 ? $"<size=150%><voffset=-4><sprite index={picture} tint=1></voffset></size>" : pad ? PadWord : KeyWord;
            return $"{(pad ? "Hold" : "Press")} '{key}' to open XUI";
        }
    }
}
