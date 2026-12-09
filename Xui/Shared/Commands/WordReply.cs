namespace Xui.Shared.Commands
{
    // A handler word's answer: the text the player reads, and whether the word did what was asked, which the panel's wire shows.
    public readonly struct WordReply
    {
        private WordReply(bool ran, string text)
        {
            Ran = ran;
            Text = text ?? string.Empty;
        }

        public bool Ran { get; }

        public string Text { get; }

        public static WordReply Done(string text) => new(true, text);

        public static WordReply Refused(string text) => new(false, text);
    }
}
