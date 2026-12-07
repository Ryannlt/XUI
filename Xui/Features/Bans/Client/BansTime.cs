using System;

namespace Xui.Features.Bans.Client
{
    // How the Bans tab words times: "3 hours ago", "in 21 hours", "Permanent", from the server's clock.
    public static class BansTime
    {
        public static DateTime At(long unixSeconds) => DateTime.UnixEpoch.AddSeconds(unixSeconds);

        public static string Ago(DateTime now, long at) => at <= 0 ? "Unknown" : Short(now - At(at)) + " ago";

        // A row's end: Permanent, in 2 days, or when it ended.
        public static string Ends(DateTime now, BanRow row)
        {
            if (!row.IsActive) return (row.LiftedBy.Length > 0 ? "Lifted " : "Ran out ") + Ago(now, row.Ended);
            if (row.Kind == BanRowKind.GameList || row.Length <= 0) return "Permanent";

            return "in " + Short(At(row.At).AddSeconds(row.Length) - now);
        }

        public static string Date(long at) => at <= 0 ? "Unknown" : BanText.Time(At(at)) + " UTC";

        // The two largest units only, as the mockup's "2 d 4 h".
        public static string Short(TimeSpan span)
        {
            if (span < TimeSpan.Zero) span = TimeSpan.Zero;
            if (span.TotalDays >= 1) return $"{span.Days} d" + (span.Hours > 0 ? $" {span.Hours} h" : string.Empty);
            if (span.TotalHours >= 1) return $"{span.Hours} h" + (span.Minutes > 0 ? $" {span.Minutes} min" : string.Empty);
            return $"{Math.Max(1, span.Minutes)} min";
        }
    }
}
