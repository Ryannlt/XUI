using System;
using System.Collections.Generic;

namespace Xui.Features.Logs.Client
{
    // The chips under the Logs tab's bar, per mode; the ones off by default are the "only" chips and bots.
    public enum LogChip
    {
        TeamkillsOnly,
        Melee,
        Ranged,
        Artillery,
        Other,
        Bots,
        ChatAll,
        ChatTeam,
        ChatSquad,
        ChatOfficers,
        ChatMusicians,
        ChatSkirmishers,
        ChatArtillery,
        ChatCavalry,
        ChatSappers,
        ChatRegiment,
        ChatRecruitment,
        ChatAdmin,
        Joins,
        Leaves,
        FlaggedOnly,
        Commands,
        Actions,
        Logins,
        Refused,
    }

    // Which rows a mode's chips and the search let through.
    public static class LogFilters
    {
        // Every TextChatChannel by its name; Regiment and Friends never reach mods live, so Regiment chat only shows from the game's chat file.
        private static readonly Dictionary<string, LogChip> Channels = new(StringComparer.OrdinalIgnoreCase)
        {
            { "Round", LogChip.ChatAll }, { "Team", LogChip.ChatTeam }, { "Squad", LogChip.ChatSquad }, { "Officers", LogChip.ChatOfficers },
            { "Musicians", LogChip.ChatMusicians }, { "Skirmishers", LogChip.ChatSkirmishers }, { "Arty", LogChip.ChatArtillery }, { "Cavalry", LogChip.ChatCavalry },
            { "Sappers", LogChip.ChatSappers }, { "Regiment", LogChip.ChatRegiment }, { "Recruitment", LogChip.ChatRecruitment }, { "Admin", LogChip.ChatAdmin },
        };

        public static readonly Dictionary<LogMode, (LogChip Chip, string Label)[]> Chips = new()
        {
            { LogMode.Kills, new[] { (LogChip.TeamkillsOnly, "Teamkills only"), (LogChip.Melee, "Melee"), (LogChip.Ranged, "Ranged"), (LogChip.Artillery, "Artillery and explosives"), (LogChip.Other, "Other"), (LogChip.Bots, "Bots") } },
            { LogMode.Damage, new[] { (LogChip.Ranged, "Firearm"), (LogChip.Melee, "Melee"), (LogChip.Artillery, "Artillery"), (LogChip.Other, "Falls and world") } },
            {
                LogMode.Chat, new[]
                {
                    (LogChip.ChatAll, "All"), (LogChip.ChatTeam, "Team"), (LogChip.ChatSquad, "Squad"), (LogChip.ChatOfficers, "Officers"), (LogChip.ChatMusicians, "Musicians"),
                    (LogChip.ChatSkirmishers, "Skirmishers"), (LogChip.ChatArtillery, "Artillery"), (LogChip.ChatCavalry, "Cavalry"), (LogChip.ChatSappers, "Sappers"),
                    (LogChip.ChatRegiment, "Regiment"), (LogChip.ChatRecruitment, "Recruitment"), (LogChip.ChatAdmin, "Admin"),
                }
            },
            { LogMode.Joins, new[] { (LogChip.Joins, "Joins"), (LogChip.Leaves, "Leaves"), (LogChip.FlaggedOnly, "Flagged only") } },
            { LogMode.Admin, new[] { (LogChip.Commands, "Commands"), (LogChip.Actions, "Actions on players"), (LogChip.Logins, "Logins"), (LogChip.Refused, "Refused") } },
        };

        public static bool Passes(LogRow row, LogMode mode, HashSet<LogChip> off) => mode switch
        {
            LogMode.Kills => Kill(row, off),
            LogMode.Damage => !off.Contains(ChipOf(row.Detail)),
            LogMode.Chat => !Channels.TryGetValue(row.Detail, out LogChip channel) || !off.Contains(channel),
            LogMode.Joins => !off.Contains(row.Kind == LogKind.Join ? LogChip.Joins : LogChip.Leaves) && (off.Contains(LogChip.FlaggedOnly) || row.Has(LogMarks.Flagged)),
            LogMode.Admin => !off.Contains(AdminChip(AdminKinds.Parts(row.Detail).Kind)),
            _ => true,
        };

        // A channel as its chip names it: Round reads All, Arty reads Artillery.
        public static string ChannelLabel(string channel)
        {
            if (!Channels.TryGetValue(channel ?? string.Empty, out LogChip chip)) return channel;

            foreach ((LogChip c, string label) in Chips[LogMode.Chat])
            {
                if (c == chip) return label;
            }
            return channel;
        }

        // Name, regiment tag, id or AGS id of anyone in the row, or words of its text.
        public static bool Matches(LogRow row, string search)
        {
            if (string.IsNullOrEmpty(search)) return true;

            return Has(row.Actor.Name, search) || Has(row.Target.Name, search) || Has(row.Text, search) || Same(row.Actor, search) || Same(row.Target, search);
        }

        private static bool Kill(LogRow row, HashSet<LogChip> off)
        {
            if (!off.Contains(LogChip.TeamkillsOnly) && !row.Has(LogMarks.Teamkill)) return false;
            if (off.Contains(LogChip.Bots) && (row.Actor.IsBot || row.Target.IsBot)) return false;

            return !off.Contains(ChipOf(row.Detail));
        }

        private static LogChip ChipOf(string harm) => Enum.TryParse(harm, out HarmKind kind) ? kind switch
        {
            HarmKind.Melee => LogChip.Melee,
            HarmKind.Ranged => LogChip.Ranged,
            HarmKind.Artillery => LogChip.Artillery,
            _ => LogChip.Other,
        } : LogChip.Other;

        private static LogChip AdminChip(string kind) => kind switch
        {
            AdminKinds.Action => LogChip.Actions,
            AdminKinds.Login => LogChip.Logins,
            AdminKinds.Refused => LogChip.Refused,
            _ => LogChip.Commands,
        };

        private static bool Has(string text, string search) => (text ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool Same(LogPerson person, string search) =>
            person.Id >= 0 && (person.Id.ToString() == search || person.BackendId.StartsWith(search, StringComparison.OrdinalIgnoreCase) && person.BackendId.Length > 0);
    }
}
