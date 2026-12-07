using System.Text;

namespace Xui.Features.Maps.Client
{
    public static class MapsTexts
    {
        public const string NoModMaps = "No mod maps yet. A mod map shows here once a rotation in the config loads one: map_name ModMap with its load_mod line.";
        private const string NoClock = "-1";

        public static string Words(string name)
        {
            var words = new StringBuilder();
            string text = (name ?? string.Empty).Replace('_', ' ');
            for (int i = 0; i < text.Length; i++)
            {
                if (i > 0 && char.IsUpper(text[i]) && char.IsLower(text[i - 1])) words.Append(' ');
                words.Append(text[i]);
            }
            return words.ToString();
        }

        public static (string Label, string Title) NextOf(MapsData data)
        {
            if (data.Status != ConfigStatus.Found || data.HasMapVoting || data.Next < 1 || data.Next > data.Rotations.Count) return (string.Empty, string.Empty);

            return (data.Queued.Number > 0 ? "Queued next" : "Next", MapsRules.TitleOf(data.Rotations[data.Next - 1]));
        }

        public static string Clock(string minutes) => minutes.Length == 0 ? "The game's default" : minutes == NoClock ? "No clock" : $"{minutes} min";

        public static (string Map, string Title, string Weather) PictureOf(MapRotation rotation)
        {
            string real = MapNames.Resolve(rotation.Map);
            bool isPicture = real.Length > 0 && real != MapNames.ModMap;
            return (isPicture ? real : string.Empty, MapsRules.TitleOf(rotation), rotation.Weather);
        }

        public static string NoConfig(MapsData data) => data.Status switch
        {
            ConfigStatus.Reading => "Reading the server config...",
            ConfigStatus.NoName => "XUI doesn't know the server config's name, so it can't list the rotations. Set the host config name in Logs > Setup, or the XUI:LogsHostConfig mod variable; XUI reads the config at the next map. All maps still works.",
            _ => "XUI can't find the server config, so it can't list the rotations. It looks beside the server, and in holdfastnaw-dedicated and configs, for the host config name from Logs > Setup or XUI:LogsHostConfig: the name as given, then with .txt, then serverconfig_<name>.txt. All maps still works.",
        };
    }
}
