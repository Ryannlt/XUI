using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Logs.View
{
    // Setup, for superadmins: what the panel keeps, what goes in XUI's day files, the marks, the chat echo and the game's own log files, staged and sent on Apply.
    public sealed class LogsSetupView
    {
        private const int NoMax = int.MaxValue;

        private readonly UiKit _kit;
        private readonly LogsPresenter _presenter;
        private readonly StagedForm _form;

        public LogsSetupView(UiKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
            _form = new StagedForm(kit, new StagedRules(presenter.Staged, Current, presenter.Stage));
        }

        public ScrollRect Build(Transform screen)
        {
            ScrollRect scroll = _kit.Frames.Form(screen, "Setup");
            Transform column = scroll.content;
            Kept(column);
            Written(column);
            Marks(column);
            Files(column);
            _kit.Frames.Note(column, "Groups get each log in the Groups tab, under Logs: see logs (kills, damage, joins, admin and rounds), chat log and log files. By default moderators see every log but the server's files. IPs never show in the panel.", TextStyle.SmallDim);
            int count = _presenter.Staged.Count;
            _kit.Frames.ApplyBar(screen, new ApplySpec(ApplySpec.WaitingFor(count), count, (_presenter.Apply, _presenter.Revert)));
            return scroll;
        }

        private void Kept(Transform column)
        {
            Group(column, "Kept for the panel");
            _kit.Frames.Pairs(column, new List<Action<Transform>>
            {
                half => _form.Count(half, new FormRow("Rounds kept", LogRules.RoundsKept, "rounds"), NoMax),
                half => _form.Count(half, new FormRow("Damage kept", LogRules.DamageMinutes, "minutes"), NoMax),
            });
        }

        private void Written(Transform column)
        {
            Group(column, "XUI's day files, in XUI/logs");
            var writes = new List<Action<Transform>>();
            foreach (LogKind kind in LogRules.WrittenKinds) writes.Add(half => _form.Switch(half, new FormRow($"Write {Name(kind)}", LogRules.WritePrefix + kind.ToString().ToLowerInvariant())));
            writes.Add(half => _form.Count(half, new FormRow("Keep day files", LogRules.KeepDays, "days"), NoMax));
            _kit.Frames.Pairs(column, writes);
            _kit.Frames.Note(column, "Chat and admin use skip XUI's file while the game's own chat or admin file is set below, so nothing is written twice. Day files older than Keep day files are deleted at each map load, and 0 keeps them all.", TextStyle.SmallDim);
        }

        private void Marks(Transform column)
        {
            Group(column, "Marks");
            _kit.Frames.Pairs(column, new List<Action<Transform>>
            {
                half => _form.Count(half, new FormRow("Melee window", LogRules.MeleeWindow, "seconds"), NoMax),
                half => _form.Count(half, new FormRow("Melee chain", LogRules.MeleeChain, "meters"), NoMax),
                half => _form.Switch(half, new FormRow("Multicharge check", LogRules.Multicharge)),
                half => _form.Count(half, new FormRow("Riders needed", LogRules.Riders, "riders"), NoMax),
                half => _form.Count(half, new FormRow("Compass range", LogRules.Compass, "meters"), NoMax),
            });
        }

        private void Files(Transform column)
        {
            Group(column, "The game's own log files, as the server's launch line names them");
            _form.Text(column, new FormRow("Host config name", LogRules.HostConfig, "As in output_<name>.txt; XUI then finds holdfastnaw-dedicated's logs"));
            foreach (GameLog log in (GameLog[])Enum.GetValues(typeof(GameLog)))
            {
                _form.Text(column, new FormRow($"{log} log", LogRules.FilePrefix + log.ToString().ToLowerInvariant(), $"The server's {Argument(log)} path"));
            }
        }

        public static string Argument(GameLog log) => log switch
        {
            GameLog.Output => "-logFile",
            GameLog.Chat => "-chatLogFilePath",
            GameLog.Admin => "-adminCommandsLogFilePath",
            GameLog.Players => "-playersLogFilePath",
            _ => "-scoreboardLogFilePath",
        };

        private void Group(Transform column, string name) => _kit.Lists.Heading(column, new HeadingSpec(name));

        private string Current(string rule)
        {
            foreach (var pair in _presenter.Data.Rules)
            {
                if (string.Equals(pair.Key, rule, StringComparison.OrdinalIgnoreCase)) return pair.Value;
            }
            return string.Empty;
        }

        private static string Name(LogKind kind) => kind switch
        {
            LogKind.Kill => "kills",
            LogKind.Hurt => "damage",
            LogKind.Join => "joins and leaves",
            LogKind.Admin => "admin use",
            LogKind.Round => "rounds",
            _ => "chat",
        };
    }
}
