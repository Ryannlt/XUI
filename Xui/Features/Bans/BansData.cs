using System.Collections.Generic;

namespace Xui.Features.Bans
{
    // The Bans tab's page data (mockup Mockups\XUI\bans.html), built per viewer: what they may see and do, and the rows to show.
    // Nothing here is a position, so it may go to any group member.
    public sealed class BansData
    {
        public const string Layout = "bans";

        // Server time in Unix seconds, so the client counts time left from the same clock.
        public long Now { get; set; }

        public BansAbilities May { get; set; } = new();

        public BansRulesData Rules { get; set; } = new();

        public List<BanRow> Rows { get; set; } = new();

        public List<RecordRow> Record { get; set; } = new();

        // Who the form can pick: on the server now, then those who left lately.
        public List<FormPlayer> Players { get; set; } = new();
    }

    public sealed class BansAbilities
    {
        public bool Warn { get; set; }

        public bool Kick { get; set; }

        public bool Mute { get; set; }

        public bool Ban { get; set; }

        public bool Record { get; set; }

        public bool Rules { get; set; }

        // Length words this viewer's restrictions let them give.
        public List<string> BanLengths { get; set; } = new();

        public List<string> MuteLengths { get; set; } = new();
    }

    public sealed class BansRulesData
    {
        public int KickAt { get; set; }

        public int BanAt { get; set; }

        public string LadderBan { get; set; } = string.Empty;

        public int WarningDays { get; set; }

        public bool Mirror { get; set; }

        public string Appeal { get; set; } = string.Empty;

        public string GameList { get; set; } = string.Empty;

        public List<string> Reasons { get; set; } = new();
    }

    public enum BanRowKind
    {
        Ban,
        Mute,
        Warning,
        GameList,
    }

    // One ban, mute or warning, or a line of the game's ban list that XUI didn't write.
    public sealed class BanRow
    {
        public BanRowKind Kind { get; set; }

        // chat, voice or both for a mute.
        public string Scope { get; set; } = string.Empty;

        public string BackendId { get; set; } = string.Empty;

        public string SteamId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        public string Details { get; set; } = string.Empty;

        public string By { get; set; } = string.Empty;

        public string ByGroup { get; set; } = string.Empty;

        // Unix seconds; 0 when unknown, as for a game list line.
        public long At { get; set; }

        // Seconds; 0 for good.
        public long Length { get; set; }

        // Unix seconds it was lifted or ran out; 0 while in force.
        public long Ended { get; set; }

        public string LiftedBy { get; set; } = string.Empty;

        public bool InGameList { get; set; }

        // For a warning: its place among the player's warnings, 1 for the oldest, as rc admin unwarn counts.
        public int Number { get; set; }

        public bool MayLift { get; set; }

        public bool IsActive => Ended == 0;
    }

    public sealed class RecordRow
    {
        public long At { get; set; }

        public string Actor { get; set; } = string.Empty;

        public string ActorGroup { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public RecordCategory Category { get; set; }

        public string BackendId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Detail { get; set; } = string.Empty;
    }

    public sealed class FormPlayer
    {
        // -1 once they left.
        public int PlayerId { get; set; } = -1;

        public string BackendId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        // Ranked at or above the viewer, so the form says so before they try.
        public bool Above { get; set; }

        // The run text's target: the player id while on, else the AGS id.
        public string Target => PlayerId >= 0 ? PlayerId.ToString() : BackendId;
    }
}
