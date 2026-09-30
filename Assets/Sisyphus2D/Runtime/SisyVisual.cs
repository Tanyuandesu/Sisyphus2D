using UnityEngine;

namespace Sisyphus2D
{
    // Sprite made on demand at runtime. No Pixel.png, importer, external art or TMPro dependency.
    public static class SisyVisual
    {
        private static Sprite square;
        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    Texture2D source = Texture2D.whiteTexture;
                    square = Sprite.Create(source, new Rect(0f, 0f, source.width, source.height),
                        new Vector2(0.5f, 0.5f), source.width);
                    square.name = "Sisyphus procedural square";
                }
                return square;
            }
        }

        public static SpriteRenderer Setup(SpriteRenderer renderer, Color color, int sortingOrder)
        {
            if (renderer == null) return null;
            // Never overwrite a real sprite on a future production-art prefab.
            if (renderer.sprite == null)
            {
                renderer.sprite = Square;
                renderer.color = color;
            }
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}
