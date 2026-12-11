using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Kit
{
    // Hatches the parts of the color square and hue strip a picker may not reach, so a player sees where they can't go instead of being told after (Ryan, 2026-12-10).
    // One square and one strip are on screen at a time, so each texture is made once and repainted in place.
    public sealed class FenceMarks : IDisposable
    {
        private const int CellPixels = 4;
        private const int HueCellPixels = 2;
        private const int HueHeight = 8;
        private const int HatchPeriod = 6;
        private const int HatchLine = 2;
        private const float PixelsPerUnit = 100f;
        private const float Middle = 0.5f;
        private static readonly Color32 Open = new(0, 0, 0, 0);
        private static readonly Color32 Veil = new(0, 0, 0, 115);
        private static readonly Color32 Stripe = new(190, 190, 190, 150);

        private Texture2D _square;
        private Texture2D _hues;
        private Sprite _squareSprite;
        private Sprite _hueSprite;

        public Sprite Square(bool[] open)
        {
            if (_square == null) _square = Make(ColorFence.SquareColumns * CellPixels, ColorFence.SquareRows * CellPixels, out _squareSprite);
            Paint(_square, open, ColorFence.SquareColumns);
            return _squareSprite;
        }

        public Sprite Hues(bool[] open)
        {
            if (_hues == null) _hues = Make(ColorFence.HueSamples * HueCellPixels, HueHeight, out _hueSprite);
            Paint(_hues, open, ColorFence.HueSamples);
            return _hueSprite;
        }

        public void Dispose()
        {
            foreach (Object made in new Object[] { _squareSprite, _hueSprite, _square, _hues })
            {
                if (made != null) Object.Destroy(made);
            }
        }

        private static Texture2D Make(int width, int height, out Sprite sprite)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(Middle, Middle), PixelsPerUnit);
            return texture;
        }

        // Rows count up from the bottom, as the square's brightness does.
        private static void Paint(Texture2D texture, bool[] open, int columns)
        {
            int rows = open.Length / columns, cellWidth = texture.width / columns, cellHeight = texture.height / rows;
            var pixels = new Color32[texture.width * texture.height];
            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    bool isOpen = open[y / cellHeight * columns + x / cellWidth];
                    pixels[y * texture.width + x] = isOpen ? Open : (x + y) % HatchPeriod < HatchLine ? Stripe : Veil;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
        }
    }
}
