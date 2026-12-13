using UnityEngine;

namespace PopSign
{
    /// Generates the simple shapes the prototype needs at runtime, so there are no art assets to import.
    /// The sprites are white so that Image.color can tint them.
    public static class SpriteFactory
    {
        static Sprite disc, ring, star, triangle, arrow, rounded, chevron, check;

        /// An up-pointing arrow (head plus shaft). Unlike the near-equilateral triangle, its direction stays readable when rotated.
        public static Sprite Arrow => arrow ??= MakePolygon(128, new[]
        {
            new Vector2(0.5f, 0.96f), new Vector2(0.86f, 0.56f), new Vector2(0.63f, 0.56f), new Vector2(0.63f, 0.06f),
            new Vector2(0.37f, 0.06f), new Vector2(0.37f, 0.56f), new Vector2(0.14f, 0.56f)
        });

        /// Right-pointing chevron (">"). Flip with a negative x scale for "<".
        public static Sprite Chevron => chevron ??= MakePolygon(128, new[]
        {
            new Vector2(0.22f, 0.94f), new Vector2(0.82f, 0.5f), new Vector2(0.22f, 0.06f),
            new Vector2(0.10f, 0.18f), new Vector2(0.58f, 0.5f), new Vector2(0.10f, 0.82f)
        });
        /// Tick mark.
        public static Sprite Check => check ??= MakePolygon(128, new[]
        {
            new Vector2(0.08f, 0.52f), new Vector2(0.22f, 0.66f), new Vector2(0.40f, 0.46f),
            new Vector2(0.80f, 0.88f), new Vector2(0.93f, 0.74f), new Vector2(0.40f, 0.18f)
        });
        public static Sprite Disc => disc ??= MakeDisc(128);
        public static Sprite Ring => ring ??= MakeRing(128, 0.12f);
        public static Sprite Star => star ??= MakePolygon(128, StarPoints());
        public static Sprite Triangle => triangle ??= MakePolygon(128, new[]
        {
            new Vector2(0.5f, 0.92f), new Vector2(0.92f, 0.18f), new Vector2(0.08f, 0.18f)
        });
        /// 9-sliced rounded rectangle. Its corner radius is 32 canvas units when Image.pixelsPerUnitMultiplier = 1.
        public static Sprite Rounded => rounded ??= MakeRounded(32);

        static Texture2D NewTex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        static Sprite MakeDisc(int s)
        {
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            float r = s * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d) * 255)); // 1px anti-aliased edge
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100);
        }

        static Sprite MakeRing(int s, float thicknessFrac)
        {
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            float r = s * 0.5f, inner = r - s * thicknessFrac;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - d) * Mathf.Clamp01(d - inner);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100);
        }

        static Sprite MakeRounded(int radius)
        {
            int s = radius * 2 + 2;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                // Distance from the inner core square (half-size 1px) gives a rounded corner of 'radius'.
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - c) - 1f, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - c) - 1f, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radius - d) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border);
        }

        static Vector2[] StarPoints()
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float rad = (i % 2 == 0) ? 0.48f : 0.2f;
                pts[i] = new Vector2(0.5f + Mathf.Cos(a) * rad, 0.47f + Mathf.Sin(a) * rad);
            }
            return pts;
        }

        /// Fills a polygon (normalised 0..1 coordinates) with 4x4 supersampling for smooth edges.
        static Sprite MakePolygon(int s, Vector2[] poly)
        {
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            const int ss = 4;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    var p = new Vector2((x + (sx + 0.5f) / ss) / s, (y + (sy + 0.5f) / ss) / s);
                    if (Inside(poly, p)) hits++;
                }
                px[y * s + x] = new Color32(255, 255, 255, (byte)(255 * hits / (ss * ss)));
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100);
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }
    }
}
