using UnityEngine;

namespace HexStrategy.App.View
{
    public sealed partial class ProceduralHexSpriteFactory
    {
        public Sprite GetUnitShadowSprite()
        {
            if (_unitShadowSprite == null)
            {
                _unitShadowSprite = CreateUnitShadowSprite(64, 32);
            }

            return _unitShadowSprite;
        }

        public Sprite GetFootRingSprite()
        {
            if (_footRingSprite == null)
            {
                _footRingSprite = CreateFootRingSprite(128, 64);
            }

            return _footRingSprite;
        }

        public Sprite GetDustPuffSprite()
        {
            if (_dustPuffSprite == null)
            {
                _dustPuffSprite = CreateDustPuffSprite(64);
            }

            return _dustPuffSprite;
        }

        public Sprite GetSparkSprite()
        {
            if (_sparkSprite == null)
            {
                _sparkSprite = CreateSparkSprite(48);
            }

            return _sparkSprite;
        }

        public Sprite GetArrowSprite()
        {
            if (_arrowSprite == null)
            {
                _arrowSprite = CreateArrowSprite(96, 32, fiery: false);
            }

            return _arrowSprite;
        }

        public Sprite GetFireArrowSprite()
        {
            if (_fireArrowSprite == null)
            {
                _fireArrowSprite = CreateArrowSprite(96, 32, fiery: true);
            }

            return _fireArrowSprite;
        }

        public Sprite GetSiegeBoulderSprite()
        {
            if (_siegeBoulderSprite == null)
            {
                _siegeBoulderSprite = CreateSiegeBoulderSprite(64);
            }

            return _siegeBoulderSprite;
        }

        public Sprite GetLanceThrustSprite()
        {
            if (_lanceThrustSprite == null)
            {
                _lanceThrustSprite = CreateLanceThrustSprite(128, 48);
            }

            return _lanceThrustSprite;
        }

        public Sprite GetShieldCrestSprite()
        {
            if (_shieldCrestSprite == null)
            {
                _shieldCrestSprite = CreateShieldCrestSprite(96);
            }

            return _shieldCrestSprite;
        }

        public Sprite GetShockwaveCrackSprite()
        {
            if (_shockwaveCrackSprite == null)
            {
                _shockwaveCrackSprite = CreateShockwaveCrackSprite(128);
            }

            return _shockwaveCrackSprite;
        }

        public Sprite GetSlowShackleRingSprite()
        {
            if (_slowShackleRingSprite == null)
            {
                _slowShackleRingSprite = CreateSlowShackleRingSprite(96);
            }

            return _slowShackleRingSprite;
        }

        public Sprite GetFlamePlumeSprite()
        {
            if (_flamePlumeSprite == null)
            {
                _flamePlumeSprite = CreateFlamePlumeSprite(64);
            }

            return _flamePlumeSprite;
        }

        private Sprite CreateUnitShadowSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d >= 1.0f)
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                    else
                    {
                        float falloff = Mathf.Pow(1.0f - d, 1.35f);
                        pixels[y * width + x] = new Color(0.05f, 0.05f, 0.06f, 0.58f * falloff);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: width);
        }

        private Sprite CreateFootRingSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f - halfH) / (halfH * 0.90f);
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / (halfW * 0.94f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    if (r < 0.66f || r > 1.0f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    // Slim perspective ground ring with crisp inner & outer anti-aliased bevel
                    float mid = 0.83f;
                    float distFromMid = Mathf.Abs(r - mid) / 0.17f;
                    float alpha = Mathf.Clamp01((1.0f - distFromMid * distFromMid) * 1.15f);
                    float highlight = r > 0.78f && r < 0.88f ? 1.0f : 0.78f;
                    pixels[y * width + x] = new Color(highlight, highlight, highlight, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: width);
        }

        private Sprite CreateDustPuffSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;

                    float d1 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.0f, 0.05f)) / 0.52f;
                    float d2 = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.34f, -0.06f)) / 0.42f;
                    float d3 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.32f, -0.04f)) / 0.40f;
                    float d4 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.06f, 0.30f)) / 0.36f;
                    float d = Mathf.Min(Mathf.Min(d1, d2), Mathf.Min(d3, d4));

                    if (d >= 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        float alpha = Mathf.Pow(1.0f - d, 0.75f);
                        float shade = Mathf.Lerp(0.84f, 1.0f, (ny + 1f) * 0.5f);
                        pixels[y * size + x] = new Color(shade, shade * 0.96f, shade * 0.88f, alpha);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateSparkSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ax = Mathf.Abs(nx);
                    float ay = Mathf.Abs(ny);
                    float star = Mathf.Pow(ax, 0.55f) + Mathf.Pow(ay, 0.55f);
                    float core = Mathf.Sqrt(nx * nx + ny * ny);

                    if (star <= 0.92f || core <= 0.28f)
                    {
                        float intensity = Mathf.Clamp01(1.0f - Mathf.Min(star * 0.85f, core));
                        pixels[y * size + x] = new Color(1.0f, 1.0f, 0.94f, Mathf.Clamp01(intensity * 1.4f));
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateArrowSprite(int width, int height, bool fiery)
        {
            Texture2D tex = CreateTexture(width, height);
            var pixels = new Color[width * height];
            float halfH = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f - halfH) / halfH;
                float av = Mathf.Abs(v);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width; // 0 = tail, 1 = broadhead tip (+X)
                    Color c = Color.clear;

                    // Wooden shaft
                    if (u >= 0.14f && u <= 0.78f && av <= 0.11f)
                    {
                        c = fiery
                            ? new Color(1.0f, 0.56f, 0.14f, 1.0f)
                            : new Color(0.68f, 0.45f, 0.22f, 1.0f);
                    }

                    // Broadhead steel tip
                    if (u >= 0.72f && u <= 0.97f)
                    {
                        float tipSpan = Mathf.Lerp(0.46f, 0.0f, (u - 0.72f) / 0.25f);
                        if (av <= tipSpan)
                        {
                            c = fiery
                                ? (av < tipSpan * 0.55f ? new Color(1.0f, 0.96f, 0.55f, 1f) : new Color(1.0f, 0.36f, 0.08f, 1f))
                                : (v > 0f ? new Color(0.95f, 0.97f, 1.0f, 1f) : new Color(0.62f, 0.68f, 0.76f, 1f));
                        }
                    }

                    // Fletching feathers / blazing trail at tail
                    if (u >= 0.03f && u <= 0.28f)
                    {
                        float featherSpan = Mathf.Lerp(0.44f, 0.10f, (u - 0.03f) / 0.25f);
                        if (av >= 0.08f && av <= featherSpan)
                        {
                            c = fiery
                                ? new Color(1.0f, 0.68f, 0.18f, 0.92f)
                                : new Color(0.96f, 0.94f, 0.86f, 0.96f);
                        }
                    }

                    if (fiery && u <= 0.86f && av <= 0.52f)
                    {
                        float trail = Mathf.Clamp01((1.0f - av / 0.52f) * Mathf.Clamp01(u * 1.6f));
                        if (trail > 0.15f && c.a < 0.1f)
                        {
                            c = new Color(1.0f, 0.38f, 0.08f, trail * 0.52f);
                        }
                    }

                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: width);
        }

        private Sprite CreateSiegeBoulderSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float poly = Mathf.Max(r * 1.04f, (Mathf.Abs(nx) * 0.92f + Mathf.Abs(ny) * 0.84f) * 0.82f);

                    if (poly > 0.94f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    if (poly > 0.82f)
                    {
                        pixels[y * size + x] = new Color(0.14f, 0.12f, 0.11f, 0.98f);
                        continue;
                    }

                    bool crack = Mathf.Abs(nx * 0.7f - ny * 1.1f + 0.08f) < 0.045f && r < 0.68f;
                    if (crack)
                    {
                        pixels[y * size + x] = new Color(0.24f, 0.20f, 0.18f, 0.98f);
                        continue;
                    }

                    float lit = Mathf.Clamp01(0.54f + (-nx * 0.30f + ny * 0.34f));
                    pixels[y * size + x] = Color.Lerp(
                        new Color(0.42f, 0.37f, 0.31f, 1.0f),
                        new Color(0.84f, 0.78f, 0.68f, 1.0f),
                        lit);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateLanceThrustSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            var pixels = new Color[width * height];
            float halfH = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float v = Mathf.Abs((y + 0.5f - halfH) / halfH);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width; // 0 = base shockwake, 1 = sharp tip (+X)
                    float coneHalf = u > 0.55f
                        ? Mathf.Lerp(0.85f, 0.0f, (u - 0.55f) / 0.45f)
                        : Mathf.Lerp(0.18f, 0.46f, u / 0.55f);

                    if (v > coneHalf)
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                    else
                    {
                        float core = v < coneHalf * 0.42f ? 1.0f : 0.78f;
                        float fade = Mathf.Clamp01(u * 1.45f) * Mathf.Clamp01(1.0f - (v / Mathf.Max(0.05f, coneHalf)) * 0.55f);
                        pixels[y * width + x] = new Color(core, core, 1.0f, fade);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: width);
        }

        private Sprite CreateShieldCrestSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float dist = EvaluateLogoHeaterShieldSdf(nx / 0.86f, ny / 0.88f);
                    if (dist > 0.05f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else if (dist > -0.11f)
                    {
                        pixels[y * size + x] = new Color(1.0f, 0.90f, 0.40f, 0.96f);
                    }
                    else
                    {
                        bool cross = Mathf.Abs(nx) <= 0.11f || Mathf.Abs(ny - 0.12f) <= 0.11f;
                        pixels[y * size + x] = cross
                            ? new Color(1.0f, 0.94f, 0.56f, 0.95f)
                            : new Color(0.40f, 0.88f, 1.0f, 0.72f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateShockwaveCrackSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.96f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float ang = Mathf.Atan2(ny, nx);
                    float spokeWave = Mathf.Abs(Mathf.Sin(ang * 4.0f + r * 2.2f));
                    bool inSpoke = r >= 0.14f && r <= 0.92f && spokeWave > 0.90f;
                    bool inRing = Mathf.Abs(r - 0.52f) <= 0.06f || Mathf.Abs(r - 0.82f) <= 0.045f;

                    if (inSpoke || inRing)
                    {
                        float alpha = Mathf.Clamp01(1.0f - (r - 0.2f) * 0.72f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateSlowShackleRingSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    // Jagged hex-bind ring + inner downward chevron
                    float saw = 0.72f + 0.08f * Mathf.Sin(ang * 6.0f);
                    bool onBand = Mathf.Abs(r - saw) <= 0.085f;
                    bool downChevron = ny >= -0.34f && ny <= 0.24f &&
                        Mathf.Abs((-ny + 0.06f) - Mathf.Abs(nx) * 1.15f) <= 0.09f && Mathf.Abs(nx) <= 0.34f;

                    pixels[y * size + x] = (onBand || downChevron)
                        ? new Color(1f, 1f, 1f, 0.95f)
                        : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateFlamePlumeSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    if (ny < -0.78f || ny > 0.88f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float t = (ny + 0.78f) / 1.66f;
                    float sway = 0.08f * Mathf.Sin(t * Mathf.PI * 2.2f);
                    float halfW = Mathf.Sin(Mathf.Pow(t, 0.65f) * Mathf.PI) * 0.54f;
                    float dx = Mathf.Abs(nx - sway);

                    if (dx > halfW)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        bool hotCore = dx < halfW * 0.45f && t < 0.65f;
                        float alpha = Mathf.Clamp01((1f - dx / Mathf.Max(0.05f, halfW)) * 1.3f);
                        pixels[y * size + x] = hotCore
                            ? new Color(1.0f, 0.96f, 0.56f, alpha)
                            : new Color(1.0f, 0.44f, 0.10f, alpha);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }
    }
}
