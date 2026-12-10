using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Kit
{
    // The game's own TMP sprite sheets, found by name among the loaded assets: pad glyphs, class icons and the like, with nothing shipped in the mod.
    // A picture is cut from the sheet's texture as a sprite of our own, so the game's assets are never changed; the cut sprites go with the panel.
    // A sheet the game hasn't loaded (the Unity preview, a test, a renamed asset) answers null, and the caller draws its own shape.
    public sealed class GameSheets : IDisposable
    {
        private const float Half = 0.5f;
        private const float RetrySeconds = 5f;
        private const char KeySeparator = '|';

        // String keys, not tuples: a tuple key may lack its generic instance under IL2CPP.
        private readonly Dictionary<string, TMP_SpriteAsset> _sheets = new();
        private readonly Dictionary<string, float> _sheetMissedAt = new();
        private readonly Dictionary<string, Sprite> _cut = new();
        private readonly HashSet<string> _noGlyph = new();

        public Sprite Get(string sheet, string name)
        {
            if (sheet == null || name == null) return null;

            string key = sheet + KeySeparator + name;
            if (_cut.TryGetValue(key, out Sprite sprite))
            {
                if (sprite != null && sprite.texture != null) return sprite;
                Forget(key, sprite);
            }

            TMP_SpriteAsset asset = Find(sheet);
            if (asset == null || _noGlyph.Contains(key)) return null;
            sprite = Cut(asset, name);
            if (sprite != null) _cut[key] = sprite;
            else _noGlyph.Add(key);
            return sprite;
        }

        public void Dispose()
        {
            foreach (Sprite sprite in _cut.Values)
                if (sprite != null) Object.Destroy(sprite);
            _cut.Clear();
            _sheets.Clear();
            _sheetMissedAt.Clear();
            _noGlyph.Clear();
        }

        // The game reloaded the sheet under our sprite: the old cut is dropped and cut again from the new texture.
        private void Forget(string key, Sprite sprite)
        {
            if (sprite != null) Object.Destroy(sprite);
            _cut.Remove(key);
        }

        // A sheet that isn't loaded is looked for again only after a few seconds, so a row-by-row redraw doesn't scan every asset each time.
        private TMP_SpriteAsset Find(string sheet)
        {
            if (_sheets.TryGetValue(sheet, out TMP_SpriteAsset known) && known != null) return known;
            if (_sheetMissedAt.TryGetValue(sheet, out float missedAt) && Time.unscaledTime - missedAt < RetrySeconds) return null;

            foreach (TMP_SpriteAsset asset in Resources.FindObjectsOfTypeAll<TMP_SpriteAsset>())
                if (asset.name == sheet) return _sheets[sheet] = asset;
            _sheetMissedAt[sheet] = Time.unscaledTime;
            return null;
        }

        private static Sprite Cut(TMP_SpriteAsset asset, string name)
        {
            if (!(asset.spriteSheet is Texture2D texture)) return null;

            foreach (TMP_SpriteCharacter character in asset.spriteCharacterTable)
            {
                if (character.name != name || character.glyph == null) continue;
                var rect = character.glyph.glyphRect;
                return Sprite.Create(texture, new Rect(rect.x, rect.y, rect.width, rect.height), new Vector2(Half, Half));
            }
            return null;
        }
    }
}
