using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexStrategy.App.View
{
    public enum UiSpriteKind
    {
        MedievalBackdropPattern = 0,
        BackdropVignette = 1,
        BackdropFrame = 2,
        PanelCard = 3,
        SubPanel = 4,
        HudBar = 5,
        ButtonStandard = 6,
        ButtonPrimary = 7,
        ButtonIron = 8,
        ButtonCrimson = 9,
        ButtonBronze = 10,
        SelectionFrame = 11,
        DividerLine = 12,
        ChromeTab = 13
    }

    public readonly struct UiSpriteSpec
    {
        public readonly UiSpriteKind Kind;
        public readonly int Width;
        public readonly int Height;
        public readonly Vector4 Border;
        public readonly TextureWrapMode WrapMode;
        public readonly float PixelsPerUnit;
        public readonly string AssetFileName;

        public UiSpriteSpec(
            UiSpriteKind kind,
            int width,
            int height,
            Vector4 border,
            TextureWrapMode wrapMode,
            float pixelsPerUnit,
            string assetFileName)
        {
            Kind = kind;
            Width = width;
            Height = height;
            Border = border;
            WrapMode = wrapMode;
            PixelsPerUnit = pixelsPerUnit;
            AssetFileName = assetFileName;
        }
    }

    /// <summary>
    /// Generates crisp 2D Medieval Warrior UI sprites with proper 9-slice borders:
    /// torchlit fortress stone &amp; dark oak backdrops, heraldic shield-corner frames,
    /// wrought-iron / antique-bronze framed cards and buttons with corner rivets,
    /// warm timber HUD bars, and medieval banner selection frames.
    /// Pure presentation helper in HexStrategy.App — contains zero gameplay rules.
    /// </summary>
    public sealed class ProceduralUiSpriteFactory : IDisposable
    {
        private readonly struct MedievalPlaquePalette
        {
            public readonly Color BodyBottom;
            public readonly Color BodyTop;
            public readonly Color RimTop;
            public readonly Color RimSide;
            public readonly Color RimBottom;
            public readonly Color GrooveColor;
            public readonly Color RivetMetal;
            public readonly Color RivetHighlight;
            public readonly float GrainStrength;
            public readonly bool IsWoodGrain;

            public MedievalPlaquePalette(
                Color bodyBottom,
                Color bodyTop,
                Color rimTop,
                Color rimSide,
                Color rimBottom,
                Color grooveColor,
                Color rivetMetal,
                Color rivetHighlight,
                float grainStrength,
                bool isWoodGrain)
            {
                BodyBottom = bodyBottom;
                BodyTop = bodyTop;
                RimTop = rimTop;
                RimSide = rimSide;
                RimBottom = rimBottom;
                GrooveColor = grooveColor;
                RivetMetal = rivetMetal;
                RivetHighlight = rivetHighlight;
                GrainStrength = grainStrength;
                IsWoodGrain = isWoodGrain;
            }
        }

        private static readonly Color ColOuterIronStroke = new Color(0.094f, 0.067f, 0.047f, 1.0f);
        private static readonly Color ColDeepRivetRing = new Color(0.08f, 0.055f, 0.038f, 1.0f);

        private readonly Dictionary<UiSpriteKind, Sprite> _cache = new Dictionary<UiSpriteKind, Sprite>();
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        public static UiSpriteSpec GetSpec(UiSpriteKind kind)
        {
            switch (kind)
            {
                case UiSpriteKind.MedievalBackdropPattern:
                    return new UiSpriteSpec(kind, 128, 128, Vector4.zero, TextureWrapMode.Repeat, 100f, "ui_medieval_stone_oak_pattern.png");
                case UiSpriteKind.BackdropVignette:
                    return new UiSpriteSpec(kind, 512, 288, Vector4.zero, TextureWrapMode.Clamp, 100f, "ui_medieval_backdrop.png");
                case UiSpriteKind.BackdropFrame:
                    return new UiSpriteSpec(kind, 192, 192, new Vector4(64f, 64f, 64f, 64f), TextureWrapMode.Clamp, 100f, "ui_medieval_backdrop_frame.png");
                case UiSpriteKind.PanelCard:
                    return new UiSpriteSpec(kind, 128, 128, new Vector4(28f, 28f, 28f, 28f), TextureWrapMode.Clamp, 100f, "ui_medieval_panel_card.png");
                case UiSpriteKind.SubPanel:
                    return new UiSpriteSpec(kind, 96, 96, new Vector4(18f, 18f, 18f, 18f), TextureWrapMode.Clamp, 100f, "ui_medieval_sub_panel.png");
                case UiSpriteKind.HudBar:
                    return new UiSpriteSpec(kind, 64, 64, new Vector4(14f, 14f, 14f, 14f), TextureWrapMode.Clamp, 100f, "ui_medieval_hud_bar.png");
                case UiSpriteKind.ButtonStandard:
                    return new UiSpriteSpec(kind, 96, 64, new Vector4(20f, 16f, 20f, 16f), TextureWrapMode.Clamp, 100f, "ui_medieval_button_standard.png");
                case UiSpriteKind.ButtonPrimary:
                    return new UiSpriteSpec(kind, 96, 64, new Vector4(24f, 16f, 24f, 16f), TextureWrapMode.Clamp, 100f, "ui_medieval_button_primary.png");
                case UiSpriteKind.ButtonIron:
                    return new UiSpriteSpec(kind, 96, 64, new Vector4(20f, 16f, 20f, 16f), TextureWrapMode.Clamp, 100f, "ui_medieval_button_iron.png");
                case UiSpriteKind.ButtonCrimson:
                    return new UiSpriteSpec(kind, 96, 64, new Vector4(20f, 16f, 20f, 16f), TextureWrapMode.Clamp, 100f, "ui_medieval_button_crimson.png");
                case UiSpriteKind.ButtonBronze:
                    return new UiSpriteSpec(kind, 96, 64, new Vector4(20f, 16f, 20f, 16f), TextureWrapMode.Clamp, 100f, "ui_medieval_button_bronze.png");
                case UiSpriteKind.SelectionFrame:
                    return new UiSpriteSpec(kind, 64, 64, new Vector4(14f, 14f, 14f, 14f), TextureWrapMode.Clamp, 100f, "ui_medieval_selection_frame.png");
                case UiSpriteKind.DividerLine:
                    return new UiSpriteSpec(kind, 96, 12, new Vector4(24f, 0f, 24f, 0f), TextureWrapMode.Clamp, 100f, "ui_medieval_divider_line.png");
                case UiSpriteKind.ChromeTab:
                    return new UiSpriteSpec(kind, 96, 48, new Vector4(18f, 0f, 18f, 16f), TextureWrapMode.Clamp, 100f, "ui_medieval_chrome_tab.png");
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported UiSpriteKind.");
            }
        }

        public Sprite GetSprite(UiSpriteKind kind)
        {
            if (_cache.TryGetValue(kind, out Sprite cached) && cached != null)
            {
                return cached;
            }

            UiSpriteSpec spec = GetSpec(kind);
            Color[] pixels = GeneratePixels(kind);

            var tex = new Texture2D(spec.Width, spec.Height, TextureFormat.RGBA32, mipChain: false)
            {
                name = $"ProcMedievalUiTex_{kind}",
                filterMode = FilterMode.Bilinear,
                wrapMode = spec.WrapMode
            };
            tex.SetPixels(pixels);
            tex.Apply();
            _ownedTextures.Add(tex);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, spec.Width, spec.Height),
                new Vector2(0.5f, 0.5f),
                spec.PixelsPerUnit,
                extrude: 0u,
                meshType: SpriteMeshType.FullRect,
                border: spec.Border);
            sprite.name = $"ProcMedievalUiSprite_{kind}";

            _ownedSprites.Add(sprite);
            _cache[kind] = sprite;
            return sprite;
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
            _cache.Clear();
        }

        /// <summary>
        /// Pure deterministic pixel generator for Medieval Warrior UI sprites.
        /// Used by runtime Sprite.Create, Editor PNG asset baking, and EditMode unit tests.
        /// </summary>
        public static Color[] GeneratePixels(UiSpriteKind kind)
        {
            UiSpriteSpec spec = GetSpec(kind);
            switch (kind)
            {
                case UiSpriteKind.MedievalBackdropPattern:
                    return GenerateMedievalStoneOakPattern(spec.Width, spec.Height);
                case UiSpriteKind.BackdropVignette:
                    return GenerateMedievalWarHallBackdrop(spec.Width, spec.Height);
                case UiSpriteKind.BackdropFrame:
                    return GenerateMedievalWarriorBackdropFrame(spec.Width, spec.Height);
                case UiSpriteKind.PanelCard:
                    return GenerateMedievalColoredPlaque(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 3.0f,
                        outerRimThickness: 2.8f,
                        cornerClaspSize: 16.0f,
                        rivetInset: 11.0f,
                        rivetRadius: 2.4f,
                        includeSideCrest: false,
                        palette: new MedievalPlaquePalette(
                            bodyBottom: new Color(0.173f, 0.118f, 0.082f, 1.0f),
                            bodyTop: new Color(0.224f, 0.153f, 0.106f, 1.0f),
                            rimTop: new Color(0.812f, 0.635f, 0.306f, 1.0f),
                            rimSide: new Color(0.620f, 0.463f, 0.204f, 1.0f),
                            rimBottom: new Color(0.388f, 0.271f, 0.102f, 1.0f),
                            grooveColor: new Color(0.106f, 0.071f, 0.047f, 1.0f),
                            rivetMetal: new Color(0.45f, 0.40f, 0.35f, 1.0f),
                            rivetHighlight: new Color(0.82f, 0.74f, 0.62f, 1.0f),
                            grainStrength: 0.022f,
                            isWoodGrain: true));
                case UiSpriteKind.SubPanel:
                    return GenerateTintableSubPanel(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 2.0f,
                        outerRimThickness: 1.8f,
                        interiorBottomLum: 0.42f,
                        interiorTopLum: 0.47f,
                        grainStrength: 0.016f,
                        rimLum: 0.84f,
                        grooveLum: 0.22f,
                        innerTrimLum: 0.60f,
                        cornerClaspSize: 10.0f,
                        rivetInset: 7.0f,
                        rivetRadius: 1.5f);
                case UiSpriteKind.HudBar:
                    return GenerateMedievalHudTimberBar(spec.Width, spec.Height);
                case UiSpriteKind.ButtonStandard:
                    return GenerateMedievalColoredPlaque(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 2.5f,
                        outerRimThickness: 2.5f,
                        cornerClaspSize: 11.0f,
                        rivetInset: 8.5f,
                        rivetRadius: 2.0f,
                        includeSideCrest: false,
                        palette: new MedievalPlaquePalette(
                            bodyBottom: new Color(0.220f, 0.145f, 0.095f, 1.0f),
                            bodyTop: new Color(0.320f, 0.215f, 0.145f, 1.0f),
                            rimTop: new Color(0.820f, 0.650f, 0.330f, 1.0f),
                            rimSide: new Color(0.660f, 0.490f, 0.220f, 1.0f),
                            rimBottom: new Color(0.430f, 0.300f, 0.130f, 1.0f),
                            grooveColor: new Color(0.115f, 0.075f, 0.048f, 1.0f),
                            rivetMetal: new Color(0.42f, 0.376f, 0.337f, 1.0f),
                            rivetHighlight: new Color(0.784f, 0.733f, 0.659f, 1.0f),
                            grainStrength: 0.022f,
                            isWoodGrain: true));
                case UiSpriteKind.ButtonPrimary:
                    return GenerateMedievalColoredPlaque(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 3.0f,
                        outerRimThickness: 2.8f,
                        cornerClaspSize: 12.5f,
                        rivetInset: 8.5f,
                        rivetRadius: 2.0f,
                        includeSideCrest: true,
                        palette: new MedievalPlaquePalette(
                            bodyBottom: new Color(0.160f, 0.275f, 0.155f, 1.0f),
                            bodyTop: new Color(0.240f, 0.390f, 0.220f, 1.0f),
                            rimTop: new Color(0.900f, 0.740f, 0.380f, 1.0f),
                            rimSide: new Color(0.730f, 0.550f, 0.250f, 1.0f),
                            rimBottom: new Color(0.480f, 0.340f, 0.140f, 1.0f),
                            grooveColor: new Color(0.095f, 0.125f, 0.070f, 1.0f),
                            rivetMetal: new Color(0.46f, 0.42f, 0.36f, 1.0f),
                            rivetHighlight: new Color(0.84f, 0.78f, 0.66f, 1.0f),
                            grainStrength: 0.018f,
                            isWoodGrain: true));
                case UiSpriteKind.ButtonIron:
                    return GenerateMedievalColoredPlaque(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 2.5f,
                        outerRimThickness: 2.5f,
                        cornerClaspSize: 11.0f,
                        rivetInset: 8.5f,
                        rivetRadius: 2.0f,
                        includeSideCrest: false,
                        palette: new MedievalPlaquePalette(
                            bodyBottom: new Color(0.245f, 0.220f, 0.195f, 1.0f),
                            bodyTop: new Color(0.340f, 0.305f, 0.270f, 1.0f),
                            rimTop: new Color(0.800f, 0.630f, 0.320f, 1.0f),
                            rimSide: new Color(0.640f, 0.480f, 0.220f, 1.0f),
                            rimBottom: new Color(0.420f, 0.290f, 0.130f, 1.0f),
                            grooveColor: new Color(0.115f, 0.100f, 0.088f, 1.0f),
                            rivetMetal: new Color(0.48f, 0.44f, 0.40f, 1.0f),
                            rivetHighlight: new Color(0.82f, 0.77f, 0.70f, 1.0f),
                            grainStrength: 0.020f,
                            isWoodGrain: false));
                case UiSpriteKind.ButtonCrimson:
                    return GenerateMedievalColoredPlaque(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 2.5f,
                        outerRimThickness: 2.5f,
                        cornerClaspSize: 11.0f,
                        rivetInset: 8.5f,
                        rivetRadius: 2.0f,
                        includeSideCrest: false,
                        palette: new MedievalPlaquePalette(
                            bodyBottom: new Color(0.360f, 0.105f, 0.100f, 1.0f),
                            bodyTop: new Color(0.510f, 0.155f, 0.145f, 1.0f),
                            rimTop: new Color(0.840f, 0.660f, 0.330f, 1.0f),
                            rimSide: new Color(0.680f, 0.500f, 0.230f, 1.0f),
                            rimBottom: new Color(0.450f, 0.310f, 0.130f, 1.0f),
                            grooveColor: new Color(0.160f, 0.055f, 0.050f, 1.0f),
                            rivetMetal: new Color(0.45f, 0.40f, 0.36f, 1.0f),
                            rivetHighlight: new Color(0.82f, 0.74f, 0.65f, 1.0f),
                            grainStrength: 0.018f,
                            isWoodGrain: true));
                case UiSpriteKind.ButtonBronze:
                    return GenerateMedievalColoredPlaque(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 2.5f,
                        outerRimThickness: 2.5f,
                        cornerClaspSize: 11.0f,
                        rivetInset: 8.5f,
                        rivetRadius: 2.0f,
                        includeSideCrest: false,
                        palette: new MedievalPlaquePalette(
                            bodyBottom: new Color(0.360f, 0.220f, 0.100f, 1.0f),
                            bodyTop: new Color(0.490f, 0.310f, 0.145f, 1.0f),
                            rimTop: new Color(0.880f, 0.720f, 0.380f, 1.0f),
                            rimSide: new Color(0.720f, 0.540f, 0.250f, 1.0f),
                            rimBottom: new Color(0.480f, 0.330f, 0.140f, 1.0f),
                            grooveColor: new Color(0.160f, 0.095f, 0.045f, 1.0f),
                            rivetMetal: new Color(0.46f, 0.41f, 0.35f, 1.0f),
                            rivetHighlight: new Color(0.85f, 0.78f, 0.64f, 1.0f),
                            grainStrength: 0.020f,
                            isWoodGrain: true));
                case UiSpriteKind.SelectionFrame:
                    return GenerateMedievalBannerFrame(spec.Width, spec.Height, cornerNotchPx: 2.5f, borderThickness: 3.0f);
                case UiSpriteKind.DividerLine:
                    return GenerateMedievalCrestDivider(spec.Width, spec.Height);
                case UiSpriteKind.ChromeTab:
                    return GenerateMedievalChromeTab(spec.Width, spec.Height);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported UiSpriteKind.");
            }
        }

        private static Color[] GenerateMedievalStoneOakPattern(int width, int height)
        {
            // Repeating weathered fortress ashlar stone mortar & chisel relief + faint oak grain (ZERO hexagons)
            var pixels = new Color[width * height];
            const int rowHeight = 32;
            const int blockWidth = 64;

            for (int y = 0; y < height; y++)
            {
                int row = y / rowHeight;
                int localY = y % rowHeight;
                float distHSeam = Mathf.Min(localY, rowHeight - 1 - localY);
                int rowOffset = (row & 1) == 1 ? blockWidth / 2 : 0;

                for (int x = 0; x < width; x++)
                {
                    int shiftedX = (x + rowOffset) % width;
                    int localX = shiftedX % blockWidth;
                    float distVSeam = Mathf.Min(localX, blockWidth - 1 - localX);

                    float seamDist = Mathf.Min(distHSeam, distVSeam);
                    float seamAlpha = seamDist <= 1.25f
                        ? Mathf.Clamp01(1.0f - (seamDist / 1.55f)) * 0.68f
                        : 0f;

                    // Subtle stone-edge chisel highlight right beneath horizontal mortar line
                    float lipAlpha = (localY >= 2 && localY <= 3 && ((x + y * 3) % 7 != 0))
                        ? 0.28f
                        : 0f;

                    // Sparse weathered oak/chisel score ticks on block interior
                    float h = Hash01(x, y);
                    float grainAlpha = 0f;
                    if (seamDist > 4f && localY >= 10 && localY <= 22 && h > 0.945f)
                    {
                        grainAlpha = 0.27f;
                    }

                    float alpha = Mathf.Clamp01(Mathf.Max(seamAlpha, Mathf.Max(lipAlpha, grainAlpha)));
                    pixels[y * width + x] = alpha > 0.01f
                        ? new Color(0.95f, 0.87f, 0.72f, alpha)
                        : Color.clear;
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalWarHallBackdrop(int width, int height)
        {
            // Torchlit fortress stone wall & dark oak war-room backdrop with radial torch vignette
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            const int rowHeight = 36;
            const int blockWidth = 72;

            Color colCenterTorch = new Color(0.294f, 0.204f, 0.129f, 1.0f); // #4B3421
            Color colMidOak = new Color(0.180f, 0.122f, 0.078f, 1.0f);      // #2E1F14
            Color colDarkCorner = new Color(0.078f, 0.051f, 0.031f, 1.0f);  // #140D08
            Color colSconceAmber = new Color(0.24f, 0.135f, 0.035f, 1.0f);

            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f - halfH) / halfH;
                int row = y / rowHeight;
                int localY = y % rowHeight;
                float distHSeam = Mathf.Min(localY, rowHeight - 1 - localY);
                int rowOffset = (row & 1) == 1 ? blockWidth / 2 : 0;

                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / halfW;
                    float radial = Mathf.Sqrt(nx * nx * 0.72f + (ny - 0.12f) * (ny - 0.12f) * 1.12f);

                    Color baseCol = radial < 0.62f
                        ? Color.Lerp(colCenterTorch, colMidOak, radial / 0.62f)
                        : Color.Lerp(colMidOak, colDarkCorner, Mathf.Clamp01((radial - 0.62f) / 0.68f));

                    // Twin upper torch sconce warm amber pools
                    float dLeftSconce = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.62f, 0.42f));
                    float dRightSconce = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.62f, 0.42f));
                    float sconceGlow = Mathf.Clamp01(1.0f - dLeftSconce / 0.70f) * 0.42f +
                                       Mathf.Clamp01(1.0f - dRightSconce / 0.70f) * 0.42f;
                    if (sconceGlow > 0.001f)
                    {
                        baseCol += colSconceAmber * sconceGlow;
                    }

                    // Running-bond stone course texture
                    int shiftedX = x + rowOffset;
                    int blockCol = shiftedX / blockWidth;
                    int localX = shiftedX % blockWidth;
                    float distVSeam = Mathf.Min(localX, blockWidth - 1 - localX);
                    float seamDist = Mathf.Min(distHSeam, distVSeam);

                    float blockVariation = (Hash01(blockCol * 17, row * 31) - 0.5f) * 0.07f;
                    float stoneTone = 1.0f + blockVariation;
                    if (seamDist < 1.5f)
                    {
                        stoneTone *= Mathf.Lerp(0.74f, 1.0f, seamDist / 1.5f);
                    }
                    else if (localY >= rowHeight - 3)
                    {
                        stoneTone *= 1.06f; // Top catchlight on dressed stone
                    }
                    else if (localY <= 2)
                    {
                        stoneTone *= 0.92f; // Bottom undercut shadow
                    }

                    float fineGrain = (Hash01(x, y) - 0.5f) * 0.026f;
                    float r = Mathf.Clamp01(baseCol.r * stoneTone + fineGrain);
                    float g = Mathf.Clamp01(baseCol.g * stoneTone + fineGrain * 0.85f);
                    float b = Mathf.Clamp01(baseCol.b * stoneTone + fineGrain * 0.65f);

                    pixels[y * width + x] = new Color(r, g, b, 1.0f);
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalWarriorBackdropFrame(int width, int height)
        {
            // 9-slice (64,64,64,64) medieval timber-iron perimeter frame + corner heraldic heater-shield crests
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            const float outerFrameWidth = 17.0f;

            Color colTimberRail = new Color(0.185f, 0.125f, 0.082f, 1.0f);
            Color colBronzeTop = new Color(0.83f, 0.66f, 0.34f, 1.0f);
            Color colBronzeMid = new Color(0.64f, 0.48f, 0.21f, 1.0f);
            Color colBronzeDark = new Color(0.42f, 0.29f, 0.13f, 1.0f);
            Color colGroove = new Color(0.085f, 0.058f, 0.038f, 1.0f);
            Color colCrimsonShieldBot = new Color(0.431f, 0.133f, 0.114f, 1.0f);
            Color colCrimsonShieldTop = new Color(0.561f, 0.184f, 0.157f, 1.0f);
            Color colGoldCrest = new Color(0.92f, 0.77f, 0.40f, 1.0f);
            Color colRivetMetal = new Color(0.44f, 0.40f, 0.35f, 1.0f);
            Color colRivetHi = new Color(0.84f, 0.77f, 0.64f, 1.0f);

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                float dy = Mathf.Abs(py - halfH);
                float distToVertEdge = halfH - dy;
                bool isTopHalf = py > halfH;

                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float dx = Mathf.Abs(px - halfW);
                    float distToHorizEdge = halfW - dx;
                    float edgeDist = Mathf.Min(distToHorizEdge, distToVertEdge);

                    Color outCol = Color.clear;

                    // 1. Continuous distortion-free outer timber & bronze molding rails
                    if (edgeDist < outerFrameWidth)
                    {
                        if (edgeDist < 1.2f)
                        {
                            outCol = ColOuterIronStroke;
                        }
                        else if (edgeDist < 4.5f)
                        {
                            outCol = isTopHalf ? colBronzeTop : colBronzeMid;
                        }
                        else if (edgeDist < 6.0f)
                        {
                            outCol = colGroove;
                        }
                        else if (edgeDist < 13.5f)
                        {
                            float grain = (Hash01(x, y) - 0.5f) * 0.03f;
                            outCol = new Color(
                                Mathf.Clamp01(colTimberRail.r + grain),
                                Mathf.Clamp01(colTimberRail.g + grain * 0.85f),
                                Mathf.Clamp01(colTimberRail.b + grain * 0.70f),
                                1.0f);
                        }
                        else if (edgeDist < 15.2f)
                        {
                            outCol = colBronzeMid;
                        }
                        else
                        {
                            outCol = colGroove;
                        }
                    }

                    // 2. Corner hammered bronze L-clasp brackets + studs (strictly inside 64x64 non-stretched corners)
                    bool inCornerZone = distToHorizEdge < 58.0f && distToVertEdge < 58.0f;
                    if (inCornerZone)
                    {
                        bool onBracketArm =
                            (distToHorizEdge < 46.0f && distToVertEdge < 21.0f) ||
                            (distToVertEdge < 46.0f && distToHorizEdge < 21.0f);
                        if (onBracketArm)
                        {
                            float bEdge = Mathf.Min(
                                distToHorizEdge < 21.0f ? 21.0f - distToHorizEdge : 46.0f - distToHorizEdge,
                                distToVertEdge < 21.0f ? 21.0f - distToVertEdge : 46.0f - distToVertEdge);
                            if (edgeDist >= 1.2f)
                            {
                                outCol = bEdge < 1.5f
                                    ? colGroove
                                    : (bEdge < 3.5f ? colBronzeDark : (isTopHalf ? colBronzeTop : colBronzeMid));
                            }

                            // Corner bracket rivets (strictly inside 64x64 corners)
                            float dRivetA = Vector2.Distance(new Vector2(distToHorizEdge, distToVertEdge), new Vector2(36.0f, 10.5f));
                            float dRivetB = Vector2.Distance(new Vector2(distToHorizEdge, distToVertEdge), new Vector2(10.5f, 36.0f));
                            float dRivetMin = Mathf.Min(dRivetA, dRivetB);
                            if (dRivetMin <= 3.0f)
                            {
                                outCol = dRivetMin <= 2.0f ? colRivetHi : colGroove;
                            }
                        }

                        // 3. Heraldic heater-shield warrior crest anchored in each corner (~30px inward)
                        float shieldCenterX = px < halfW ? 30.0f : width - 30.0f;
                        float shieldCenterY = py < halfH ? 30.0f : height - 30.0f;
                        float sx = (px - shieldCenterX) / 14.5f;
                        float sy = (py - shieldCenterY) / 16.5f; // Always upright in screen space

                        float shieldSdf = EvaluateHeaterShieldSdf(sx, sy);
                        if (shieldSdf <= 0.14f)
                        {
                            if (shieldSdf > 0.04f)
                            {
                                outCol = ColOuterIronStroke;
                            }
                            else if (shieldSdf > -0.13f)
                            {
                                outCol = sy > 0.15f ? colGoldCrest : colBronzeMid;
                            }
                            else
                            {
                                Color fieldCol = Color.Lerp(colCrimsonShieldBot, colCrimsonShieldTop, Mathf.Clamp01((sy + 1f) * 0.5f));
                                // Burnished gold central cross & boss emblem on shield face
                                bool onVerticalBar = Mathf.Abs(sx) <= 0.11f && sy >= -0.68f && sy <= 0.68f;
                                bool onHorizontalBar = Mathf.Abs(sy - 0.10f) <= 0.11f && Mathf.Abs(sx) <= 0.56f;
                                float bossDist = Mathf.Sqrt(sx * sx + (sy - 0.10f) * (sy - 0.10f));
                                if (bossDist <= 0.19f || onVerticalBar || onHorizontalBar)
                                {
                                    fieldCol = bossDist <= 0.11f ? colRivetHi : colGoldCrest;
                                }

                                outCol = fieldCol;
                            }
                        }
                        else if (outCol.a <= 0.001f && distToHorizEdge < 28.0f && distToVertEdge < 28.0f)
                        {
                            // Corner backing behind shield
                            outCol = colRivetMetal * 0.35f;
                            outCol.a = 0.85f;
                        }
                    }

                    pixels[y * width + x] = outCol;
                }
            }

            return pixels;
        }

        private static float EvaluateHeaterShieldSdf(float sx, float sy)
        {
            // Upright medieval heater shield: flat top at sy = +0.86, curved tapering sides to point at sy = -0.94
            if (sy > 0.86f)
            {
                float overY = sy - 0.86f;
                float overX = Mathf.Max(0f, Mathf.Abs(sx) - 0.82f);
                return Mathf.Sqrt(overX * overX + overY * overY);
            }

            if (sy < -0.94f)
            {
                return -0.94f - sy + Mathf.Abs(sx);
            }

            float t = Mathf.Clamp01((0.86f - sy) / 1.80f);
            // Wide shoulder at top, tapering smoothly along quadratic curve to pointed tip
            float halfSpan = t < 0.35f
                ? 0.82f
                : Mathf.Max(0.02f, 0.82f * (1.0f - Mathf.Pow((t - 0.35f) / 0.65f, 1.45f)));
            return Mathf.Abs(sx) - halfSpan;
        }

        private static Color[] GenerateMedievalColoredPlaque(
            int width,
            int height,
            float cornerNotchPx,
            float outerRimThickness,
            float cornerClaspSize,
            float rivetInset,
            float rivetRadius,
            bool includeSideCrest,
            MedievalPlaquePalette palette)
        {
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            const float inset = 0.5f;
            const float outerStrokeWidth = 0.85f;

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                float dy = Mathf.Abs(py - halfH);
                float distToVertEdge = halfH - inset - dy;
                float tY = py / height;
                float woodFiber = Mathf.Sin(py * 0.52f) * 0.6f + Mathf.Sin(py * 1.42f) * 0.4f;
                bool isTopHalf = py > halfH;

                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float dx = Mathf.Abs(px - halfW);
                    float distToHorizEdge = halfW - inset - dx;

                    bool inCornerNotch = distToHorizEdge < cornerNotchPx && distToVertEdge < cornerNotchPx;
                    float edgeDist = Mathf.Min(distToHorizEdge, distToVertEdge);
                    if (edgeDist < 0f || inCornerNotch)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    // 1. Base material body (oak wood grain or warm hammered iron)
                    float microNoise = (Hash01(x, y) - 0.5f) * palette.GrainStrength;
                    float grain = palette.IsWoodGrain
                        ? woodFiber * (palette.GrainStrength * 0.55f) + microNoise
                        : microNoise * 1.25f;
                    Color bodyCol = Color.Lerp(palette.BodyBottom, palette.BodyTop, tY);
                    Color col = new Color(
                        Mathf.Clamp01(bodyCol.r + grain),
                        Mathf.Clamp01(bodyCol.g + grain * 0.92f),
                        Mathf.Clamp01(bodyCol.b + grain * 0.85f),
                        1.0f);

                    float rimEnd = outerStrokeWidth + outerRimThickness;
                    float grooveEnd = rimEnd + 1.3f;
                    float innerBevelEnd = grooveEnd + 1.5f;

                    // 2. Subtle inner bevel highlight on top / grounding shadow on bottom
                    if (edgeDist >= grooveEnd && edgeDist < innerBevelEnd)
                    {
                        col = isTopHalf
                            ? Color.Lerp(col, palette.RimTop, 0.35f)
                            : Color.Lerp(col, palette.GrooveColor, 0.48f);
                    }
                    else if (edgeDist >= rimEnd && edgeDist < grooveEnd)
                    {
                        col = palette.GrooveColor;
                    }
                    else if (edgeDist >= outerStrokeWidth && edgeDist < rimEnd)
                    {
                        // 3D beveled burnished gold/bronze border
                        bool isTopEdge = distToVertEdge <= distToHorizEdge && isTopHalf;
                        bool isBottomEdge = distToVertEdge <= distToHorizEdge && !isTopHalf;
                        col = isTopEdge
                            ? palette.RimTop
                            : (isBottomEdge ? palette.RimBottom : palette.RimSide);
                    }
                    else if (edgeDist < outerStrokeWidth)
                    {
                        col = ColOuterIronStroke;
                    }

                    // 3. Reinforced bronze/iron L-clasp + forged corner rivet in 4 corners (safely inside 9-slice borders)
                    if (distToHorizEdge < cornerClaspSize && distToVertEdge < cornerClaspSize)
                    {
                        if (edgeDist >= outerStrokeWidth && edgeDist < rimEnd + 1.4f)
                        {
                            col = isTopHalf ? palette.RimTop : palette.RimSide;
                        }

                        float rdx = distToHorizEdge - rivetInset;
                        float rdy = distToVertEdge - rivetInset;
                        float rivetDist = Mathf.Sqrt(rdx * rdx + rdy * rdy);
                        if (rivetDist <= rivetRadius + 0.9f)
                        {
                            if (rivetDist <= rivetRadius)
                            {
                                // Top-left forged rivet catchlight
                                bool isUpperLeftHighlight = (rdx + rdy) < 0.25f && rivetDist < rivetRadius * 0.85f;
                                col = isUpperLeftHighlight
                                    ? Color.Lerp(palette.RivetMetal, palette.RivetHighlight, 0.72f)
                                    : palette.RivetMetal;
                            }
                            else
                            {
                                col = ColDeepRivetRing;
                            }
                        }
                    }

                    // 4. Heraldic burnished gold diamond stud on left & right flanks for Primary Command buttons
                    if (includeSideCrest)
                    {
                        const float studCenterX = 13.0f;
                        float sdx = Mathf.Abs(distToHorizEdge - studCenterX);
                        float sdy = dy;
                        float diamondMetric = (sdx / 4.2f) + (sdy / 5.4f);
                        if (diamondMetric <= 1.25f)
                        {
                            col = diamondMetric <= 0.90f
                                ? Color.Lerp(palette.RimTop, new Color(1.0f, 0.92f, 0.62f, 1.0f), 0.45f)
                                : ColDeepRivetRing;
                        }
                    }

                    pixels[y * width + x] = col;
                }
            }

            return pixels;
        }

        private static Color[] GenerateTintableSubPanel(
            int width,
            int height,
            float cornerNotchPx,
            float outerRimThickness,
            float interiorBottomLum,
            float interiorTopLum,
            float grainStrength,
            float rimLum,
            float grooveLum,
            float innerTrimLum,
            float cornerClaspSize,
            float rivetInset,
            float rivetRadius)
        {
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            const float inset = 0.5f;

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                float dy = Mathf.Abs(py - halfH);
                float distToVertEdge = halfH - inset - dy;
                float tY = py / height;
                float woodFiber = Mathf.Sin(py * 0.55f) * 0.6f + Mathf.Sin(py * 1.45f) * 0.4f;

                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float dx = Mathf.Abs(px - halfW);
                    float distToHorizEdge = halfW - inset - dx;

                    bool inCornerNotch = distToHorizEdge < cornerNotchPx && distToVertEdge < cornerNotchPx;
                    float edgeDist = Mathf.Min(distToHorizEdge, distToVertEdge);
                    if (edgeDist < 0f || inCornerNotch)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    float microNoise = (Hash01(x, y) - 0.5f) * grainStrength;
                    float grain = woodFiber * (grainStrength * 0.65f) + microNoise;
                    float lum = Mathf.Clamp01(Mathf.Lerp(interiorBottomLum, interiorTopLum, tY) + grain);

                    float grooveStart = outerRimThickness + 0.7f;
                    float grooveEnd = grooveStart + 1.3f;
                    float innerLineEnd = grooveEnd + 1.2f;

                    if (edgeDist < 0.7f)
                    {
                        lum = grooveLum * 0.75f;
                    }
                    else if (edgeDist < grooveStart)
                    {
                        bool inCornerClasp = distToHorizEdge < cornerClaspSize && distToVertEdge < cornerClaspSize;
                        lum = inCornerClasp ? Mathf.Min(1.0f, rimLum + 0.08f) : rimLum;
                        if (py < halfH && distToVertEdge < grooveStart)
                        {
                            lum *= 0.86f;
                        }
                    }
                    else if (edgeDist < grooveEnd)
                    {
                        lum = grooveLum;
                    }
                    else if (edgeDist < innerLineEnd)
                    {
                        lum = py > halfH ? innerTrimLum : Mathf.Lerp(lum, innerTrimLum, 0.72f);
                    }

                    if (distToHorizEdge < cornerClaspSize && distToVertEdge < cornerClaspSize)
                    {
                        float rdx = distToHorizEdge - rivetInset;
                        float rdy = distToVertEdge - rivetInset;
                        float rivetDist = Mathf.Sqrt(rdx * rdx + rdy * rdy);
                        if (rivetDist <= rivetRadius + 0.85f)
                        {
                            lum = rivetDist <= rivetRadius
                                ? Mathf.Clamp01(rimLum + (rdx + rdy < 0f ? 0.08f : -0.05f))
                                : grooveLum;
                        }
                    }

                    pixels[y * width + x] = new Color(lum, lum * 0.992f, lum * 0.975f, 1f);
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalHudTimberBar(int width, int height)
        {
            // Full-color dark oak timber HUD beam with burnished antique-bronze rails & end-cap rivets
            var pixels = new Color[width * height];
            Color bodyBot = new Color(0.141f, 0.098f, 0.071f, 1.0f);
            Color bodyTop = new Color(0.196f, 0.137f, 0.094f, 1.0f);
            Color bronzeBright = new Color(0.776f, 0.596f, 0.282f, 1.0f);
            Color bronzeMid = new Color(0.56f, 0.42f, 0.19f, 1.0f);
            Color groove = new Color(0.085f, 0.058f, 0.040f, 1.0f);
            Color rivetHi = new Color(0.76f, 0.68f, 0.54f, 1.0f);

            for (int y = 0; y < height; y++)
            {
                float tY = (y + 0.5f) / height;
                float distTop = (height - 1) - y;
                float distBottom = y;
                float edgeDist = Mathf.Min(distTop, distBottom);
                float timberGrain = Mathf.Sin((y + 0.5f) * 0.65f) * 0.014f;

                for (int x = 0; x < width; x++)
                {
                    float grain = timberGrain + (Hash01(x, y) - 0.5f) * 0.014f;
                    Color baseWood = Color.Lerp(bodyBot, bodyTop, tY);
                    Color col = new Color(
                        Mathf.Clamp01(baseWood.r + grain),
                        Mathf.Clamp01(baseWood.g + grain * 0.9f),
                        Mathf.Clamp01(baseWood.b + grain * 0.8f),
                        1.0f);

                    if (edgeDist <= 1.5f)
                    {
                        col = distTop <= distBottom ? bronzeBright : bronzeMid;
                    }
                    else if (edgeDist <= 2.6f)
                    {
                        col = groove;
                    }
                    else if (edgeDist <= 3.6f)
                    {
                        col = Color.Lerp(col, bronzeMid, 0.65f);
                    }

                    // Place rivets strictly inside non-stretched left & right 14px end-caps
                    bool inEndCap = x < 12 || x >= width - 12;
                    if (inEndCap)
                    {
                        float capX = x < 12 ? 7.5f : (width - 8.5f);
                        float dTop = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(capX, height - 7.5f));
                        float dBot = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(capX, 7.5f));
                        float dMin = Mathf.Min(dTop, dBot);
                        if (dMin <= 2.5f)
                        {
                            col = dMin <= 1.6f ? rivetHi : groove;
                        }
                    }

                    pixels[y * width + x] = col;
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalBannerFrame(int width, int height, float cornerNotchPx, float borderThickness)
        {
            // Hollow medieval banner/iron selection frame with reinforced square corner clasps
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            const float inset = 0.5f;

            for (int y = 0; y < height; y++)
            {
                float dy = Mathf.Abs(y + 0.5f - halfH);
                float distToVertEdge = halfH - inset - dy;

                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - halfW);
                    float distToHorizEdge = halfW - inset - dx;
                    bool inNotch = distToHorizEdge < cornerNotchPx && distToVertEdge < cornerNotchPx;
                    float edgeDist = Mathf.Min(distToHorizEdge, distToVertEdge);

                    if (edgeDist < 0f || inNotch)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    bool isCornerClasp = distToHorizEdge < 10.5f && distToVertEdge < 10.5f;
                    float activeThick = isCornerClasp ? borderThickness + 1.5f : borderThickness;
                    if (edgeDist <= activeThick)
                    {
                        float innerFade = Mathf.Clamp01((activeThick - edgeDist) + 0.65f);
                        float lum = isCornerClasp ? 1.00f : 0.92f;
                        pixels[y * width + x] = new Color(lum, lum * 0.99f, lum * 0.96f, innerFade);
                    }
                    else
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalCrestDivider(int width, int height)
        {
            // Minimalist antique-bronze rule tapering toward ends with center shield-diamond & flanking studs
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float dy = Mathf.Abs(y + 0.5f - halfH);
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - halfW);
                    float nx = dx / halfW;

                    float lineAlpha = dy <= 1.35f
                        ? Mathf.Clamp01((1.35f - dy) * 1.15f) * Mathf.Clamp01(1.0f - Mathf.Pow(nx, 2.0f))
                        : 0f;

                    float crestDist = (dx / 6.5f) + (dy / 4.2f);
                    float crestAlpha = crestDist <= 1.0f
                        ? Mathf.Clamp01((1.0f - crestDist) * 2.4f)
                        : 0f;

                    float studDist = Vector2.Distance(new Vector2(dx, dy), new Vector2(12.0f, 0f));
                    float studAlpha = studDist <= 2.1f
                        ? Mathf.Clamp01((2.1f - studDist) * 1.4f)
                        : 0f;

                    float alpha = Mathf.Clamp01(Mathf.Max(lineAlpha * 0.85f, Mathf.Max(crestAlpha, studAlpha)));
                    pixels[y * width + x] = alpha > 0.008f
                        ? new Color(1.0f, 0.98f, 0.92f, alpha)
                        : Color.clear;
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalChromeTab(int width, int height)
        {
            // Browser-style beveled Chrome tab: chamfered top shoulders, burnished rim, flat open bottom connecting seamlessly downward
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            const float bottomSlantWidth = 7.0f;
            const float rimThickness = 2.6f;

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                float tY = py / height;
                float distFromTop = height - py;
                // Slant inward near the upper shoulders (like Chrome trapezoidal browser tabs)
                float shoulderSlope = tY > 0.25f ? ((tY - 0.25f) / 0.75f) * bottomSlantWidth : 0f;
                float effectiveHalfW = halfW - 1.0f - shoulderSlope;
                float woodFiber = Mathf.Sin(py * 0.55f) * 0.014f;

                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float dx = Mathf.Abs(px - halfW);
                    float distFromSide = effectiveHalfW - dx;

                    if (distFromSide < 0f || distFromTop < 0.4f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    // Bottom edge intentionally stays open (no bottom stroke) so active tab merges cleanly into panel below
                    float rimDist = Mathf.Min(distFromSide, distFromTop);
                    float microNoise = (Hash01(x, y) - 0.5f) * 0.015f;
                    float baseLum = Mathf.Clamp01(Mathf.Lerp(0.76f, 0.90f, tY) + woodFiber + microNoise);

                    if (rimDist < 0.9f)
                    {
                        // Outer wrought-iron contour line
                        pixels[y * width + x] = new Color(0.16f, 0.12f, 0.09f, 1.0f);
                    }
                    else if (rimDist < 0.9f + rimThickness)
                    {
                        // Warm bevel rim (bright highlight on top crown)
                        float bevelLum = distFromTop < distFromSide ? 1.0f : 0.88f;
                        pixels[y * width + x] = new Color(bevelLum, bevelLum * 0.97f, bevelLum * 0.90f, 1.0f);
                    }
                    else
                    {
                        pixels[y * width + x] = new Color(baseLum, baseLum * 0.985f, baseLum * 0.955f, 1.0f);
                    }
                }
            }

            return pixels;
        }

        private static float Hash01(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
            }
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }
    }
}
