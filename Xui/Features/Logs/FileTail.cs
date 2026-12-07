using System;
using System.Collections.Generic;

namespace Xui.Features.Logs
{
    // A page of a log file's last lines, newest first, with every IP hidden.
    public sealed class FileTail
    {
        public const int PageLines = 200;

        public List<string> Lines { get; } = new();

        // Pages the file holds, so the tab knows whether Older can go on.
        public int Pages { get; set; }

        // Empty when it was read; otherwise why not.
        public string Problem { get; set; } = string.Empty;

        // page 0 is the newest PageLines lines.
        public static FileTail Of(string text, int page)
        {
            var tail = new FileTail();
            string[] lines = (text ?? string.Empty).Replace("\r", string.Empty).TrimEnd('\n').Split('\n');
            tail.Pages = Math.Max(1, (lines.Length + PageLines - 1) / PageLines);
            int end = lines.Length - 1 - Math.Max(0, page) * PageLines;
            for (int i = end; i >= 0 && i > end - PageLines; i--) tail.Lines.Add(IpMask.Hide(lines[i]));
            return tail;
        }

        public static FileTail Failed(string problem) => new() { Problem = problem, Pages = 1 };

        // A path as a superadmin typed it: absolute, or relative to the server's own folder.
        public static string FullPath(string path, string serverFolder)
        {
            string clean = (path ?? string.Empty).Trim().Replace('\\', '/');
            if (clean.Length == 0 || clean.StartsWith("/", StringComparison.Ordinal) || clean.Contains(":")) return clean;

            return $"{serverFolder}/{clean}";
        }
    }
}
