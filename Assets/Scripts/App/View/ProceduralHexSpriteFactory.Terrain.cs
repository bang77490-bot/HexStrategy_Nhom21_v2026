using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    public sealed partial class ProceduralHexSpriteFactory
    {
        public const int TerrainVariantCount = 4;

        public Sprite GetHexFillSprite()
        {
            if (_hexFillSprite == null)
            {
                _hexFillSprite = CreatePointyHexFillSprite(HexTexWidth, HexTexHeight);
            }

            return _hexFillSprite;
        }

        public Sprite GetHexBorderSprite()
        {
            if (_hexBorderSprite == null)
            {
                _hexBorderSprite = CreatePointyHexBorderSprite(HexTexWidth, HexTexHeight);
            }

            return _hexBorderSprite;
        }

        public Sprite GetHexHighlightSprite()
        {
            if (_hexHighlightSprite == null)
            {
                _hexHighlightSprite = CreatePointyHexHighlightSprite(HexTexWidth, HexTexHeight);
            }

            return _hexHighlightSprite;
        }

        public Sprite GetTerrainFeatureSprite(TerrainType terrain)
        {
            return GetTerrainFeatureSprite(terrain, 0);
        }

        public Sprite GetTerrainFeatureSprite(TerrainType terrain, int variantIndex)
        {
            int variant = ((variantIndex % TerrainVariantCount) + TerrainVariantCount) % TerrainVariantCount;
            var key = (terrain, variant);
            if (!_terrainFeatureVariants.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                sprite = CreateTerrainFeatureSprite(terrain, variant, HexTexWidth, HexTexHeight);
                _terrainFeatureVariants[key] = sprite;
            }

            return sprite;
        }

        public Sprite GetDefenseFlagSprite()
        {
            if (_defenseFlagSprite == null)
            {
                _defenseFlagSprite = CreateDefenseFlagSprite(96);
            }

            return _defenseFlagSprite;
        }

        private Sprite CreatePointyHexFillSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float radiusX = halfW * 0.975f;
            float radiusY = halfH * 0.975f;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / radiusX;
                    float ny = (y + 0.5f - halfH) / radiusY;
                    float metric = PointyHexMetric(nx, ny);

                    if (metric > 1.0f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    // Soft top-left directional ambient light + subtle organic micro-grain
                    float shade = Mathf.Lerp(0.92f, 1.04f, (ny - nx * 0.35f + 1.2f) * 0.42f);
                    float grain = (Hash01(x / 2, y / 2, 17) - 0.5f) * 0.045f;
                    float edgeDarken = metric > 0.90f ? Mathf.Lerp(1.0f, 0.89f, (metric - 0.90f) / 0.10f) : 1.0f;
                    float alpha = metric > 0.982f ? Mathf.Clamp01((1.0f - metric) / 0.018f) : 1.0f;
                    float v = Mathf.Clamp01((shade + grain) * edgeDarken);
                    pixels[y * width + x] = new Color(v, v, v, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: height * 0.5f);
        }

        private Sprite CreatePointyHexBorderSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float radiusX = halfW * 0.975f;
            float radiusY = halfH * 0.975f;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / radiusX;
                    float ny = (y + 0.5f - halfH) / radiusY;
                    float metric = PointyHexMetric(nx, ny);

                    if (metric <= 1.0f && metric >= 0.925f)
                    {
                        float outerFade = metric > 0.98f ? Mathf.Clamp01((1.0f - metric) / 0.02f) : 1f;
                        float innerFade = metric < 0.945f ? Mathf.Clamp01((metric - 0.925f) / 0.02f) : 1f;
                        float bevel = ny - nx * 0.3f > 0f ? 1.0f : 0.82f;
                        pixels[y * width + x] = new Color(bevel, bevel, bevel, outerFade * innerFade);
                    }
                    else
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: height * 0.5f);
        }

        private Sprite CreatePointyHexHighlightSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float radiusX = halfW * 0.96f;
            float radiusY = halfH * 0.96f;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / radiusX;
                    float ny = (y + 0.5f - halfH) / radiusY;
                    float metric = PointyHexMetric(nx, ny);

                    if (metric > 1.0f)
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                    else if (metric >= 0.87f)
                    {
                        // Sharp bright glowing border rim so tile highlights read effortlessly
                        float outerAa = metric > 0.975f ? Mathf.Clamp01((1.0f - metric) / 0.025f) : 1.0f;
                        pixels[y * width + x] = new Color(1f, 1f, 1f, 0.98f * outerAa);
                    }
                    else
                    {
                        // Soft translucent interior wash preserving underlying terrain art
                        float centerWash = Mathf.Lerp(0.28f, 0.42f, metric / 0.87f);
                        pixels[y * width + x] = new Color(1f, 1f, 1f, centerWash);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: height * 0.5f);
        }

        private Sprite CreateTerrainFeatureSprite(TerrainType terrain, int variant, int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float radiusX = halfW * 0.95f;
            float radiusY = halfH * 0.95f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / radiusX;
                    float ny = (y + 0.5f - halfH) / radiusY;
                    if (!IsInsidePointyHex(nx, ny, 0.955f))
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    pixels[y * width + x] = EvaluateTerrainFeaturePixel(terrain, variant, nx, ny);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: height * 0.5f);
        }

        private static Color EvaluateTerrainFeaturePixel(TerrainType terrain, int variant, float nx, float ny)
        {
            switch (terrain)
            {
                case TerrainType.Forest:
                    return EvaluateForestPixel(nx, ny, variant);
                case TerrainType.Hill:
                    return EvaluateHillPixel(nx, ny, variant % 3);
                case TerrainType.Obstacle:
                    return EvaluateObstaclePixel(nx, ny, variant % 3);
                case TerrainType.Plain:
                default:
                    return EvaluatePlainPixel(nx, ny, variant);
            }
        }

        private static readonly Vector2[][] PlainGrassTuftOffsets =
        {
            new[] { new Vector2(-0.56f, -0.36f), new Vector2(0.54f, 0.28f), new Vector2(-0.42f, 0.46f), new Vector2(0.42f, -0.46f), new Vector2(0.06f, 0.62f) },
            new[] { new Vector2(-0.62f, 0.16f), new Vector2(0.48f, -0.38f), new Vector2(-0.20f, -0.58f), new Vector2(0.38f, 0.46f), new Vector2(-0.48f, -0.36f) },
            new[] { new Vector2(-0.50f, 0.36f), new Vector2(0.60f, -0.14f), new Vector2(-0.32f, -0.50f), new Vector2(0.24f, 0.56f), new Vector2(0.52f, 0.34f) },
            new[] { new Vector2(-0.58f, -0.18f), new Vector2(0.50f, 0.38f), new Vector2(0.18f, -0.56f), new Vector2(-0.34f, 0.52f), new Vector2(0.62f, -0.26f) }
        };

        private static readonly Vector2[][] PlainPebbleOffsets =
        {
            new[] { new Vector2(0.28f, -0.22f), new Vector2(-0.34f, 0.12f), new Vector2(0.14f, 0.42f) },
            new[] { new Vector2(-0.24f, -0.34f), new Vector2(0.44f, 0.08f), new Vector2(-0.46f, 0.30f) },
            new[] { new Vector2(0.36f, -0.44f), new Vector2(-0.48f, -0.06f), new Vector2(0.02f, -0.60f) },
            new[] { new Vector2(-0.18f, 0.38f), new Vector2(0.32f, -0.10f), new Vector2(-0.52f, -0.32f) }
        };

        private static Color EvaluatePlainPixel(float nx, float ny, int variant)
        {
            Color color = Color.clear;

            // Soft organic meadow soil/moss patches
            float patchNoise = Mathf.Sin((nx * 5.2f + variant * 1.4f)) * Mathf.Cos((ny * 4.8f - variant * 1.1f));
            if (patchNoise > 0.45f)
            {
                color = BlendOver(color, new Color(0.48f, 0.63f, 0.33f, (patchNoise - 0.45f) * 0.24f));
            }
            else if (patchNoise < -0.52f)
            {
                color = BlendOver(color, new Color(0.58f, 0.52f, 0.34f, (-patchNoise - 0.52f) * 0.20f));
            }

            // Small pebbles with subtle drop-shadow
            Vector2[] pebbles = PlainPebbleOffsets[variant];
            for (int i = 0; i < pebbles.Length; i++)
            {
                float r = 0.044f + (i % 2) * 0.014f;
                Vector2 p = pebbles[i];
                float shDist = Vector2.Distance(new Vector2(nx, ny), p + new Vector2(0.02f, -0.022f));
                if (shDist <= r * 1.05f)
                {
                    color = BlendOver(color, new Color(0.22f, 0.28f, 0.16f, 0.36f));
                }

                float pDist = Vector2.Distance(new Vector2(nx, ny), p);
                if (pDist <= r)
                {
                    float lit = Mathf.Clamp01(0.55f + (-(nx - p.x) + (ny - p.y)) / (r * 2f));
                    Color stoneCol = Color.Lerp(new Color(0.46f, 0.46f, 0.44f, 0.85f), new Color(0.76f, 0.75f, 0.70f, 0.88f), lit);
                    color = BlendOver(color, stoneCol);
                }
            }

            // Scattered delicate grass tufts
            Vector2[] tufts = PlainGrassTuftOffsets[variant];
            for (int i = 0; i < tufts.Length; i++)
            {
                if (IsGrassTuft(nx, ny, tufts[i].x, tufts[i].y))
                {
                    bool lit = ny - tufts[i].y > 0.07f;
                    Color grassCol = lit
                        ? new Color(0.44f, 0.67f, 0.30f, 0.78f)
                        : new Color(0.28f, 0.48f, 0.20f, 0.78f);
                    color = BlendOver(color, grassCol);
                }
            }

            // Subtle cream/buttercup wildflower accents
            if ((variant & 1) == 0 && Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.56f, -0.20f)) <= 0.025f)
            {
                color = BlendOver(color, new Color(0.98f, 0.93f, 0.62f, 0.85f));
            }
            else if ((variant & 1) == 1 && Vector2.Distance(new Vector2(nx, ny), new Vector2(0.48f, 0.42f)) <= 0.025f)
            {
                color = BlendOver(color, new Color(0.97f, 0.96f, 0.88f, 0.82f));
            }

            return color;
        }

        private static bool IsGrassTuft(float nx, float ny, float cx, float cy)
        {
            float dx = nx - cx;
            float dy = ny - cy;
            if (dy < 0f || dy > 0.14f)
            {
                return false;
            }

            bool bladeCenter = Mathf.Abs(dx) < 0.017f;
            bool bladeLeft = Mathf.Abs(dx + dy * 0.55f) < 0.015f && dy < 0.11f;
            bool bladeRight = Mathf.Abs(dx - dy * 0.55f) < 0.015f && dy < 0.11f;
            return bladeCenter || bladeLeft || bladeRight;
        }

        private static Color EvaluateForestPixel(float nx, float ny, int variant)
        {
            // Perimeter conifers + rounded oaks with directional ground shadows, leaving clear center footing for units
            Color color = Color.clear;

            // Subtle mossy floor dapples
            float floorPattern = Mathf.Sin((nx * 6.5f + variant)) * Mathf.Cos((ny * 6.5f - variant * 0.7f));
            if (floorPattern > 0.25f)
            {
                color = BlendOver(color, new Color(0.11f, 0.30f, 0.13f, 0.32f));
            }

            switch (variant)
            {
                case 1:
                    color = BlendOver(color, SampleOakTree(nx, ny, -0.18f, 0.54f, 0.29f));
                    color = BlendOver(color, SamplePineTree(nx, ny, 0.36f, 0.50f, 0.27f));
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.64f, 0.18f, 0.27f));
                    color = BlendOver(color, SampleOakTree(nx, ny, 0.62f, 0.14f, 0.26f));
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.56f, -0.34f, 0.25f));
                    color = BlendOver(color, SampleOakTree(nx, ny, 0.54f, -0.36f, 0.24f));
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.02f, -0.62f, 0.24f));
                    break;
                case 2:
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.24f, 0.56f, 0.28f));
                    color = BlendOver(color, SampleOakTree(nx, ny, 0.28f, 0.52f, 0.27f));
                    color = BlendOver(color, SampleOakTree(nx, ny, -0.64f, 0.14f, 0.27f));
                    color = BlendOver(color, SamplePineTree(nx, ny, 0.64f, 0.20f, 0.26f));
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.58f, -0.32f, 0.25f));
                    color = BlendOver(color, SamplePineTree(nx, ny, 0.56f, -0.34f, 0.25f));
                    color = BlendOver(color, SampleOakTree(nx, ny, 0.04f, -0.60f, 0.23f));
                    break;
                case 3:
                    color = BlendOver(color, SampleOakTree(nx, ny, 0.00f, 0.56f, 0.30f));
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.62f, 0.24f, 0.27f));
                    color = BlendOver(color, SamplePineTree(nx, ny, 0.62f, 0.24f, 0.27f));
                    color = BlendOver(color, SampleOakTree(nx, ny, -0.58f, -0.30f, 0.25f));
                    color = BlendOver(color, SampleOakTree(nx, ny, 0.58f, -0.30f, 0.25f));
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.14f, -0.60f, 0.24f));
                    break;
                case 0:
                default:
                    color = BlendOver(color, SamplePineTree(nx, ny, 0.00f, 0.56f, 0.29f));
                    color = BlendOver(color, SamplePineTree(nx, ny, -0.64f, 0.24f, 0.27f));
                    color = BlendOver(color, SampleOakTree(nx, ny, 0.62f, 0.22f, 0.26f));
                    color = BlendOver(color, SampleOakTree(nx, ny, -0.58f, -0.30f, 0.25f));
                    color = BlendOver(color, SamplePineTree(nx, ny, 0.60f, -0.30f, 0.25f));
                    color = BlendOver(color, SamplePineTree(nx, ny, 0.04f, -0.62f, 0.24f));
                    break;
            }

            return color;
        }

        private static Color SamplePineTree(float nx, float ny, float cx, float cy, float size)
        {
            float lx = (nx - cx) / size;
            float ly = (ny - cy) / size;

            // Ground drop shadow under tree
            float sx = lx - 0.16f;
            float sy = ly + 0.78f;
            if (sx * sx / 0.85f + sy * sy / 0.12f <= 1.0f)
            {
                return new Color(0.06f, 0.14f, 0.07f, 0.44f);
            }

            // Trunk
            if (Mathf.Abs(lx) <= 0.15f && ly >= -0.82f && ly <= -0.34f)
            {
                return lx < 0f
                    ? new Color(0.42f, 0.26f, 0.13f, 0.98f)
                    : new Color(0.28f, 0.17f, 0.08f, 0.98f);
            }

            // Three-tier pine canopy with dark outline edge & sunlit left crown
            bool topCone = ly >= 0.34f && ly <= 0.98f && Mathf.Abs(lx) <= (0.98f - ly) * 0.72f;
            bool midCone = ly >= -0.04f && ly <= 0.54f && Mathf.Abs(lx) <= (0.54f - ly) * 0.90f;
            bool botCone = ly >= -0.44f && ly <= 0.16f && Mathf.Abs(lx) <= (0.16f - ly) * 1.05f;
            if (topCone || midCone || botCone)
            {
                if (lx < -0.10f)
                {
                    return new Color(0.24f, 0.68f, 0.30f, 0.98f);
                }

                return lx < 0.14f
                    ? new Color(0.14f, 0.52f, 0.21f, 0.98f)
                    : new Color(0.07f, 0.34f, 0.14f, 0.98f);
            }

            return Color.clear;
        }

        private static Color SampleOakTree(float nx, float ny, float cx, float cy, float size)
        {
            float lx = (nx - cx) / size;
            float ly = (ny - cy) / size;

            // Ground shadow
            float sx = lx - 0.14f;
            float sy = ly + 0.76f;
            if (sx * sx / 0.92f + sy * sy / 0.14f <= 1.0f)
            {
                return new Color(0.06f, 0.14f, 0.07f, 0.42f);
            }

            // Trunk
            if (Mathf.Abs(lx) <= 0.17f && ly >= -0.80f && ly <= -0.22f)
            {
                return lx < 0f
                    ? new Color(0.46f, 0.29f, 0.14f, 0.98f)
                    : new Color(0.30f, 0.18f, 0.09f, 0.98f);
            }

            // Multi-lobe leafy oak crown
            float dMain = Vector2.Distance(new Vector2(lx, ly), new Vector2(0.00f, 0.20f)) / 0.62f;
            float dLeft = Vector2.Distance(new Vector2(lx, ly), new Vector2(-0.36f, 0.06f)) / 0.46f;
            float dRight = Vector2.Distance(new Vector2(lx, ly), new Vector2(0.36f, 0.04f)) / 0.46f;
            float minD = Mathf.Min(dMain, Mathf.Min(dLeft, dRight));

            if (minD <= 1.0f)
            {
                if (minD > 0.89f)
                {
                    return new Color(0.06f, 0.22f, 0.10f, 0.98f);
                }

                float light = Mathf.Clamp01(0.55f + (-lx * 0.35f + ly * 0.38f));
                return Color.Lerp(
                    new Color(0.10f, 0.38f, 0.15f, 0.98f),
                    new Color(0.30f, 0.70f, 0.32f, 0.98f),
                    light);
            }

            return Color.clear;
        }

        private static Color EvaluateHillPixel(float nx, float ny, int variant)
        {
            Color color = Color.clear;

            // 1. Soft elevation drop shadow beneath south-east plateau cliff
            float shadowMetric = PointyHexMetric((nx - 0.05f) / 0.87f, (ny + 0.08f) / 0.85f);
            if (shadowMetric <= 1.0f && shadowMetric >= 0.70f && ny < 0.26f)
            {
                float shadowAlpha = Mathf.Clamp01((1.0f - shadowMetric) * 2.5f) * 0.44f;
                color = BlendOver(color, new Color(0.22f, 0.13f, 0.05f, shadowAlpha));
            }

            // 2. Terraced highland cliff skirt + sunlit plateau
            float outerTerrace = PointyHexMetric(nx / 0.86f, (ny - 0.02f) / 0.84f);
            float innerTerrace = PointyHexMetric((nx + 0.02f) / 0.71f, (ny - 0.09f) / 0.67f);
            if (outerTerrace <= 1.0f)
            {
                if (outerTerrace >= 0.94f)
                {
                    color = BlendOver(color, new Color(0.34f, 0.20f, 0.08f, 0.98f));
                }
                else if (innerTerrace > 1.0f)
                {
                    bool isSunlitRim = ny > 0.18f || (nx < -0.22f && ny > -0.18f);
                    if (isSunlitRim)
                    {
                        color = BlendOver(color, new Color(0.95f, 0.83f, 0.54f, 0.94f));
                    }
                    else
                    {
                        float strata = 0.5f + 0.5f * Mathf.Sin(nx * 26.0f + ny * 6.0f + variant * 2.1f);
                        Color cliffCol = Color.Lerp(
                            new Color(0.50f, 0.31f, 0.14f, 0.98f),
                            new Color(0.70f, 0.46f, 0.22f, 0.98f),
                            strata * 0.72f);
                        color = BlendOver(color, cliffCol);
                    }
                }
                else
                {
                    float topLight = Mathf.Clamp01(0.55f + (-nx * 0.18f + ny * 0.26f));
                    Color plateauCol = Color.Lerp(
                        new Color(0.76f, 0.64f, 0.34f, 0.92f),
                        new Color(0.92f, 0.82f, 0.48f, 0.94f),
                        topLight);
                    color = BlendOver(color, plateauCol);

                    if (innerTerrace >= 0.91f)
                    {
                        Color lipCol = ny > 0.05f
                            ? new Color(1.0f, 0.92f, 0.68f, 0.90f)
                            : new Color(0.46f, 0.28f, 0.12f, 0.92f);
                        color = BlendOver(color, lipCol);
                    }
                }
            }

            // 3. Variant hill domes & highland grass ridge crests
            float shiftX = variant == 1 ? 0.12f : (variant == 2 ? -0.10f : 0f);
            if (SampleHillMound(nx, ny, -0.34f + shiftX * 0.5f, 0.26f, 0.44f, 0.36f, out Color leftMound))
            {
                color = BlendOver(color, leftMound);
            }

            if (SampleHillMound(nx, ny, 0.22f - shiftX * 0.4f, 0.22f, 0.52f, 0.44f, out Color mainMound))
            {
                color = BlendOver(color, mainMound);
            }

            if (SampleHillMound(nx, ny, -0.44f, -0.46f, 0.32f, 0.20f, out Color lowerLeftKnoll))
            {
                color = BlendOver(color, lowerLeftKnoll);
            }

            if (SampleHillMound(nx, ny, 0.42f, -0.48f, 0.34f, 0.21f, out Color lowerRightKnoll))
            {
                color = BlendOver(color, lowerRightKnoll);
            }

            // Small highland scree stones on terrace lip
            if (Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.56f + shiftX, -0.22f)) <= 0.048f ||
                Vector2.Distance(new Vector2(nx, ny), new Vector2(0.52f - shiftX, -0.26f)) <= 0.042f)
            {
                color = BlendOver(color, new Color(0.56f, 0.45f, 0.30f, 0.94f));
            }

            return color;
        }

        private static bool SampleHillMound(
            float nx,
            float ny,
            float cx,
            float baseY,
            float halfWidth,
            float height,
            out Color color)
        {
            float lx = (nx - cx) / halfWidth;
            float ly = (ny - baseY) / height;

            if (Mathf.Abs(lx) > 1.0f || ly < -0.08f)
            {
                color = Color.clear;
                return false;
            }

            float domeTop = Mathf.Cos(lx * Mathf.PI * 0.5f);
            domeTop = Mathf.Pow(Mathf.Max(0f, domeTop), 1.35f);
            float baseCurve = -0.06f * (1f - lx * lx);

            if (ly > domeTop || ly < baseCurve)
            {
                color = Color.clear;
                return false;
            }

            float distToRim = domeTop - ly;
            if (distToRim < 0.09f || (ly - baseCurve) < 0.055f)
            {
                color = new Color(0.36f, 0.21f, 0.09f, 0.96f);
                return true;
            }

            float ridgeCenter = -0.14f + 0.16f * (1f - ly);
            if (ly > domeTop * 0.68f && lx < ridgeCenter + 0.24f)
            {
                // Warm sunlit grass-ochre crest
                color = new Color(0.86f, 0.88f, 0.50f, 0.98f);
            }
            else if (lx < ridgeCenter)
            {
                float t = Mathf.Clamp01(ly / Mathf.Max(0.01f, domeTop));
                color = Color.Lerp(
                    new Color(0.76f, 0.66f, 0.34f, 0.98f),
                    new Color(0.92f, 0.85f, 0.52f, 0.98f),
                    t);
            }
            else
            {
                float t = Mathf.Clamp01(ly / Mathf.Max(0.01f, domeTop));
                color = Color.Lerp(
                    new Color(0.50f, 0.32f, 0.15f, 0.98f),
                    new Color(0.68f, 0.45f, 0.22f, 0.98f),
                    t);
            }

            return true;
        }

        private static Color EvaluateObstaclePixel(float nx, float ny, int variant)
        {
            Color color = Color.clear;

            // Ground drop shadow under rock/ruin mass
            float shadowDist = (nx - 0.06f) * (nx - 0.06f) / 0.52f + (ny + 0.24f) * (ny + 0.24f) / 0.30f;
            if (shadowDist <= 1.0f)
            {
                color = BlendOver(color, new Color(0.07f, 0.08f, 0.10f, 0.52f * (1f - shadowDist * 0.65f)));
            }

            if (variant == 1)
            {
                // Broken medieval stone fortress wall ruin + mossy rubble
                color = BlendOver(color, SampleRuinedWallSegment(nx, ny));
                color = BlendOver(color, SampleBoulder(nx, ny, -0.44f, -0.32f, 0.26f, 0.20f));
                color = BlendOver(color, SampleBoulder(nx, ny, 0.44f, -0.28f, 0.24f, 0.18f));
                return color;
            }

            if (variant == 2)
            {
                color = BlendOver(color, SampleBoulder(nx, ny, 0.18f, 0.18f, 0.48f, 0.44f));
                color = BlendOver(color, SampleBoulder(nx, ny, -0.34f, -0.06f, 0.42f, 0.38f));
                color = BlendOver(color, SampleBoulder(nx, ny, 0.06f, -0.36f, 0.40f, 0.28f));
                return color;
            }

            // Variant 0: Craggy granite boulder cluster
            color = BlendOver(color, SampleBoulder(nx, ny, -0.22f, 0.16f, 0.48f, 0.44f));
            color = BlendOver(color, SampleBoulder(nx, ny, 0.30f, -0.06f, 0.42f, 0.38f));
            color = BlendOver(color, SampleBoulder(nx, ny, -0.08f, -0.34f, 0.44f, 0.30f));
            return color;
        }

        private static Color SampleRuinedWallSegment(float nx, float ny)
        {
            // Jagged broken fortress stone wall with battlements & moss cracks
            bool inBaseWall = Mathf.Abs(nx) <= 0.62f && ny >= -0.34f && ny <= 0.24f;
            bool inLeftPillar = nx >= -0.60f && nx <= -0.18f && ny > 0.24f && ny <= 0.52f - (nx + 0.60f) * 0.35f;
            bool inRightStub = nx >= 0.22f && nx <= 0.58f && ny > 0.24f && ny <= 0.40f - (0.58f - nx) * 0.25f;
            if (!inBaseWall && !inLeftPillar && !inRightStub)
            {
                return Color.clear;
            }

            bool onOuterEdge = Mathf.Abs(nx) > 0.57f || ny < -0.29f ||
                (nx > -0.18f && nx < 0.22f && ny > 0.19f);
            if (onOuterEdge)
            {
                return new Color(0.14f, 0.15f, 0.18f, 0.98f);
            }

            // Ashlar masonry seams + moss tint
            int row = Mathf.FloorToInt((ny + 1.0f) * 6.5f);
            float fy = ((ny + 1.0f) * 6.5f) % 1f;
            float fx = ((nx + 1.0f + (row % 2) * 0.16f) * 3.8f) % 1f;
            bool mortar = fy < 0.10f || fx < 0.08f;

            float light = Mathf.Clamp01(0.55f + (-nx * 0.24f + ny * 0.30f));
            Color stone = Color.Lerp(new Color(0.36f, 0.38f, 0.42f, 0.98f), new Color(0.68f, 0.70f, 0.74f, 0.98f), light);
            if (mortar)
            {
                stone *= 0.64f;
                stone.a = 0.98f;
            }
            else if (Mathf.Sin(nx * 14f + ny * 11f) > 0.68f)
            {
                // Creeping moss patch
                stone = Color.Lerp(stone, new Color(0.28f, 0.46f, 0.22f, 0.98f), 0.55f);
            }

            return stone;
        }

        private static Color SampleBoulder(float nx, float ny, float cx, float cy, float rx, float ry)
        {
            float dx = (nx - cx) / rx;
            float dy = (ny - cy) / ry;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float facet = Mathf.Max(r, (Mathf.Abs(dx) + Mathf.Abs(dy)) * 0.78f);
            if (facet > 1.0f)
            {
                return Color.clear;
            }

            if (facet > 0.86f)
            {
                return new Color(0.12f, 0.14f, 0.18f, 0.98f);
            }

            // Sharp faceted rock shading + diagonal rock fissure
            bool fissure = Mathf.Abs(dx * 0.8f - dy * 1.1f + 0.12f) < 0.045f && facet < 0.72f;
            if (fissure)
            {
                return new Color(0.20f, 0.22f, 0.26f, 0.98f);
            }

            float light = Mathf.Clamp01(0.54f + (-dx * 0.26f + dy * 0.32f));
            float steppedLight = Mathf.Floor(light * 4.5f) / 4.5f;
            return Color.Lerp(
                new Color(0.30f, 0.33f, 0.38f, 0.98f),
                new Color(0.76f, 0.80f, 0.88f, 0.98f),
                steppedLight);
        }

        private Sprite CreateDefenseFlagSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ny = (y + 0.5f - half) / half;

                    Color c = Color.clear;

                    // Stone bastion base pedestal
                    if (ny >= -0.84f && ny <= -0.58f && Mathf.Abs(nx + 0.22f) <= 0.36f)
                    {
                        bool rim = ny > -0.62f || Mathf.Abs(nx + 0.22f) > 0.31f;
                        c = rim
                            ? new Color(0.18f, 0.17f, 0.16f, 0.98f)
                            : new Color(0.56f, 0.53f, 0.48f, 0.98f);
                    }
                    // Timber & iron flagpole
                    else if (Mathf.Abs(nx + 0.24f) <= 0.06f && ny >= -0.64f && ny <= 0.78f)
                    {
                        c = new Color(0.88f, 0.80f, 0.56f, 1f);
                    }
                    // Golden finial orb
                    else if (Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.24f, 0.80f)) <= 0.11f)
                    {
                        c = new Color(1.0f, 0.88f, 0.28f, 1f);
                    }
                    // Waving royal-gold & azure medieval banner
                    else if (nx >= -0.18f && nx <= 0.80f)
                    {
                        float t = (nx + 0.18f) / 0.98f;
                        float wave = 0.06f * Mathf.Sin(t * Mathf.PI * 2f);
                        float top = 0.72f - t * 0.22f + wave;
                        float bot = 0.08f + t * 0.22f + wave;
                        if (ny >= bot && ny <= top)
                        {
                            bool isTrim = ny > top - 0.08f || ny < bot + 0.08f || nx > 0.72f;
                            bool isStripe = Mathf.Abs((ny - (top + bot) * 0.5f)) < 0.06f;
                            c = isTrim
                                ? new Color(1.0f, 0.90f, 0.38f, 1f)
                                : (isStripe
                                    ? new Color(0.18f, 0.54f, 0.96f, 1f)
                                    : new Color(0.94f, 0.70f, 0.14f, 1f));
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7FFFFFFF) / (float)0x7FFFFFFF;
            }
        }
    }
}
