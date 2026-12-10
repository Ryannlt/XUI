using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Logging;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Maps.View
{
    // Map pictures: the game's own loading pictures where Resources has them, as the P menu and loading screen draw them (Legacy MapLoadingImageHelper).
    // A map with no picture of its own gets the game's Default one, as the game does; a mod map gets a tile tinted by its weather with its initials (Ryan, 2026-12-06).
    public sealed class MapPictures
    {
        private const string Folder = "Map Loading Images/";
        private const string DefaultPicture = "Default";
        private const int MostInitials = 3;
        private const float InitialsShare = 0.4f;

        // The mockup's weather tints: the darker end of each theme, so the initials read on them.
        private static readonly Color Forest = new(0.247f, 0.353f, 0.208f);
        private static readonly Color Snow = new(0.435f, 0.502f, 0.569f);
        private static readonly Color Ocean = new(0.184f, 0.373f, 0.525f);
        private static readonly Color Sand = new(0.49f, 0.384f, 0.22f);
        private static readonly Color City = new(0.243f, 0.227f, 0.22f);

        private static readonly Dictionary<string, Color> Tints = new(StringComparer.OrdinalIgnoreCase)
        {
            { nameof(Forest), Forest }, { nameof(Snow), Snow }, { nameof(Ocean), Ocean }, { nameof(Sand), Sand }, { nameof(City), City },
        };

        private readonly Dictionary<string, Sprite> _found = new(StringComparer.OrdinalIgnoreCase);
        private readonly ModLog _log;
        private bool _hasReported;

        public MapPictures(ModLog log)
        {
            _log = log;
        }

        // The frame's height comes with it, since nothing is laid out yet when the tab is built.
        public void Draw(KitParts w, (GameObject Node, float Height) frame, (string Map, string Title, string Weather) map)
        {
            Sprite sprite = map.Map.Length > 0 ? Find(map.Map) ?? Find(DefaultPicture) : null;
            var image = frame.Node.AddComponent<Image>();
            image.raycastTarget = false;
            if (sprite != null)
            {
                image.sprite = sprite;
                return;
            }
            image.color = TintOf(map.Weather);
            TextMeshProUGUI initials = w.Text(frame.Node.transform, Initials(map.Title), TextStyle.Heading.Aligned(TextAlignmentOptions.Center));
            KitParts.Stretch(initials.rectTransform, 0f);
            initials.fontSize = frame.Height * InitialsShare;
        }

        public static string Initials(string title)
        {
            var letters = new List<char>();
            foreach (string word in (title ?? string.Empty).Split(' ', '\''))
            {
                if (word.Length > 0 && char.IsUpper(word[0]) && letters.Count < MostInitials) letters.Add(word[0]);
            }
            return new string(letters.ToArray());
        }

        private Sprite Find(string map)
        {
            if (_found.TryGetValue(map, out Sprite known)) return known;

            var sprite = Resources.Load(Folder + map, typeof(Sprite)) as Sprite;
            _found[map] = sprite;
            Report(map, sprite != null);
            return sprite;
        }

        // Whether the game's pictures load on HBox at all is only known in game, so the first lookup says.
        private void Report(string map, bool found)
        {
            if (_hasReported) return;

            _hasReported = true;
            if (found) _log.Info($"Map pictures load from the game ({map}).");
            else _log.Info($"No game picture for {map}, so the Maps tab draws tiles with initials.");
        }

        // A map with no weather tint gets Rail, not Raised: a picked tile is Raised, and the backdrop ran into it down past the title (Ryan, 2026-12-10).
        private static Color TintOf(string weather)
        {
            string theme = (weather ?? string.Empty).Split('_')[0];
            return Tints.TryGetValue(theme, out Color tint) ? tint : Palette.Rail;
        }
    }
}
