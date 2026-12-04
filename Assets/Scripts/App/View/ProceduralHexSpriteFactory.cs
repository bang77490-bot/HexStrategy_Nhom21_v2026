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
    public sealed partial class ProceduralHexSpriteFactory : IDisposable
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
        private Sprite _gameLogoSprite;
        private Sprite _defenseStructureSprite;
        private Sprite _readyStarSprite;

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
                    DestroyObject(_ownedSprites[i]);
                }
            }

            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                if (_ownedTextures[i] != null)
                {
                    DestroyObject(_ownedTextures[i]);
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
            _gameLogoSprite = null;
            _defenseStructureSprite = null;
            _readyStarSprite = null;
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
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
    }
}
