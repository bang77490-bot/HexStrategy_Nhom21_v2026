using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    /// <summary>
    /// Generates crisp fallback 2D Sprites for Pointy-Top hex tiles, terrain features,
    /// medieval unit class emblems, defense flag, and lightweight skill/combat VFX
    /// when external Inspector Sprite assets are not assigned.
    /// Owns and cleanly disposes all generated Texture2D and Sprite instances.
    /// </summary>
    internal sealed class ProceduralHexSpriteFactory : IDisposable
    {
        private const int HexTexWidth = 160;
        private const int HexTexHeight = 184;

        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private readonly Dictionary<TerrainType, Sprite> _terrainFeatureSprites = new Dictionary<TerrainType, Sprite>();
        private readonly Dictionary<UnitClass, Sprite> _unitEmblemSprites = new Dictionary<UnitClass, Sprite>();
        private readonly Dictionary<SkillType, Sprite> _skillIconSprites = new Dictionary<SkillType, Sprite>();

        private Sprite _hexFillSprite;
        private Sprite _hexBorderSprite;
        private Sprite _unitDiscSprite;
        private Sprite _ringSprite;
        private Sprite _slashArcSprite;
        private Sprite _projectileSprite;
        private Sprite _plusSprite;
        private Sprite _defenseFlagSprite;
        private Sprite _uiBorderFrameSprite;
        private Sprite _solidRectSprite;
        private Sprite _tutorialHandPointerSprite;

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

        public Sprite GetTerrainFeatureSprite(TerrainType terrain)
        {
            if (!_terrainFeatureSprites.TryGetValue(terrain, out Sprite sprite) || sprite == null)
            {
                sprite = CreateTerrainFeatureSprite(terrain, HexTexWidth, HexTexHeight);
                _terrainFeatureSprites[terrain] = sprite;
            }

            return sprite;
        }

        public Sprite GetUnitClassEmblemSprite(UnitClass unitClass)
        {
            if (!_unitEmblemSprites.TryGetValue(unitClass, out Sprite sprite) || sprite == null)
            {
                sprite = CreateUnitClassEmblemSprite(unitClass, 128);
                _unitEmblemSprites[unitClass] = sprite;
            }

            return sprite;
        }

        public Sprite GetSkillIconSprite(SkillType skillType)
        {
            if (!_skillIconSprites.TryGetValue(skillType, out Sprite sprite) || sprite == null)
            {
                sprite = CreateSkillIconSprite(skillType, 96);
                _skillIconSprites[skillType] = sprite;
            }

            return sprite;
        }

        public Sprite GetUiBorderFrameSprite()
        {
            if (_uiBorderFrameSprite == null)
            {
                _uiBorderFrameSprite = CreateUiBorderFrameSprite(64, borderPx: 5);
            }

            return _uiBorderFrameSprite;
        }

        public Sprite GetDefenseFlagSprite()
        {
            if (_defenseFlagSprite == null)
            {
                _defenseFlagSprite = CreateDefenseFlagSprite(96);
            }

            return _defenseFlagSprite;
        }

        public Sprite GetUnitDiscSprite()
        {
            if (_unitDiscSprite == null)
            {
                _unitDiscSprite = CreateDiscSprite(128);
            }

            return _unitDiscSprite;
        }

        public Sprite GetRingSprite()
        {
            if (_ringSprite == null)
            {
                _ringSprite = CreateRingSprite(128);
            }

            return _ringSprite;
        }

        public Sprite GetSlashArcSprite()
        {
            if (_slashArcSprite == null)
            {
                _slashArcSprite = CreateSlashArcSprite(128);
            }

            return _slashArcSprite;
        }

        public Sprite GetProjectileSprite()
        {
            if (_projectileSprite == null)
            {
                _projectileSprite = CreateProjectileSprite(96, 32);
            }

            return _projectileSprite;
        }

        public Sprite GetPlusSprite()
        {
            if (_plusSprite == null)
            {
                _plusSprite = CreatePlusSprite(64);
            }

            return _plusSprite;
        }

        public Sprite GetTutorialHandPointerSprite()
        {
            if (_tutorialHandPointerSprite == null)
            {
                _tutorialHandPointerSprite = CreateTutorialHandPointerSprite(128);
            }

            return _tutorialHandPointerSprite;
        }

        public Sprite GetSolidRectSprite()
        {
            if (_solidRectSprite == null)
            {
                var tex = CreateTexture(4, 4);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.white;
                }

                tex.SetPixels(pixels);
                tex.Apply();

                _solidRectSprite = RegisterSprite(tex, pixelsPerUnit: 4f);
            }

            return _solidRectSprite;
        }

        public void Dispose()
        {
            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                if (_ownedSprites[i] != null)
                {
                    UnityEngine.Object.Destroy(_ownedSprites[i]);
                }
            }

            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                if (_ownedTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(_ownedTextures[i]);
                }
            }

            _ownedSprites.Clear();
            _ownedTextures.Clear();
            _terrainFeatureSprites.Clear();
            _unitEmblemSprites.Clear();
            _skillIconSprites.Clear();
            _hexFillSprite = null;
            _hexBorderSprite = null;
            _unitDiscSprite = null;
            _ringSprite = null;
            _slashArcSprite = null;
            _projectileSprite = null;
            _plusSprite = null;
            _defenseFlagSprite = null;
            _uiBorderFrameSprite = null;
            _solidRectSprite = null;
            _tutorialHandPointerSprite = null;
        }

        private Texture2D CreateTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            _ownedTextures.Add(tex);
            return tex;
        }

        private Sprite RegisterSprite(Texture2D tex, float pixelsPerUnit)
        {
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit);
            _ownedSprites.Add(sprite);
            return sprite;
        }

        private static bool IsInsidePointyHex(float nx, float ny, float scale = 1.0f)
        {
            float ax = Mathf.Abs(nx) / scale;
            float ay = Mathf.Abs(ny) / scale;
            return ax <= 1.0f && (ay + 0.5f * ax) <= 1.0f;
        }

        private static float PointyHexMetric(float nx, float ny)
        {
            float ax = Mathf.Abs(nx);
            float ay = Mathf.Abs(ny);
            return Mathf.Max(ax, ay + 0.5f * ax);
        }

        private Sprite CreatePointyHexFillSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float radiusX = halfW * 0.97f;
            float radiusY = halfH * 0.97f;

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
                    else
                    {
                        // Subtle top-down ambient shading so hexes feel tactile and distinct
                        float shade = Mathf.Lerp(0.92f, 1.03f, (ny + 1f) * 0.5f);
                        float edgeDarken = metric > 0.88f ? 0.90f : 1.0f;
                        float v = Mathf.Clamp01(shade * edgeDarken);
                        pixels[y * width + x] = new Color(v, v, v, 1f);
                    }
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
            float radiusX = halfW * 0.97f;
            float radiusY = halfH * 0.97f;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / radiusX;
                    float ny = (y + 0.5f - halfH) / radiusY;
                    float metric = PointyHexMetric(nx, ny);

                    if (metric <= 1.0f && metric >= 0.89f)
                    {
                        float alpha = metric > 0.97f ? Mathf.Clamp01((1.0f - metric) / 0.03f) : 1f;
                        pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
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

        private Sprite CreateTerrainFeatureSprite(TerrainType terrain, int width, int height)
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
                    if (!IsInsidePointyHex(nx, ny, 0.95f))
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    pixels[y * width + x] = EvaluateTerrainFeaturePixel(terrain, nx, ny);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: height * 0.5f);
        }

        private static Color EvaluateTerrainFeaturePixel(TerrainType terrain, float nx, float ny)
        {
            switch (terrain)
            {
                case TerrainType.Forest:
                    return EvaluateForestPixel(nx, ny);
                case TerrainType.Hill:
                    return EvaluateHillPixel(nx, ny);
                case TerrainType.Obstacle:
                    return EvaluateObstaclePixel(nx, ny);
                case TerrainType.Plain:
                default:
                    return EvaluatePlainPixel(nx, ny);
            }
        }

        private static Color EvaluatePlainPixel(float nx, float ny)
        {
            // Delicate grass tuft blades near the outer rim so Plain stays clean and airy
            if (IsGrassTuft(nx, ny, -0.58f, -0.35f) ||
                IsGrassTuft(nx, ny, 0.55f, 0.30f) ||
                IsGrassTuft(nx, ny, -0.45f, 0.48f) ||
                IsGrassTuft(nx, ny, 0.42f, -0.46f))
            {
                return new Color(0.42f, 0.62f, 0.30f, 0.65f);
            }

            return Color.clear;
        }

        private static bool IsGrassTuft(float nx, float ny, float cx, float cy)
        {
            float dx = nx - cx;
            float dy = ny - cy;
            if (dy < 0f || dy > 0.14f)
            {
                return false;
            }

            bool bladeCenter = Mathf.Abs(dx) < 0.018f;
            bool bladeLeft = Mathf.Abs(dx + dy * 0.55f) < 0.016f && dy < 0.11f;
            bool bladeRight = Mathf.Abs(dx - dy * 0.55f) < 0.016f && dy < 0.11f;
            return bladeCenter || bladeLeft || bladeRight;
        }

        private static Color EvaluateForestPixel(float nx, float ny)
        {
            // Place stylized pine trees around upper/side perimeter so trees remain clearly visible
            // even when a 75%-scale normal unit stands in the center of the hex.
            Color color = Color.clear;
            color = BlendOver(color, SamplePineTree(nx, ny, 0.00f, 0.56f, 0.28f));
            color = BlendOver(color, SamplePineTree(nx, ny, -0.64f, 0.24f, 0.26f));
            color = BlendOver(color, SamplePineTree(nx, ny, 0.64f, 0.24f, 0.26f));
            color = BlendOver(color, SamplePineTree(nx, ny, -0.60f, -0.30f, 0.25f));
            color = BlendOver(color, SamplePineTree(nx, ny, 0.60f, -0.30f, 0.25f));
            color = BlendOver(color, SamplePineTree(nx, ny, 0.00f, -0.62f, 0.24f));
            return color;
        }

        private static Color SamplePineTree(float nx, float ny, float cx, float cy, float size)
        {
            float lx = (nx - cx) / size;
            float ly = (ny - cy) / size;

            // Trunk
            if (Mathf.Abs(lx) <= 0.14f && ly >= -0.82f && ly <= -0.35f)
            {
                return new Color(0.32f, 0.20f, 0.10f, 0.96f);
            }

            // Two-tier conifer canopy
            bool upperCone = ly >= 0.05f && ly <= 0.92f && Mathf.Abs(lx) <= (0.92f - ly) * 0.85f;
            bool lowerCone = ly >= -0.42f && ly <= 0.35f && Mathf.Abs(lx) <= (0.35f - ly) * 1.05f;
            if (upperCone || lowerCone)
            {
                bool litSide = lx < 0.05f;
                return litSide
                    ? new Color(0.16f, 0.58f, 0.24f, 0.96f)
                    : new Color(0.08f, 0.40f, 0.16f, 0.96f);
            }

            return Color.clear;
        }

        private static Color EvaluateHillPixel(float nx, float ny)
        {
            // Sculpted sunlit golden-ochre highland terrace + twin rounded hill domes + rocky escarpment cliff.
            // Designed to read unmistakably as elevated high ground (distinct from flat green Plain,
            // dark pine-ringed Forest, and cold slate-gray Obstacle) both empty and under a 75%-scale unit.
            Color color = Color.clear;

            // 1. Soft ambient elevation drop shadow beneath the raised lower/south-east terrace edge
            float shadowMetric = PointyHexMetric((nx - 0.04f) / 0.85f, (ny + 0.08f) / 0.83f);
            if (shadowMetric <= 1.0f && shadowMetric >= 0.72f && ny < 0.25f)
            {
                float shadowAlpha = Mathf.Clamp01((1.0f - shadowMetric) * 2.4f) * 0.42f;
                color = BlendOver(color, new Color(0.24f, 0.14f, 0.06f, shadowAlpha));
            }

            // 2. Raised terraced plateau skirt (3D sandstone/terracotta cliff wall on lower & side rims)
            float outerTerrace = PointyHexMetric(nx / 0.86f, (ny - 0.02f) / 0.84f);
            float innerTerrace = PointyHexMetric((nx + 0.02f) / 0.71f, (ny - 0.09f) / 0.67f);
            if (outerTerrace <= 1.0f)
            {
                if (outerTerrace >= 0.94f)
                {
                    // Crisp dark contour outline separating the raised hill terrace from neighboring tiles
                    color = BlendOver(color, new Color(0.36f, 0.21f, 0.09f, 0.96f));
                }
                else if (innerTerrace > 1.0f)
                {
                    // Exposed cliff-slope band around perimeter
                    bool isSunlitRim = ny > 0.18f || (nx < -0.22f && ny > -0.18f);
                    if (isSunlitRim)
                    {
                        color = BlendOver(color, new Color(0.95f, 0.83f, 0.54f, 0.92f));
                    }
                    else
                    {
                        // Terracotta cliff wall with subtle vertical rock strata bands
                        float strata = 0.5f + 0.5f * Mathf.Sin(nx * 26.0f + ny * 6.0f);
                        Color cliffCol = Color.Lerp(
                            new Color(0.54f, 0.33f, 0.15f, 0.96f),
                            new Color(0.70f, 0.46f, 0.22f, 0.96f),
                            strata * 0.65f);
                        color = BlendOver(color, cliffCol);
                    }
                }
                else
                {
                    // Elevated sunlit plateau top with gentle northwest-to-southeast gradient
                    float topLight = Mathf.Clamp01(0.55f + (-nx * 0.16f + ny * 0.24f));
                    Color plateauCol = Color.Lerp(
                        new Color(0.79f, 0.62f, 0.34f, 0.90f),
                        new Color(0.95f, 0.82f, 0.50f, 0.92f),
                        topLight);
                    color = BlendOver(color, plateauCol);

                    // Crisp inner topographic terrace lip
                    if (innerTerrace >= 0.91f)
                    {
                        Color lipCol = ny > 0.05f
                            ? new Color(1.0f, 0.91f, 0.66f, 0.88f)
                            : new Color(0.48f, 0.29f, 0.13f, 0.90f);
                        color = BlendOver(color, lipCol);
                    }
                }
            }

            // 3. Sculpted rolling highland hill domes & sunlit ridge crests (upper-left, upper-right, & lower flanks)
            if (SampleHillMound(nx, ny, -0.34f, 0.26f, 0.44f, 0.36f, out Color leftMound))
            {
                color = BlendOver(color, leftMound);
            }

            if (SampleHillMound(nx, ny, 0.22f, 0.22f, 0.52f, 0.44f, out Color mainMound))
            {
                color = BlendOver(color, mainMound);
            }

            // Lower-left & lower-right terraced knolls so hills remain unmistakably recognizable under units
            if (SampleHillMound(nx, ny, -0.44f, -0.46f, 0.32f, 0.20f, out Color lowerLeftKnoll))
            {
                color = BlendOver(color, lowerLeftKnoll);
            }

            if (SampleHillMound(nx, ny, 0.42f, -0.48f, 0.34f, 0.21f, out Color lowerRightKnoll))
            {
                color = BlendOver(color, lowerRightKnoll);
            }

            // 4. Subtle inner elevation contour arc along the lower plateau face
            float contourDist = Mathf.Abs((ny + 0.56f) - 0.05f * Mathf.Cos(nx * 5.0f));
            if (contourDist < 0.026f && Mathf.Abs(nx) < 0.56f)
            {
                color = BlendOver(color, new Color(0.42f, 0.25f, 0.10f, 0.85f));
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

            // Smooth rounded dome silhouette (cosine bell curve) with softly curved base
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
                // Crisp dark-brown outline for clean visual readability
                color = new Color(0.36f, 0.21f, 0.09f, 0.96f);
                return true;
            }

            // Sunlit upper-left cap vs warm golden-olive crown vs shaded sienna right slope
            float ridgeCenter = -0.14f + 0.16f * (1f - ly);
            if (ly > domeTop * 0.68f && lx < ridgeCenter + 0.24f)
            {
                // Warm sunlit sandstone/golden highland cap
                color = new Color(0.98f, 0.90f, 0.64f, 0.98f);
            }
            else if (lx < ridgeCenter)
            {
                // Lit slope with gentle warm amber-olive highland sheen
                float t = Mathf.Clamp01(ly / Mathf.Max(0.01f, domeTop));
                color = Color.Lerp(
                    new Color(0.84f, 0.66f, 0.34f, 0.98f),
                    new Color(0.95f, 0.84f, 0.52f, 0.98f),
                    t);
            }
            else
            {
                // Shaded rocky right slope
                float t = Mathf.Clamp01(ly / Mathf.Max(0.01f, domeTop));
                color = Color.Lerp(
                    new Color(0.52f, 0.32f, 0.15f, 0.98f),
                    new Color(0.68f, 0.45f, 0.22f, 0.98f),
                    t);
            }

            return true;
        }

        private static Color EvaluateObstaclePixel(float nx, float ny)
        {
            // Impassable craggy boulder cluster + fortress rock facets filling the tile
            Color color = Color.clear;
            color = BlendOver(color, SampleBoulder(nx, ny, -0.22f, 0.14f, 0.48f, 0.44f));
            color = BlendOver(color, SampleBoulder(nx, ny, 0.30f, -0.08f, 0.42f, 0.38f));
            color = BlendOver(color, SampleBoulder(nx, ny, -0.10f, -0.34f, 0.44f, 0.30f));
            return color;
        }

        private static Color SampleBoulder(float nx, float ny, float cx, float cy, float rx, float ry)
        {
            float dx = (nx - cx) / rx;
            float dy = (ny - cy) / ry;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            // Slightly faceted octagonal rock shape
            float facet = Mathf.Max(r, (Mathf.Abs(dx) + Mathf.Abs(dy)) * 0.78f);
            if (facet > 1.0f)
            {
                return Color.clear;
            }

            if (facet > 0.86f)
            {
                return new Color(0.14f, 0.16f, 0.20f, 0.98f);
            }

            float light = Mathf.Clamp01(0.52f + (-dx * 0.22f + dy * 0.28f));
            return new Color(light * 0.78f, light * 0.82f, light * 0.90f, 0.98f);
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

                    // Stone base pedestal
                    if (ny >= -0.84f && ny <= -0.62f && Mathf.Abs(nx + 0.22f) <= 0.34f)
                    {
                        c = new Color(0.28f, 0.26f, 0.24f, 0.98f);
                    }
                    // Flagpole
                    else if (Mathf.Abs(nx + 0.24f) <= 0.065f && ny >= -0.68f && ny <= 0.78f)
                    {
                        c = new Color(0.88f, 0.82f, 0.64f, 1f);
                    }
                    // Golden finial orb on top of pole
                    else if (Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.24f, 0.80f)) <= 0.11f)
                    {
                        c = new Color(1.0f, 0.88f, 0.28f, 1f);
                    }
                    // Waving triangular medieval banner
                    else if (nx >= -0.18f && nx <= 0.78f)
                    {
                        float t = (nx + 0.18f) / 0.96f;
                        float wave = 0.06f * Mathf.Sin(t * Mathf.PI * 2f);
                        float top = 0.70f - t * 0.24f + wave;
                        float bot = 0.08f + t * 0.24f + wave;
                        if (ny >= bot && ny <= top)
                        {
                            bool isTrim = ny > top - 0.07f || ny < bot + 0.07f;
                            c = isTrim
                                ? new Color(1.0f, 0.95f, 0.55f, 1f)
                                : new Color(0.96f, 0.72f, 0.12f, 1f);
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateUnitClassEmblemSprite(UnitClass unitClass, int size)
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

                    bool hit;
                    bool accent = false;
                    switch (unitClass)
                    {
                        case UnitClass.Sword:
                            hit = SampleSwordEmblem(nx, ny, out accent);
                            break;
                        case UnitClass.Axe:
                            hit = SampleAxeEmblem(nx, ny, out accent);
                            break;
                        case UnitClass.Lance:
                            hit = SampleLanceEmblem(nx, ny, out accent);
                            break;
                        case UnitClass.Archer:
                            hit = SampleArcherEmblem(nx, ny, out accent);
                            break;
                        case UnitClass.Shield:
                            hit = SampleShieldEmblem(nx, ny, out accent);
                            break;
                        case UnitClass.Boss:
                            hit = SampleBossEmblem(nx, ny, out accent);
                            break;
                        default:
                            hit = (nx * nx + ny * ny) <= 0.35f;
                            break;
                    }

                    if (!hit)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else if (accent)
                    {
                        pixels[y * size + x] = new Color(1.0f, 0.86f, 0.36f, 1f);
                    }
                    else
                    {
                        float grad = Mathf.Lerp(0.84f, 1.0f, (ny + 1f) * 0.5f);
                        pixels[y * size + x] = new Color(grad, grad, Mathf.Min(1f, grad + 0.04f), 1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private static bool SampleSwordEmblem(float nx, float ny, out bool accent)
        {
            accent = false;
            // Upright medieval broadsword
            // Blade
            if (ny >= -0.18f && ny <= 0.72f)
            {
                float halfBlade = ny > 0.50f ? Mathf.Lerp(0.11f, 0.0f, (ny - 0.50f) / 0.22f) : 0.11f;
                if (Mathf.Abs(nx) <= halfBlade)
                {
                    return true;
                }
            }

            // Crossguard (gold accent)
            if (ny >= -0.28f && ny <= -0.14f && Mathf.Abs(nx) <= 0.42f)
            {
                accent = true;
                return true;
            }

            // Grip
            if (ny >= -0.60f && ny <= -0.28f && Mathf.Abs(nx) <= 0.075f)
            {
                accent = true;
                return true;
            }

            // Pommel
            if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.64f)) <= 0.12f)
            {
                accent = true;
                return true;
            }

            return false;
        }

        private static bool SampleAxeEmblem(float nx, float ny, out bool accent)
        {
            accent = false;
            // Double-headed heavy battle axe
            // Vertical haft
            if (Mathf.Abs(nx) <= 0.075f && ny >= -0.68f && ny <= 0.68f)
            {
                accent = true;
                return true;
            }

            // Twin curved axe blades
            float ax = Mathf.Abs(nx);
            if (ax >= 0.07f && ax <= 0.66f)
            {
                float bladeHalfH = Mathf.Lerp(0.16f, 0.44f, (ax - 0.07f) / 0.59f);
                float dy = Mathf.Abs(ny - 0.24f);
                if (dy <= bladeHalfH)
                {
                    // Concave crescent outer edge
                    float outerCurve = 0.66f - 0.12f * (dy / Mathf.Max(0.01f, bladeHalfH)) * (dy / Mathf.Max(0.01f, bladeHalfH));
                    if (ax <= outerCurve)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool SampleLanceEmblem(float nx, float ny, out bool accent)
        {
            accent = false;
            // Diagonal knight's lance (bottom-left to top-right)
            float u = (nx + ny) * 0.7071f;
            float v = (-nx + ny) * 0.7071f;

            // Long spear shaft
            if (u >= -0.76f && u <= 0.28f && Mathf.Abs(v) <= 0.065f)
            {
                accent = true;
                return true;
            }

            // Tapered lance head
            if (u >= 0.24f && u <= 0.82f)
            {
                float halfW = Mathf.Lerp(0.22f, 0.0f, (u - 0.24f) / 0.58f);
                if (Mathf.Abs(v) <= halfW)
                {
                    return true;
                }
            }

            // Small war pennant beneath tip
            if (u >= -0.05f && u <= 0.22f && v <= -0.06f && v >= -0.34f + (0.22f - u) * 0.5f)
            {
                accent = true;
                return true;
            }

            return false;
        }

        private static bool SampleArcherEmblem(float nx, float ny, out bool accent)
        {
            accent = false;

            // Rotate into aim-space where +u points diagonally upper-right (45 deg) and v is perpendicular
            float u = (nx + ny) * 0.7071f;
            float v = (-nx + ny) * 0.7071f;
            float av = Mathf.Abs(v);

            // 1. Forward-curved medieval recurve longbow limbs (convex toward +u)
            if (av <= 0.66f)
            {
                float normV = av / 0.66f;
                // Smooth bow belly at u = +0.26 curving back to tips at u = -0.18, with slight recurve flare at tips
                float bowCenterU = 0.26f - 0.44f * normV * normV + (normV > 0.78f ? (normV - 0.78f) * 0.26f : 0f);
                float halfLimbThick = Mathf.Lerp(0.068f, 0.044f, normV);
                if (Mathf.Abs(u - bowCenterU) <= halfLimbThick)
                {
                    accent = true;
                    return true;
                }
            }

            // 2. Small decorative bow grip wrap at center of bow
            if (av <= 0.10f && u >= 0.18f && u <= 0.34f)
            {
                return true;
            }

            // 3. Taut drawn V-shaped bowstring connecting bow tips (-0.12, +-0.62) to nock point (-0.34, 0)
            if (av <= 0.62f)
            {
                float stringU = Mathf.Lerp(-0.34f, -0.12f, av / 0.62f);
                if (Mathf.Abs(u - stringU) <= 0.022f)
                {
                    return true;
                }
            }

            // 4. Clean arrow shaft running from nock through bow center toward arrowhead
            if (u >= -0.58f && u <= 0.56f && av <= 0.040f)
            {
                return true;
            }

            // 5. Crisp barbed steel arrowhead pointing upper-right
            if (u >= 0.42f && u <= 0.84f)
            {
                float t = (u - 0.42f) / 0.42f;
                float outerHalfW = Mathf.Lerp(0.22f, 0.0f, t);
                bool insideOuter = av <= outerHalfW;
                bool insideNotch = u < 0.52f && av > 0.04f && av <= (0.52f - u) * 1.4f;
                if (insideOuter && !insideNotch)
                {
                    return true;
                }
            }

            // 6. Angled twin fletching feathers at tail of arrow
            if (u >= -0.66f && u <= -0.34f && av >= 0.035f && av <= 0.19f)
            {
                float featherShift = (u + 0.34f) * 0.55f;
                float expectedV = 0.04f - featherShift;
                if (Mathf.Abs(av - expectedV) <= 0.055f || (u >= -0.62f && u <= -0.44f && av <= 0.15f))
                {
                    accent = true;
                    return true;
                }
            }

            return false;
        }

        private static bool SampleShieldEmblem(float nx, float ny, out bool accent)
        {
            accent = false;
            // Classic medieval heraldic heater shield
            if (ny > 0.64f || ny < -0.68f)
            {
                return false;
            }

            float maxHalfW;
            if (ny >= 0.05f)
            {
                maxHalfW = 0.56f;
            }
            else
            {
                float t = (0.05f - ny) / 0.73f;
                maxHalfW = 0.56f * (1f - t * t);
            }

            if (Mathf.Abs(nx) > maxHalfW)
            {
                return false;
            }

            // Bold cross-brace accent inside shield
            if (Mathf.Abs(nx) <= 0.10f || (ny >= 0.04f && ny <= 0.22f))
            {
                accent = true;
            }

            return true;
        }

        private static bool SampleBossEmblem(float nx, float ny, out bool accent)
        {
            accent = false;
            // Imposing spiked siege crown + armored war crest
            // Crown base band
            if (ny >= -0.18f && ny <= 0.08f && Mathf.Abs(nx) <= 0.68f)
            {
                accent = true;
                return true;
            }

            // 3 Tall crown spires (left, center, right)
            if (ny >= 0.04f && ny <= 0.72f)
            {
                bool centerSpire = Mathf.Abs(nx) <= Mathf.Lerp(0.22f, 0.0f, (ny - 0.04f) / 0.68f);
                bool leftSpire = ny <= 0.56f && Mathf.Abs(nx + 0.46f) <= Mathf.Lerp(0.22f, 0.0f, (ny - 0.04f) / 0.52f);
                bool rightSpire = ny <= 0.56f && Mathf.Abs(nx - 0.46f) <= Mathf.Lerp(0.22f, 0.0f, (ny - 0.04f) / 0.52f);
                if (centerSpire || leftSpire || rightSpire)
                {
                    accent = true;
                    return true;
                }
            }

            // Armored war-jaw / crest beneath crown
            if (ny >= -0.68f && ny <= -0.18f)
            {
                float t = (-0.18f - ny) / 0.50f;
                float halfW = Mathf.Lerp(0.58f, 0.10f, t);
                if (Mathf.Abs(nx) <= halfW)
                {
                    // Fierce eye slits cut-out
                    bool leftEye = ny >= -0.40f && ny <= -0.28f && nx >= -0.34f && nx <= -0.12f;
                    bool rightEye = ny >= -0.40f && ny <= -0.28f && nx >= 0.12f && nx <= 0.34f;
                    if (!leftEye && !rightEye)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private Sprite CreateUiBorderFrameSprite(int size, int borderPx)
        {
            Texture2D tex = CreateTexture(size, size);
            tex.filterMode = FilterMode.Point;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder =
                        x < borderPx ||
                        x >= size - borderPx ||
                        y < borderPx ||
                        y >= size - borderPx;
                    pixels[y * size + x] = isBorder ? Color.white : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit: size,
                extrude: 0,
                meshType: SpriteMeshType.FullRect,
                border: new Vector4(borderPx, borderPx, borderPx, borderPx));
            _ownedSprites.Add(sprite);
            return sprite;
        }

        private Sprite CreateSkillIconSprite(SkillType skillType, int size)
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
                    pixels[y * size + x] = EvaluateSkillIconPixel(skillType, nx, ny);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private static Color EvaluateSkillIconPixel(SkillType skillType, float nx, float ny)
        {
            float dist = Mathf.Sqrt(nx * nx + ny * ny);
            if (dist > 0.96f)
            {
                return Color.clear;
            }

            // Clean dark circular badge backdrop with subtle colored border ring
            Color bgTint;
            Color rimTint;
            Color symbolColor = Color.clear;

            switch (skillType)
            {
                case SkillType.Heal:
                    bgTint = new Color(0.08f, 0.28f, 0.16f, 0.96f);
                    rimTint = new Color(0.35f, 0.96f, 0.50f, 1f);
                    if ((Mathf.Abs(nx) <= 0.18f && Mathf.Abs(ny) <= 0.56f) ||
                        (Mathf.Abs(ny) <= 0.18f && Mathf.Abs(nx) <= 0.56f))
                    {
                        symbolColor = new Color(0.88f, 1.0f, 0.92f, 1f);
                    }
                    else if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0.46f, 0.44f)) <= 0.08f ||
                             Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.46f, -0.44f)) <= 0.07f)
                    {
                        symbolColor = new Color(0.50f, 1.0f, 0.62f, 1f);
                    }
                    break;

                case SkillType.AttackBuff:
                    bgTint = new Color(0.34f, 0.10f, 0.08f, 0.96f);
                    rimTint = new Color(1.0f, 0.48f, 0.18f, 1f);
                    // Upright sword on left-center + two bold upward chevrons on right
                    if (Mathf.Abs(nx + 0.16f) <= 0.09f && ny >= -0.46f && ny <= 0.54f)
                    {
                        symbolColor = Color.white;
                    }
                    else if (Mathf.Abs(nx + 0.16f) <= 0.28f && ny >= -0.24f && ny <= -0.12f)
                    {
                        symbolColor = new Color(1.0f, 0.84f, 0.28f, 1f);
                    }
                    else if (SampleUpChevron(nx - 0.34f, ny - 0.18f, 0.26f) ||
                             SampleUpChevron(nx - 0.34f, ny + 0.18f, 0.26f))
                    {
                        symbolColor = new Color(1.0f, 0.80f, 0.22f, 1f);
                    }
                    break;

                case SkillType.Whirlwind:
                    bgTint = new Color(0.32f, 0.16f, 0.06f, 0.96f);
                    rimTint = new Color(1.0f, 0.56f, 0.16f, 1f);
                    {
                        float ang = Mathf.Atan2(ny, nx);
                        bool arc1 = dist >= 0.42f && dist <= 0.68f && ang >= -0.4f && ang <= 2.2f;
                        bool arc2 = dist >= 0.42f && dist <= 0.68f && (ang >= 2.75f || ang <= -0.95f);
                        bool core = dist <= 0.20f;
                        if (arc1 || arc2)
                        {
                            symbolColor = new Color(1.0f, 0.84f, 0.34f, 1f);
                        }
                        else if (core)
                        {
                            symbolColor = Color.white;
                        }
                    }
                    break;

                case SkillType.PiercingThrust:
                    bgTint = new Color(0.22f, 0.10f, 0.34f, 0.96f);
                    rimTint = new Color(0.84f, 0.48f, 1.0f, 1f);
                    {
                        // Diagonal piercing lance slicing through two inline diamond nodes
                        float u = (nx + ny) * 0.7071f;
                        float v = (-nx + ny) * 0.7071f;
                        bool shaft = u >= -0.68f && u <= 0.46f && Mathf.Abs(v) <= 0.07f;
                        bool tip = u >= 0.36f && u <= 0.78f && Mathf.Abs(v) <= Mathf.Lerp(0.22f, 0f, (u - 0.36f) / 0.42f);
                        bool node1 = Mathf.Abs(u + 0.12f) + Mathf.Abs(v) <= 0.22f && Mathf.Abs(v) > 0.08f;
                        bool node2 = Mathf.Abs(u - 0.28f) + Mathf.Abs(v) <= 0.22f && Mathf.Abs(v) > 0.08f;
                        if (shaft || tip)
                        {
                            symbolColor = Color.white;
                        }
                        else if (node1 || node2)
                        {
                            symbolColor = new Color(0.76f, 0.48f, 1.0f, 1f);
                        }
                    }
                    break;

                case SkillType.Guard:
                    bgTint = new Color(0.08f, 0.24f, 0.34f, 0.96f);
                    rimTint = new Color(0.32f, 0.94f, 1.0f, 1f);
                    if (dist >= 0.62f && dist <= 0.76f)
                    {
                        symbolColor = new Color(0.45f, 0.96f, 1.0f, 0.95f);
                    }
                    else if (SampleShieldEmblem(nx * 1.45f, ny * 1.45f, out bool shieldAccent))
                    {
                        symbolColor = shieldAccent ? new Color(1.0f, 0.90f, 0.35f, 1f) : Color.white;
                    }
                    break;

                case SkillType.RetreatShot:
                    bgTint = new Color(0.08f, 0.28f, 0.26f, 0.96f);
                    rimTint = new Color(0.40f, 0.96f, 0.86f, 1f);
                    {
                        // Upper-right shot arrow + lower-left retreat chevron
                        float u = (nx + ny) * 0.7071f;
                        float v = (-nx + ny) * 0.7071f;
                        bool shotShaft = u >= -0.05f && u <= 0.56f && Mathf.Abs(v - 0.14f) <= 0.055f;
                        bool shotTip = u >= 0.42f && u <= 0.76f && Mathf.Abs(v - 0.14f) <= Mathf.Lerp(0.18f, 0f, (u - 0.42f) / 0.34f);
                        bool backArrow = SampleLeftChevron(u + 0.36f, v + 0.18f, 0.24f) ||
                                         SampleLeftChevron(u + 0.16f, v + 0.18f, 0.24f);
                        if (shotShaft || shotTip)
                        {
                            symbolColor = new Color(1.0f, 0.92f, 0.42f, 1f);
                        }
                        else if (backArrow)
                        {
                            symbolColor = new Color(0.48f, 1.0f, 0.90f, 1f);
                        }
                    }
                    break;

                case SkillType.StoneBarrage:
                    bgTint = new Color(0.24f, 0.20f, 0.14f, 0.96f);
                    rimTint = new Color(0.92f, 0.82f, 0.56f, 1f);
                    {
                        // Heavy falling boulder + motion streaks from upper-left + impact arc below
                        float rockDist = Vector2.Distance(new Vector2(nx - 0.06f, ny + 0.08f), Vector2.zero);
                        bool rock = rockDist <= 0.34f;
                        bool streak1 = Mathf.Abs((nx + 0.18f) + (ny - 0.32f) * 0.55f) <= 0.045f && ny >= 0.18f && ny <= 0.66f;
                        bool streak2 = Mathf.Abs((nx - 0.16f) + (ny - 0.42f) * 0.55f) <= 0.045f && ny >= 0.24f && ny <= 0.68f;
                        bool crater = ny >= -0.58f && ny <= -0.44f && Mathf.Abs(nx) <= 0.56f;
                        if (rock)
                        {
                            symbolColor = rockDist > 0.26f
                                ? new Color(0.55f, 0.50f, 0.42f, 1f)
                                : new Color(0.86f, 0.82f, 0.74f, 1f);
                        }
                        else if (streak1 || streak2)
                        {
                            symbolColor = new Color(1.0f, 0.82f, 0.44f, 1f);
                        }
                        else if (crater)
                        {
                            symbolColor = new Color(0.92f, 0.74f, 0.38f, 0.90f);
                        }
                    }
                    break;

                case SkillType.FireArrowVolley:
                    bgTint = new Color(0.36f, 0.12f, 0.06f, 0.96f);
                    rimTint = new Color(1.0f, 0.44f, 0.14f, 1f);
                    {
                        // 3 parallel flaming arrows raining down-right
                        float u = (nx - ny) * 0.7071f;
                        float v = (nx + ny) * 0.7071f;
                        bool a1 = SampleRainArrow(u, v + 0.32f);
                        bool a2 = SampleRainArrow(u + 0.08f, v);
                        bool a3 = SampleRainArrow(u - 0.06f, v - 0.32f);
                        if (a1 || a2 || a3)
                        {
                            symbolColor = u > 0.12f
                                ? new Color(1.0f, 0.92f, 0.45f, 1f)
                                : new Color(1.0f, 0.46f, 0.14f, 1f);
                        }
                    }
                    break;

                case SkillType.SiegeQuake:
                default:
                    bgTint = new Color(0.34f, 0.08f, 0.14f, 0.96f);
                    rimTint = new Color(1.0f, 0.24f, 0.34f, 1f);
                    if ((dist >= 0.48f && dist <= 0.62f) || (dist >= 0.20f && dist <= 0.32f))
                    {
                        symbolColor = new Color(1.0f, 0.64f, 0.24f, 1f);
                    }
                    else if (dist <= 0.12f)
                    {
                        symbolColor = Color.white;
                    }
                    break;
            }

            if (symbolColor.a > 0.01f)
            {
                return symbolColor;
            }

            if (dist >= 0.84f)
            {
                return rimTint;
            }

            return bgTint;
        }

        private static bool SampleUpChevron(float lx, float ly, float size)
        {
            float ax = Mathf.Abs(lx) / size;
            float y = ly / size;
            if (ax > 1.0f)
            {
                return false;
            }

            float targetY = 0.45f - ax * 0.85f;
            return Mathf.Abs(y - targetY) <= 0.24f;
        }

        private static bool SampleLeftChevron(float lu, float lv, float size)
        {
            float av = Mathf.Abs(lv) / size;
            float u = lu / size;
            if (av > 1.0f)
            {
                return false;
            }

            float targetU = -0.45f + av * 0.85f;
            return Mathf.Abs(u - targetU) <= 0.26f;
        }

        private static bool SampleRainArrow(float u, float v)
        {
            float av = Mathf.Abs(v);
            bool shaft = u >= -0.58f && u <= 0.34f && av <= 0.045f;
            bool tip = u >= 0.24f && u <= 0.56f && av <= Mathf.Lerp(0.14f, 0f, (u - 0.24f) / 0.32f);
            return shaft || tip;
        }

        private Sprite CreateDiscSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            float center = size * 0.5f;
            float outerRadius = center * 0.96f;
            float rimInner = center * 0.82f;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > outerRadius)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else if (dist > rimInner)
                    {
                        // Crisp bright metallic rim
                        float edgeAlpha = dist > outerRadius - 2f ? Mathf.Clamp01((outerRadius - dist) * 0.5f) : 1f;
                        pixels[y * size + x] = new Color(1.0f, 1.0f, 1.0f, edgeAlpha);
                    }
                    else
                    {
                        float radial = 1f - (dist / rimInner) * 0.18f;
                        pixels[y * size + x] = new Color(radial, radial, radial, 1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateRingSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            float center = size * 0.5f;
            float outerRadius = center * 0.96f;
            float innerRadius = center * 0.78f;
            float midRadius = (outerRadius + innerRadius) * 0.5f;
            float halfBand = (outerRadius - innerRadius) * 0.5f;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float d = Mathf.Abs(dist - midRadius);

                    if (d > halfBand)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        float alpha = Mathf.Clamp01(1f - (d / halfBand) * (d / halfBand));
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateSlashArcSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            float center = size * 0.5f;
            float radius = center * 0.80f;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx); // [-pi, pi]

                    // Crescent arc spanning ~150 degrees centered around +X (angle 0)
                    float absAngle = Mathf.Abs(angle);
                    float maxAngle = 1.32f;
                    if (absAngle > maxAngle)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float taper = 1f - (absAngle / maxAngle);
                    float halfThick = center * 0.16f * Mathf.Sqrt(taper);
                    float radialDiff = Mathf.Abs(dist - radius);
                    if (radialDiff > halfThick)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        float alpha = Mathf.Clamp01((1f - radialDiff / Mathf.Max(0.5f, halfThick)) * Mathf.Clamp01(taper * 1.4f));
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateProjectileSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            float halfH = height * 0.5f;
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width; // 0 = tail, 1 = bright tip (+X)
                    float v = Mathf.Abs((y + 0.5f - halfH) / halfH);

                    float halfWidth = u > 0.72f
                        ? Mathf.Lerp(0.85f, 0.0f, (u - 0.72f) / 0.28f)
                        : Mathf.Lerp(0.18f, 0.42f, u / 0.72f);

                    if (v > halfWidth)
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                    else
                    {
                        float tailFade = Mathf.Clamp01(u * 1.35f);
                        float edgeFade = Mathf.Clamp01(1f - (v / Mathf.Max(0.05f, halfWidth)) * 0.75f);
                        pixels[y * width + x] = new Color(1f, 1f, 1f, tailFade * edgeFade);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: width);
        }

        private Sprite CreatePlusSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            float half = size * 0.5f;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f - half) / half);
                    float ny = Mathf.Abs((y + 0.5f - half) / half);
                    bool inBar = (nx <= 0.24f && ny <= 0.76f) || (ny <= 0.24f && nx <= 0.76f);
                    pixels[y * size + x] = inBar ? Color.white : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        private Sprite CreateTutorialHandPointerSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            tex.SetPixels(GenerateTutorialHandPointerPixels(size));
            tex.Apply();
            return RegisterSprite(tex, pixelsPerUnit: size);
        }

        /// <summary>
        /// Generates a crisp medieval gloved pointing hand facing straight up (+Y)
        /// with fingertip centered at nx = 0.0, ny ≈ +0.895, dark wrought-iron outline,
        /// warm sunlit parchment/ivory glove shading, and antique-bronze riveted cuff.
        /// </summary>
        internal static Color[] GenerateTutorialHandPointerPixels(int size)
        {
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            const float outlineWidth = 0.068f;
            const float aaWidth = 0.024f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    var p = new Vector2(nx, ny);

                    // 1. Index finger pointing straight up along nx = 0
                    float dIndex = SdSegment(p, new Vector2(0.00f, 0.04f), new Vector2(0.00f, 0.78f)) - 0.112f;

                    // 2. Curled middle, ring, and pinky fingers on right side
                    float dMiddle = SdSegment(p, new Vector2(0.19f, -0.02f), new Vector2(0.19f, 0.20f)) - 0.095f;
                    float dRing = SdSegment(p, new Vector2(0.35f, -0.08f), new Vector2(0.35f, 0.12f)) - 0.086f;
                    float dPinky = SdSegment(p, new Vector2(0.49f, -0.17f), new Vector2(0.49f, 0.00f)) - 0.076f;

                    // 3. Thumb tucked cleanly on left side
                    float dThumb = SdSegment(p, new Vector2(-0.15f, -0.26f), new Vector2(-0.37f, 0.03f)) - 0.098f;

                    // 4. Palm body uniting fingers & wrist
                    float dPalm = SdRoundedBox(p - new Vector2(0.10f, -0.19f), new Vector2(0.28f, 0.22f), 0.11f);
                    float dWristBridge = SdRoundedBox(p - new Vector2(0.06f, -0.39f), new Vector2(0.23f, 0.11f), 0.05f);

                    float dGlove = Mathf.Min(dIndex, Mathf.Min(dMiddle, Mathf.Min(dRing, dPinky)));
                    dGlove = Mathf.Min(dGlove, Mathf.Min(dThumb, Mathf.Min(dPalm, dWristBridge)));

                    // 5. Medieval antique-bronze armored cuff at wrist base
                    float cuffT = Mathf.Clamp01((-0.44f - ny) / 0.36f);
                    float cuffHalfW = Mathf.Lerp(0.26f, 0.32f, cuffT);
                    float dCuff = SdRoundedBox(p - new Vector2(0.06f, -0.62f), new Vector2(cuffHalfW, 0.17f), 0.055f);

                    float dTotal = Mathf.Min(dGlove, dCuff);

                    if (dTotal > outlineWidth + aaWidth)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Crisp dark wrought-iron outer outline with smooth anti-aliased silhouette
                    float outerAlpha = Mathf.Clamp01((outlineWidth + aaWidth - dTotal) / aaWidth);
                    Color outlineCol = new Color(0.11f, 0.075f, 0.045f, outerAlpha);

                    if (dTotal > 0f)
                    {
                        pixels[y * size + x] = outlineCol;
                        continue;
                    }

                    Color fillCol;
                    if (dCuff <= dGlove + 0.015f && ny <= -0.44f)
                    {
                        // Antique bronze / forged gold medieval gauntlet cuff
                        float light = Mathf.Clamp01(0.55f + (-nx * 0.35f + (ny + 0.62f) * 0.45f));
                        bool isTrimBand = ny > -0.50f || ny < -0.73f;
                        fillCol = isTrimBand
                            ? Color.Lerp(new Color(0.76f, 0.55f, 0.22f, 1f), new Color(0.98f, 0.84f, 0.44f, 1f), light)
                            : Color.Lerp(new Color(0.42f, 0.28f, 0.14f, 1f), new Color(0.68f, 0.48f, 0.22f, 1f), light);

                        // Forged golden stud rivet in center of cuff
                        float rivetDist = Vector2.Distance(p, new Vector2(0.06f, -0.62f));
                        if (rivetDist <= 0.062f)
                        {
                            fillCol = rivetDist <= 0.044f
                                ? new Color(1.00f, 0.90f, 0.52f, 1f)
                                : new Color(0.22f, 0.14f, 0.07f, 1f);
                        }
                    }
                    else
                    {
                        // Warm sunlit ivory/parchment leather glove for high contrast on dark & bright tiles
                        float light = Mathf.Clamp01(0.58f + (-nx * 0.30f + ny * 0.26f));
                        fillCol = Color.Lerp(
                            new Color(0.84f, 0.68f, 0.44f, 1f),
                            new Color(1.00f, 0.96f, 0.84f, 1f),
                            light);

                        // Subtle finger seam creases between curled knuckles for clear hand readability
                        bool crease1 = Mathf.Abs(nx - 0.105f) < 0.020f && ny > -0.10f && ny < 0.19f;
                        bool crease2 = Mathf.Abs(nx - 0.275f) < 0.019f && ny > -0.12f && ny < 0.14f;
                        bool crease3 = Mathf.Abs(nx - 0.425f) < 0.018f && ny > -0.18f && ny < 0.05f;
                        bool thumbCrease = Mathf.Abs((nx + 0.15f) + (ny + 0.12f) * 0.55f) < 0.020f && ny > -0.26f && ny < -0.02f;
                        if (crease1 || crease2 || crease3 || thumbCrease)
                        {
                            fillCol = Color.Lerp(fillCol, new Color(0.36f, 0.24f, 0.12f, 1f), 0.52f);
                        }

                        // Soft bright highlight on the pointing index fingertip
                        float tipHighlight = Vector2.Distance(p, new Vector2(-0.02f, 0.77f));
                        if (tipHighlight < 0.068f)
                        {
                            fillCol = Color.Lerp(fillCol, new Color(1.0f, 0.99f, 0.93f, 1f), 0.55f);
                        }
                    }

                    // Smooth inner edge transition into the dark outline
                    float innerBlend = Mathf.Clamp01(-dTotal / aaWidth);
                    pixels[y * size + x] = Color.Lerp(outlineCol, fillCol, innerBlend);
                }
            }

            return pixels;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float denom = Vector2.Dot(ba, ba);
            float h = denom > 0.00001f ? Mathf.Clamp01(Vector2.Dot(pa, ba) / denom) : 0f;
            return (pa - ba * h).magnitude;
        }

        private static float SdRoundedBox(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(q.x, q.y), 0f);
            return outside + inside - radius;
        }

        private static Color BlendOver(Color dst, Color src)
        {
            if (src.a <= 0.001f)
            {
                return dst;
            }

            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.001f)
            {
                return Color.clear;
            }

            float r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA;
            float g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA;
            float b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA;
            return new Color(r, g, b, outA);
        }
    }
}
