using System;
using Xui.Shared.Access;

namespace Xui.Features.Logs
{
    // Given once, on the first run with logs: every log, chat included, but not the server's files.
    public static class LogDefaults
    {
        public const string Moderator = "moderator";
        private static readonly string[] Grants = { LogsAccess.ViewAccess, LogsAccess.ChatAccess };

        // Leaves a server without a moderator group, or one whose moderators already have a Logs grant, as it is.
        public static bool TryApply(AccessBook book, out string error)
        {
            error = string.Empty;
            AccessGroup moderator = book.Find(Moderator);
            if (moderator == null || moderator.Grants.Exists(IsLogsGrant)) return false;

            moderator.Grants.AddRange(Grants);
            return true;
        }

        private static bool IsLogsGrant(string grant) =>
            Array.Exists(new[] { LogsAccess.ViewAccess, LogsAccess.ChatAccess, LogsAccess.FilesAccess }, g => string.Equals(g, grant, StringComparison.OrdinalIgnoreCase));
    }
}
