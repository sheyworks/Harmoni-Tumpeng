using UnityEngine;

/// <summary>
/// Generates simple 2D sprites at runtime for placeholder shapes when no image asset is provided.
/// </summary>
public static class RuntimeShapeSprite
{
    private static Sprite cachedSquare;
    private static Sprite cachedCircle;

    public static Sprite CreateSolidSprite(int width = 8, int height = 8)
    {
        if (cachedSquare != null)
            return cachedSquare;

        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;

        tex.SetPixels(pixels);
        tex.Apply();
        cachedSquare = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width);
        return cachedSquare;
    }

    public static Sprite CreateCircleSprite(int size = 64)
    {
        if (cachedCircle != null)
            return cachedCircle;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float radius = size * 0.5f;
        Vector2 center = new Vector2(radius, radius);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = Mathf.Clamp01((radius - dist) * 1.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        cachedCircle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedCircle;
    }
}
