using System;
using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Access;
using Xui.Shared.Game;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Bans
{
    // The Bans tab, one page drawn by the client's BansView, built per viewer: only what their group may see, and a lift button only where they may lift.
    // Seeing it is the admin bans grant, and the record the admin record grant, so each server decides who sees them (Ryan, 2026-12-01).
    public sealed class BansPages : IPageSource
    {
        private const string Tab = "Bans";
        private const string Icon = "B";
        private const int Order = 6;
        private const int MaxRecordRows = 300;

        private readonly BanStore _store;
        private readonly BanAccess _access;
        private readonly GameBanList _gameList;
        private readonly RecentPlayers _recent;
        private readonly AccessGate _gate;
        private readonly PlayerRegistry _players;
        private readonly IClock _clock;

        public BansPages(BansParts parts)
        {
            _store = parts.Store;
            _access = parts.Rights;
            _gameList = parts.GameList;
            _recent = parts.Recent;
            _gate = parts.Context.Access;
            _players = parts.Context.Players;
            _clock = parts.Context.Clock;
        }

        public List<PanelPage> For(int playerId)
        {
            if (!_access.MayView(playerId)) return new List<PanelPage> { PanelPages.Denied(CorePages.Module, Tab, Icon, Order) };

            var page = new PanelPage
            {
                Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Layout = BansData.Layout, Data = BansCodec.Write(Data(playerId)),
                Empty = "No one is banned, muted or warned.",
            };
            return new List<PanelPage> { page };
        }

        private BansData Data(int viewerId)
        {
            DateTime now = _clock.UtcNow;
            var data = new BansData { Now = Unix(now), May = Abilities(viewerId), Rules = RulesData(_store.Book.Rules) };
            foreach (Sanction sanction in _store.Book.Sanctions) data.Rows.Add(RowOf(sanction, viewerId, now));
            NumberWarnings(data.Rows);
            AddGameLines(data.Rows, viewerId);
            if (data.May.Record) AddRecord(data.Record);
            AddPlayers(data.Players, viewerId);
            return data;
        }

        private BansAbilities Abilities(int viewerId)
        {
            var may = new BansAbilities
            {
                Warn = _access.MayGive(viewerId, "warn"), Kick = _access.MayGive(viewerId, "kick"), Record = _access.MaySeeRecord(viewerId), Rules = _access.IsSuperadmin(viewerId),
            };
            foreach (string length in SanctionLength.Common)
            {
                if (_access.MayGiveLength(viewerId, "ban", length)) may.BanLengths.Add(length);
                if (_access.MayGiveLength(viewerId, "mute", length)) may.MuteLengths.Add(length);
            }
            may.Ban = may.BanLengths.Count > 0;
            may.Mute = may.MuteLengths.Count > 0;
            return may;
        }

        private static BansRulesData RulesData(BanRules rules) => new()
        {
            KickAt = rules.KickAt, BanAt = rules.BanAt, LadderBan = SanctionLength.Word(rules.LadderBan), WarningDays = rules.WarningDays, Mirror = rules.MirrorPermanent,
            Appeal = rules.Appeal, GameList = rules.GameList, Reasons = new List<string>(rules.Reasons),
        };

        private BanRow RowOf(Sanction s, int viewerId, DateTime now)
        {
            bool active = s.Kind == SanctionKind.Warning ? s.LiftedAt == null && now < s.At + _store.Book.Rules.WarningLife : s.IsActive(now);
            return new BanRow
            {
                Kind = (BanRowKind)s.Kind, Scope = s.Kind == SanctionKind.Mute ? BanText.ScopeWord(s.Scope) : string.Empty, BackendId = s.Target.BackendId,
                SteamId = s.Target.SteamId == 0 ? string.Empty : s.Target.SteamId.ToString(), Name = s.Target.Name, Reason = s.Reason, Details = s.Details,
                By = s.Issuer.Name, ByGroup = s.Issuer.Group, At = Unix(s.At), Length = (long)s.Length.TotalSeconds, Ended = active ? 0 : Unix(s.Kind == SanctionKind.Warning ? EndOfWarning(s) : s.EndedAt),
                LiftedBy = s.LiftedBy, InGameList = s.InGameList, MayLift = active && _access.RefusalToLift(viewerId, LiftWord(s.Kind), s).Length == 0,
            };
        }

        private DateTime EndOfWarning(Sanction warning) => warning.LiftedAt ?? warning.At + _store.Book.Rules.WarningLife;

        // Each player's warnings counted from 1 in the order kept, which is what rc admin unwarn takes.
        private static void NumberWarnings(List<BanRow> rows)
        {
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (BanRow row in rows)
            {
                if (row.Kind != BanRowKind.Warning) continue;

                counts.TryGetValue(row.BackendId, out int count);
                row.Number = counts[row.BackendId] = count + 1;
            }
        }

        // Lines of the game's list that no XUI ban put there, as bans from before XUI or from the game's own ban.
        private void AddGameLines(List<BanRow> rows, int viewerId)
        {
            foreach (GameBan line in _gameList.Lines)
            {
                if (rows.Exists(row => row.Kind == BanRowKind.Ban && row.IsActive && (row.BackendId == line.Id || row.SteamId == line.Id))) continue;

                rows.Add(new BanRow { Kind = BanRowKind.GameList, BackendId = line.Id, Name = line.Name.Length > 0 ? line.Name : line.Id, InGameList = true, MayLift = _access.IsSuperadmin(viewerId) });
            }
        }

        private void AddRecord(List<RecordRow> rows)
        {
            List<RecordEntry> entries = _store.Record.Entries;
            for (int i = Math.Max(0, entries.Count - MaxRecordRows); i < entries.Count; i++)
            {
                RecordEntry e = entries[i];
                rows.Add(new RecordRow { At = Unix(e.At), Actor = e.Actor, ActorGroup = e.ActorGroup, Action = e.Action, Category = e.Category, BackendId = e.TargetId, Name = e.TargetName, Detail = e.Detail });
            }
        }

        private void AddPlayers(List<FormPlayer> players, int viewerId)
        {
            foreach (IPlayer player in _players.All)
            {
                if (player is Player human) players.Add(new FormPlayer { PlayerId = human.PlayerId, BackendId = human.BackendId, Name = human.Name, Above = !_gate.MayTarget(viewerId, human.PlayerId) || human.PlayerId == viewerId });
            }
            foreach (SanctionTarget left in _recent.Left())
            {
                bool above = !_gate.Rules.MayTarget(_gate.SubjectOf(viewerId), new AccessSubject(false, left.BackendId));
                players.Add(new FormPlayer { BackendId = left.BackendId, Name = left.Name, Above = above });
            }
        }

        private static string LiftWord(SanctionKind kind) => kind switch
        {
            SanctionKind.Ban => "unban",
            SanctionKind.Mute => "unmute",
            _ => "unwarn",
        };

        private static long Unix(DateTime time) => (long)(time - DateTime.UnixEpoch).TotalSeconds;
    }
}
