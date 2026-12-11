using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Appearance.Client
{
    // One color a player sets in a custom theme, by its plain name.
    public sealed class ThemeRole
    {
        public ThemeRole(string name, Func<Theme, Color> get, Action<Theme, Color> set)
        {
            Name = name;
            Get = get;
            Set = set;
        }

        public string Name { get; }
        public Func<Theme, Color> Get { get; }
        public Action<Theme, Color> Set { get; }
    }

    // The six colors a custom theme sets (Ryan, 2026-12-10, mockup appearance.html); Rail and Faint follow from them.
    public static class ThemeRoles
    {
        private const float RailShade = 0.65f;
        private const float FaintToward = 0.4f;

        public static readonly IReadOnlyList<ThemeRole> All = new List<ThemeRole>
        {
            new("Background", t => t.Window, (t, c) => t.Window = c),
            new("Panels", t => t.Raised, (t, c) => t.Raised = c),
            new("Lines", t => t.Line, (t, c) => t.Line = c),
            new("Text", t => t.Ink, (t, c) => t.Ink = c),
            new("Secondary text", t => t.Dim, (t, c) => t.Dim = c),
            new("Accent", t => t.Accent, (t, c) => t.Accent = c),
        };

        // Rail is a darker Background; Faint, for disabled labels only, sits between Secondary text and Background.
        public static void Derive(Theme theme)
        {
            theme.Rail = theme.Window * RailShade;
            theme.Rail = new Color(theme.Rail.r, theme.Rail.g, theme.Rail.b, 1f);
            theme.Faint = Color.Lerp(theme.Dim, theme.Window, FaintToward);
        }
    }
}
