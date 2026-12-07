using System.Collections.Generic;
using UnityEngine;

namespace GardenArcade.UI
{
    /// <summary>
    /// Harici görsel paketlerine ve telifli asset'lere ihtiyaç duymadan,
    /// kod ile sıfırdan pürüzsüz (anti-aliased), retina keskinliğinde 9-slice paneller,
    /// butonlar, sanal joystick ve vektörel UI ikonları (Para, Çanta, Yıldız, Hız, Orak, İşçi, Kapat) üreten yardımcı sınıf.
    /// </summary>
    public static class UISpriteUtility
    {
        private static Sprite cachedRoundedRectSprite;
        private static Sprite cachedButtonSprite;
        private static Sprite cachedCircleSprite;
        private static Sprite cachedJoystickRingSprite;
        private static Sprite cachedJoystickKnobSprite;

        // İkonlar
        private static Sprite cachedCoinIcon;
        private static Sprite cachedBackpackIcon;
        private static Sprite cachedStarIcon;
        private static Sprite cachedSpeedIcon;
        private static Sprite cachedScytheIcon;
        private static Sprite cachedWorkerIcon;
        private static Sprite cachedCloseIcon;
        private static Sprite cachedCartIcon;
        private static Sprite cachedShovelIcon;
        private static Sprite cachedAxeIcon;

        public static Sprite GetRoundedRectSprite(int size = 64, int cornerRadius = 16)
        {
            if (cachedRoundedRectSprite != null) return cachedRoundedRectSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float r = cornerRadius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0;
                    float dy = 0;

                    if (x < r) dx = r - x;
                    else if (x > size - 1 - r) dx = x - (size - 1 - r);

                    if (y < r) dy = r - y;
                    else if (y > size - 1 - r) dy = y - (size - 1 - r);

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 1f;

                    if (dist > r)
                    {
                        alpha = Mathf.Clamp01(1f - (dist - r));
                    }

                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Vector4 border = new Vector4(r, r, r, r);
            cachedRoundedRectSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            return cachedRoundedRectSprite;
        }

        public static Sprite GetButtonSprite(int size = 64, int cornerRadius = 18)
        {
            if (cachedButtonSprite != null) return cachedButtonSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float r = cornerRadius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0, dy = 0;
                    if (x < r) dx = r - x;
                    else if (x > size - 1 - r) dx = x - (size - 1 - r);

                    if (y < r) dy = r - y;
                    else if (y > size - 1 - r) dy = y - (size - 1 - r);

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = (dist > r) ? Mathf.Clamp01(1f - (dist - r)) : 1f;

                    // Üstten hafif parlaklık gradyanı (Subtle 3D pill button feel)
                    float vFactor = Mathf.Lerp(0.92f, 1.08f, (float)y / size);
                    colors[y * size + x] = new Color(vFactor, vFactor, vFactor, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Vector4 border = new Vector4(r, r, r, r);
            cachedButtonSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            return cachedButtonSprite;
        }

        public static Sprite GetCircleSprite(int size = 64)
        {
            if (cachedCircleSprite != null) return cachedCircleSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = center;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedCircleSprite;
        }

        public static Sprite GetJoystickRingSprite(int size = 128)
        {
            if (cachedJoystickRingSprite != null) return cachedJoystickRingSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float outerR = center - 1f;
            float innerR = outerR * 0.65f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = 0f;

                    if (dist <= outerR && dist >= innerR)
                    {
                        float edgeOut = Mathf.Clamp01(outerR - dist + 0.5f);
                        float edgeIn = Mathf.Clamp01(dist - innerR + 0.5f);
                        alpha = Mathf.Min(edgeOut, edgeIn) * 0.55f;
                    }

                    colors[y * size + x] = new Color(0.12f, 0.18f, 0.25f, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            cachedJoystickRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedJoystickRingSprite;
        }

        public static Sprite GetJoystickKnobSprite(int size = 96)
        {
            if (cachedJoystickKnobSprite != null) return cachedJoystickKnobSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = center - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    float rim = Mathf.Clamp01(dist / radius);
                    Color c = Color.Lerp(new Color(0.95f, 0.98f, 1.0f, 0.9f), new Color(0.65f, 0.75f, 0.88f, 0.9f), rim);
                    c.a *= alpha;
                    colors[y * size + x] = c;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            cachedJoystickKnobSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedJoystickKnobSprite;
        }

        public static Sprite GetCoinIcon(int size = 64)
        {
            if (cachedCoinIcon != null) return cachedCoinIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = center - 1f;
            float innerRing = radius * 0.75f;

            Color goldMain = new Color(1.0f, 0.82f, 0.12f);
            Color goldRim = new Color(0.85f, 0.62f, 0.05f);
            Color goldCenter = new Color(1.0f, 0.92f, 0.35f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);

                    Color c = Color.clear;
                    if (alpha > 0.01f)
                    {
                        if (dist > innerRing)
                        {
                            c = Color.Lerp(goldMain, goldRim, (dist - innerRing) / (radius - innerRing));
                        }
                        else
                        {
                            // Orta kabartma & $ sembolü için basit şık çizim
                            bool isBar = Mathf.Abs(x - center) <= 2.5f && Mathf.Abs(y - center) <= radius * 0.55f;
                            bool isRing = Mathf.Abs(dist - innerRing * 0.55f) <= 2.2f;
                            c = (isBar || isRing) ? goldRim : goldCenter;
                        }
                        c.a = alpha;
                    }
                    colors[y * size + x] = c;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedCoinIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedCoinIcon;
        }

        public static Sprite GetBackpackIcon(int size = 64)
        {
            if (cachedBackpackIcon != null) return cachedBackpackIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            Color packColor = new Color(0.95f, 0.62f, 0.22f);
            Color pocketColor = new Color(0.82f, 0.48f, 0.14f);
            Color strapColor = new Color(0.35f, 0.24f, 0.16f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;
                    Color c = Color.clear;

                    // Çanta ana gövdesi
                    if (nx >= 0.22f && nx <= 0.78f && ny >= 0.15f && ny <= 0.75f)
                    {
                        // Ön cep
                        if (nx >= 0.32f && nx <= 0.68f && ny >= 0.22f && ny <= 0.50f)
                            c = pocketColor;
                        else
                            c = packColor;
                    }
                    // Üst kulp / askı
                    else if (nx >= 0.38f && nx <= 0.62f && ny >= 0.75f && ny <= 0.88f)
                    {
                        if (nx < 0.44f || nx > 0.56f || ny > 0.82f)
                            c = strapColor;
                    }

                    colors[y * size + x] = c;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedBackpackIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedBackpackIcon;
        }

        public static Sprite GetStarIcon(int size = 64)
        {
            if (cachedStarIcon != null) return cachedStarIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float center = (size - 1) * 0.5f;
            Color starCol = new Color(1.0f, 0.86f, 0.18f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float angle = Mathf.Atan2(dy, dx);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    // 5 köşeli yıldız polar eğrisi
                    float starR = (center - 3f) * (0.65f + 0.35f * Mathf.Cos(5f * angle));
                    float alpha = Mathf.Clamp01(starR - r + 0.5f);

                    colors[y * size + x] = new Color(starCol.r, starCol.g, starCol.b, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedStarIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedStarIcon;
        }

        public static Sprite GetSpeedIcon(int size = 64)
        {
            if (cachedSpeedIcon != null) return cachedSpeedIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            Color boltCol = new Color(0.25f, 0.85f, 1.0f); // Canlı neon camgöbeği

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    // Şimşek / Yıldırım geometrisi
                    bool inUpper = (ny >= 0.45f && ny <= 0.85f && nx >= (0.35f + (ny - 0.45f) * 0.4f) && nx <= (0.65f + (ny - 0.45f) * 0.4f));
                    bool inLower = (ny >= 0.15f && ny <= 0.55f && nx >= (0.25f + (ny - 0.15f) * 0.45f) && nx <= (0.55f + (ny - 0.15f) * 0.45f));

                    colors[y * size + x] = (inUpper || inLower) ? boltCol : Color.clear;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedSpeedIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedSpeedIcon;
        }

        public static Sprite GetScytheIcon(int size = 64)
        {
            if (cachedScytheIcon != null) return cachedScytheIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            Color bladeCol = new Color(0.95f, 0.95f, 0.98f);
            Color shaftCol = new Color(0.65f, 0.45f, 0.28f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    // Sap (Çapraz ahşap)
                    bool inShaft = Mathf.Abs((nx + ny) - 0.95f) <= 0.045f && ny >= 0.15f && ny <= 0.80f;
                    // Bıçak (Üstte kavisli orak çeliği)
                    float distCurve = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.35f, 0.65f));
                    bool inBlade = distCurve >= 0.22f && distCurve <= 0.32f && nx >= 0.30f && ny >= 0.65f;

                    if (inBlade) colors[y * size + x] = bladeCol;
                    else if (inShaft) colors[y * size + x] = shaftCol;
                    else colors[y * size + x] = Color.clear;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedScytheIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedScytheIcon;
        }

        public static Sprite GetWorkerIcon(int size = 64)
        {
            if (cachedWorkerIcon != null) return cachedWorkerIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            Color skinCol = new Color(0.98f, 0.82f, 0.68f);
            Color hatCol = new Color(0.98f, 0.72f, 0.12f); // Sarı işçi bareti
            Color shirtCol = new Color(0.22f, 0.65f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    // Kafa
                    float headDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.62f));
                    // Baret
                    bool inHat = ny >= 0.66f && ny <= 0.82f && Mathf.Abs(nx - 0.5f) <= 0.22f;
                    // Gövde
                    bool inTorso = ny >= 0.15f && ny <= 0.45f && Mathf.Abs(nx - 0.5f) <= 0.28f;

                    if (inHat) colors[y * size + x] = hatCol;
                    else if (headDist <= 0.14f) colors[y * size + x] = skinCol;
                    else if (inTorso) colors[y * size + x] = shirtCol;
                    else colors[y * size + x] = Color.clear;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedWorkerIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedWorkerIcon;
        }

        public static Sprite GetCloseIcon(int size = 64)
        {
            if (cachedCloseIcon != null) return cachedCloseIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            float center = (size - 1) * 0.5f;
            Color crossCol = Color.white;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - center);
                    float dy = Mathf.Abs(y - center);
                    float d1 = Mathf.Abs(dx - dy);

                    bool inCross = d1 <= 3.2f && (dx + dy) <= center * 1.3f;
                    colors[y * size + x] = inCross ? crossCol : Color.clear;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedCloseIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedCloseIcon;
        }

        public static Sprite GetCartIcon(int size = 64)
        {
            if (cachedCartIcon != null) return cachedCartIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            Color cartCol = new Color(0.12f, 0.12f, 0.15f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    // Sepet gövdesi
                    bool basket = (ny >= 0.35f && ny <= 0.65f && nx >= 0.25f && nx <= 0.75f);
                    // Kulp
                    bool handle = (ny >= 0.60f && ny <= 0.78f && nx >= 0.18f && nx <= 0.28f);
                    // Tekerlekler
                    bool wheel1 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.35f, 0.24f)) <= 0.08f;
                    bool wheel2 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.65f, 0.24f)) <= 0.08f;

                    colors[y * size + x] = (basket || handle || wheel1 || wheel2) ? cartCol : Color.clear;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedCartIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedCartIcon;
        }

        public static Sprite GetShovelIcon(int size = 64)
        {
            if (cachedShovelIcon != null) return cachedShovelIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            Color metalCol = new Color(0.85f, 0.88f, 0.92f);
            Color woodCol = new Color(0.72f, 0.48f, 0.28f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    // Sap
                    bool inShaft = Mathf.Abs(nx - 0.5f) <= 0.05f && ny >= 0.35f && ny <= 0.85f;
                    // Kulp
                    bool inHandle = Mathf.Abs(nx - 0.5f) <= 0.14f && ny >= 0.80f && ny <= 0.90f;
                    // Kürek ucu (Metal bıçak)
                    bool inBlade = ny >= 0.12f && ny <= 0.40f && Mathf.Abs(nx - 0.5f) <= (0.10f + (0.40f - ny) * 0.35f);

                    if (inBlade) colors[y * size + x] = metalCol;
                    else if (inShaft || inHandle) colors[y * size + x] = woodCol;
                    else colors[y * size + x] = Color.clear;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedShovelIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedShovelIcon;
        }

        public static Sprite GetAxeIcon(int size = 64)
        {
            if (cachedAxeIcon != null) return cachedAxeIcon;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            Color steelCol = new Color(0.92f, 0.92f, 0.95f);
            Color woodCol = new Color(0.68f, 0.42f, 0.25f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;

                    // Çapraz ahşap sap
                    bool inShaft = Mathf.Abs((nx + ny) - 1.0f) <= 0.045f && ny >= 0.15f && ny <= 0.82f;
                    // Balta başı (Üstte çift eğimli kesici bıçak)
                    bool inAxeHead = ny >= 0.60f && ny <= 0.85f && nx >= 0.18f && nx <= 0.45f &&
                                     Vector2.Distance(new Vector2(nx, ny), new Vector2(0.38f, 0.72f)) <= 0.20f;

                    if (inAxeHead) colors[y * size + x] = steelCol;
                    else if (inShaft) colors[y * size + x] = woodCol;
                    else colors[y * size + x] = Color.clear;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            cachedAxeIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedAxeIcon;
        }
    }
}
