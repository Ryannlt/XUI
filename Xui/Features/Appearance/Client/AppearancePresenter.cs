using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Game;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Storage;

namespace Xui.Features.Appearance.Client
{
    // The Appearance section: every pick applies at once and is saved on this machine only, since it reaches no one else (phase 14).
    // A custom color is applied once a drag has settled, so the window is never rebuilt under the pointer or between pad steps.
    public sealed class AppearancePresenter
    {
        public const string PrefsName = "Appearance";
        private const float SettleSeconds = 0.4f;

        private readonly PanelPresenter _panel;
        private readonly ISettingsStore _store;
        private readonly IClock _clock;
        private readonly Func<bool> _isPointerHeld;
        private readonly Dictionary<int, Hsv> _editing = new();
        private readonly Dictionary<int, Color> _was = new();
        private Theme _goodCustom;
        private float _editedAt = -1f;
        private Theme _probe;

        public AppearancePresenter(PanelPresenter panel, ISettingsStore store, (IClock Clock, Func<bool> IsPointerHeld) input)
        {
            _panel = panel;
            _store = store;
            _clock = input.Clock;
            _isPointerHeld = input.IsPointerHeld;
        }

        public event Action FocusChanged;

        public LookChoice Choice { get; private set; } = new();

        // Which custom color the picker edits, in ThemeRoles order.
        public int Role { get; private set; }

        // The row whose help the right column shows.
        public string Focus { get; private set; } = string.Empty;

        public bool IsCustom => Choice.IsCustom;

        public List<string> Problems => IsCustom ? ThemeRules.Problems(Choice.Custom) : new List<string>();

        public void Load() => _store.Read(PrefsName, text =>
        {
            Choice = LookChoice.Parse(text);
            if (IsCustom && Problems.Count == 0) _goodCustom = Choice.Custom.Copy();
            Commit();
        });

        public void SetTheme(string key)
        {
            if (key == LookPresets.Custom && !IsCustom) StartCustom();
            if (key != LookPresets.Custom) Choice.Accent = LookPresets.PresetOf(key)?.Accent ?? Choice.Accent;
            Choice.Theme = key;
            Commit();
        }

        public void SetAccent(string key) => Change(() => Choice.Accent = key);

        public void SetLarge(bool large) => Change(() => Choice.Text = large ? LookPresets.LargeText : LookPresets.NormalText);

        public void SetFont(string key) => Change(() => Choice.Font = key);

        public void SetHeading(string key) => Change(() => Choice.Heading = key);

        public void SetCompact(bool compact) => Change(() => Choice.Compact = compact);

        public void SetSpot(int spot) => Change(() => Choice.Spot = spot);

        public void Reset()
        {
            Choice = new LookChoice();
            _goodCustom = null;
            ForgetEdits();
            Commit();
        }

        public void SetFocus(string row)
        {
            if (row == Focus) return;
            Focus = row;
            FocusChanged?.Invoke();
        }

        public void PickRole(int role)
        {
            Role = Math.Max(0, Math.Min(ThemeRoles.All.Count - 1, role));
            _panel.Refresh();
        }

        // The role's color as the picker holds it, so a gray keeps the hue it was dragged to.
        public Hsv Editing => _editing.TryGetValue(Role, out Hsv hsv) ? hsv : ColorMath.ToHsv(ThemeRoles.All[Role].Get(Choice.Custom));

        // What the role was before this round of editing, for the picker's Was swatch and Back to was.
        public Color Was => RememberWas();

        // Whether the edited role may take a color: only if every pair still reads with the player's other colors (Ryan, 2026-12-10: pick only what is allowed).
        public bool Allows(Hsv hsv)
        {
            if (!IsCustom) return true;
            _probe ??= Choice.Custom.Copy();
            CopyColors(Choice.Custom, _probe);
            ThemeRoles.All[Role].Set(_probe, ColorMath.FromHsv(hsv));
            return ThemeRules.Passes(_probe);
        }

        public void EditColor(Hsv hsv)
        {
            if (!IsCustom) return;
            RememberWas();
            _editing[Role] = hsv;
            ThemeRoles.All[Role].Set(Choice.Custom, ColorMath.FromHsv(hsv));
            ThemeRoles.Derive(Choice.Custom);
            _editedAt = _clock.RealSeconds;
        }

        public void Tick()
        {
            if (_editedAt < 0f || _isPointerHeld() || _clock.RealSeconds - _editedAt < SettleSeconds) return;
            _editedAt = -1f;
            Commit();
        }

        private static void CopyColors(Theme from, Theme to)
        {
            foreach (ThemeRole role in ThemeRoles.All) role.Set(to, role.Get(from));
        }

        private Color RememberWas()
        {
            if (!_was.TryGetValue(Role, out Color was)) _was[Role] = was = ThemeRoles.All[Role].Get(Choice.Custom);
            return was;
        }

        private void Change(Action change)
        {
            change();
            Commit();
        }

        private void StartCustom()
        {
            Choice.Custom = LookPresets.ThemeOf(Choice);
            ThemeRoles.Derive(Choice.Custom);
            _goodCustom = Choice.Custom.Copy();
            ForgetEdits();
        }

        private void ForgetEdits()
        {
            _editing.Clear();
            _was.Clear();
        }

        // A custom theme that breaks a contrast rule is held back: the last one that passed is drawn and saved instead, and the problems are shown.
        private void Commit()
        {
            LookChoice used = Choice.Copy();
            if (IsCustom && Problems.Count == 0) _goodCustom = Choice.Custom.Copy();
            else if (IsCustom) used.Custom = _goodCustom?.Copy();
            if (used.Theme == LookPresets.Custom && used.Custom == null) used.Theme = LookPresets.DefaultTheme;
            _store.Write(PrefsName, used.Format());
            Look.Use(LookPresets.Build(used));
        }
    }
}
