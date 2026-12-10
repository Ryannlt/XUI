using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Bans.View
{
    // Rules, for superadmins: the warning steps, the game's ban list, the appeal line and the form's reasons, staged and sent on Apply.
    public sealed class BansRulesView
    {
        private const int MaxWarnings = 20;
        private const int MaxDays = 365;

        private readonly UiKit _kit;
        private readonly BansPresenter _presenter;
        private readonly StagedForm _form;

        public BansRulesView(UiKit kit, BansPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
            _form = new StagedForm(kit, new StagedRules(presenter.Staged, CurrentOf, presenter.Stage));
        }

        private BansRulesData Rules => _presenter.Data.Rules;

        public void Build(Transform screen)
        {
            Transform column = _kit.Frames.Form(screen, "Rules").content;
            Warnings(column);
            Bans(column);
            _kit.Lists.Heading(column, new HeadingSpec("Reasons shown in the form"));
            _form.Text(column, new FormRow("Reasons", RuleLines.Reasons, "Teamkilling, Toxic chat, Mic spam"));
            _kit.Frames.Note(column, "Who may warn, kick, mute, ban, lift and see the tab and record is set per group in the Groups tab, under Bans. A restriction on Length caps how long a group may ban or mute.", TextStyle.SmallDim);
            int count = _presenter.Staged.Count;
            _kit.Frames.ApplyBar(screen, new ApplySpec(ApplySpec.WaitingFor(count), count, (_presenter.ApplyRules, _presenter.RevertRules)));
        }

        private void Warnings(Transform column)
        {
            _kit.Lists.Heading(column, new HeadingSpec("Warnings"));
            _kit.Frames.Pairs(column, new List<Action<Transform>>
            {
                half => _form.Count(half, new FormRow("Kick at", RuleLines.KickAt, "warnings, 0 never"), MaxWarnings),
                half => _form.Count(half, new FormRow("Ban at", RuleLines.BanAt, "warnings, 0 never"), MaxWarnings),
                Ladder,
                half => _form.Count(half, new FormRow("Warnings last", RuleLines.WarningDays, "days"), MaxDays),
            });
        }

        private void Bans(Transform column)
        {
            _kit.Lists.Heading(column, new HeadingSpec("Bans"));
            _kit.Frames.Pairs(column, new List<Action<Transform>>
            {
                half => _form.Switch(half, new FormRow("Permanent to game list", RuleLines.Mirror)),
                half => _form.Text(half, new FormRow("Appeal line", RuleLines.Appeal, "Appeal on our Discord, #appeals.")),
            });
            _form.Text(column, new FormRow("Game ban list file", RuleLines.GameList, "The -bannedPlayersFilePath the server starts with"));
        }

        private void Ladder(Transform column)
        {
            var choices = new List<PanelChoice>();
            foreach (string word in SanctionLength.Common) choices.Add(new PanelChoice { Value = word, Label = SanctionLength.TryParse(word, out TimeSpan length) ? SanctionLength.Text(length) : word });
            _form.Choice(column, new FormRow("Warning ban length", RuleLines.LadderBan), choices);
        }

        // What the server holds for each rule, in the words the rule line takes.
        private string CurrentOf(string rule) => rule switch
        {
            RuleLines.KickAt => NumberText.Of(Rules.KickAt),
            RuleLines.BanAt => NumberText.Of(Rules.BanAt),
            RuleLines.WarningDays => NumberText.Of(Rules.WarningDays),
            RuleLines.LadderBan => Rules.LadderBan,
            RuleLines.Mirror => Rules.Mirror ? "on" : "off",
            RuleLines.Appeal => Rules.Appeal,
            RuleLines.GameList => Rules.GameList,
            RuleLines.Reasons => string.Join(", ", Rules.Reasons),
            _ => string.Empty,
        };
    }
}
