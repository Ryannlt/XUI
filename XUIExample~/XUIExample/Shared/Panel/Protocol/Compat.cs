using System.Globalization;

// This file is copied into every module (shared code is copied), so a change goes into every copy and the protocol version.
namespace XUIExample.Shared.Panel.Protocol
{
    // The protocol's version rules (XUI-PROTOCOL.md, Versions):
    // Version (the major) goes up for a change an older reader would draw wrong, Revision (the minor) for an additive key or block an older reader skips.
    // A reader takes its own major and the one before it; a page from a newer major draws as a note instead of drawing wrong.
    public static class Compat
    {
        public const int Version = 2;
        public const int Revision = 2;
        private const int FormsRevision = 1;
        private const int PlacesRevision = 2;
        private const char Dot = '.';

        public static string Text => Of(Version, Revision);

        public static string Of(int major, int minor) => $"{major.ToString(CultureInfo.InvariantCulture)}.{minor.ToString(CultureInfo.InvariantCulture)}";

        // "2.0", "2" or "v2.1"; a v1 XUI's Hello says just "1".
        public static bool TryParse(string text, out int major, out int minor)
        {
            major = minor = 0;
            string trimmed = (text ?? string.Empty).Trim().TrimStart('v');
            int dot = trimmed.IndexOf(Dot);
            string head = dot < 0 ? trimmed : trimmed.Substring(0, dot);
            if (!int.TryParse(head, NumberStyles.None, CultureInfo.InvariantCulture, out major) || major <= 0) return false;

            return dot < 0 || int.TryParse(trimmed.Substring(dot + 1), NumberStyles.None, CultureInfo.InvariantCulture, out minor);
        }

        // A page with no "v" is from before versions were read, which is version 1.
        public static bool Reads(int pageMajor) => pageMajor <= Version && pageMajor >= Version - 1;

        public static bool IsNewer(int pageMajor) => pageMajor > Version;

        public static string NewerNote(int pageMajor) =>
            $"This tab needs a newer XUI (v{pageMajor.ToString(CultureInfo.InvariantCulture)}). This server has v{Version.ToString(CultureInfo.InvariantCulture)}.";

        // A module sends blocks only to an XUI whose Hello says it reads them; anything older gets list pages.
        public static bool ReadsBlocks(string hello) => TryParse(hello, out int major, out _) && major >= Version;

        // Forms, apply, swatches, the color option and segments came in 2.1; an older XUI skips them and would draw a page that can't be used.
        public static bool ReadsForms(string hello) => IsAtLeast(hello, FormsRevision);

        // Shared placement, entry ids, manifests and posted rights came in 2.2; an older XUI draws a placed page as a tab of its own.
        public static bool ReadsPlaces(string hello) => IsAtLeast(hello, PlacesRevision);

        private static bool IsAtLeast(string hello, int revision) =>
            TryParse(hello, out int major, out int minor) && (major > Version || (major == Version && minor >= revision));
    }
}
