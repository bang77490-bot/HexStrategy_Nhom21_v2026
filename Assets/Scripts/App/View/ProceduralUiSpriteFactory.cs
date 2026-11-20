using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexStrategy.App.View
{
    public enum UiSpriteKind
    {
        HexPatternTile = 0,
        BackdropVignette = 1,
        PanelCard = 2,
        SubPanel = 3,
        HudBar = 4,
        ButtonStandard = 5,
        ButtonPrimary = 6,
        SelectionFrame = 7,
        DividerLine = 8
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
    /// Generates minimalist 2D Medieval Warfare UI sprites with proper 9-slice borders
    /// (Sprite.Create with Vector4 border): dark oak & parchment war-table backdrops,
    /// wrought-iron / antique-bronze framed panels with subtle corner rivets, timber/metal
    /// command buttons, heraldic primary plaques, and medieval banner selection frames.
    /// Pure presentation helper in HexStrategy.App — contains zero gameplay rules.
    /// </summary>
    public sealed class ProceduralUiSpriteFactory : IDisposable
    {
        private readonly Dictionary<UiSpriteKind, Sprite> _cache = new Dictionary<UiSpriteKind, Sprite>();
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        public static UiSpriteSpec GetSpec(UiSpriteKind kind)
        {
            switch (kind)
            {
                case UiSpriteKind.HexPatternTile:
                    return new UiSpriteSpec(kind, 96, 84, Vector4.zero, TextureWrapMode.Repeat, 100f, "ui_medieval_map_pattern.png");
                case UiSpriteKind.BackdropVignette:
                    return new UiSpriteSpec(kind, 128, 128, Vector4.zero, TextureWrapMode.Clamp, 100f, "ui_medieval_backdrop.png");
                case UiSpriteKind.PanelCard:
                    return new UiSpriteSpec(kind, 128, 128, new Vector4(26f, 26f, 26f, 26f), TextureWrapMode.Clamp, 100f, "ui_medieval_panel_card.png");
                case UiSpriteKind.SubPanel:
                    return new UiSpriteSpec(kind, 96, 96, new Vector4(16f, 16f, 16f, 16f), TextureWrapMode.Clamp, 100f, "ui_medieval_sub_panel.png");
                case UiSpriteKind.HudBar:
                    return new UiSpriteSpec(kind, 64, 64, new Vector4(12f, 12f, 12f, 12f), TextureWrapMode.Clamp, 100f, "ui_medieval_hud_bar.png");
                case UiSpriteKind.ButtonStandard:
                    return new UiSpriteSpec(kind, 96, 64, new Vector4(18f, 14f, 18f, 14f), TextureWrapMode.Clamp, 100f, "ui_medieval_button_standard.png");
                case UiSpriteKind.ButtonPrimary:
                    return new UiSpriteSpec(kind, 96, 64, new Vector4(22f, 14f, 22f, 14f), TextureWrapMode.Clamp, 100f, "ui_medieval_button_primary.png");
                case UiSpriteKind.SelectionFrame:
                    return new UiSpriteSpec(kind, 64, 64, new Vector4(14f, 14f, 14f, 14f), TextureWrapMode.Clamp, 100f, "ui_medieval_selection_frame.png");
                case UiSpriteKind.DividerLine:
                    return new UiSpriteSpec(kind, 96, 12, new Vector4(24f, 0f, 24f, 0f), TextureWrapMode.Clamp, 100f, "ui_medieval_divider_line.png");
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
        /// Pure deterministic pixel generator for minimalist Medieval Warfare UI sprites.
        /// Used by runtime Sprite.Create, Editor PNG asset baking, and EditMode unit tests.
        /// </summary>
        public static Color[] GeneratePixels(UiSpriteKind kind)
        {
            UiSpriteSpec spec = GetSpec(kind);
            switch (kind)
            {
                case UiSpriteKind.HexPatternTile:
                    return GenerateParchmentHexMapPattern(spec.Width, spec.Height);
                case UiSpriteKind.BackdropVignette:
                    return GenerateWarTableBackdrop(spec.Width, spec.Height);
                case UiSpriteKind.PanelCard:
                    return GenerateMedievalFramedPanel(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 3.0f,
                        outerRimThickness: 2.6f,
                        interiorBottomLum: 0.38f,
                        interiorTopLum: 0.44f,
                        grainStrength: 0.024f,
                        rimLum: 0.88f,
                        grooveLum: 0.20f,
                        innerTrimLum: 0.66f,
                        cornerClaspSize: 16.0f,
                        rivetInset: 10.5f,
                        rivetRadius: 2.3f,
                        includeSideCrest: false);
                case UiSpriteKind.SubPanel:
                    return GenerateMedievalFramedPanel(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 2.0f,
                        outerRimThickness: 1.8f,
                        interiorBottomLum: 0.42f,
                        interiorTopLum: 0.47f,
                        grainStrength: 0.016f,
                        rimLum: 0.80f,
                        grooveLum: 0.23f,
                        innerTrimLum: 0.56f,
                        cornerClaspSize: 9.0f,
                        rivetInset: 6.5f,
                        rivetRadius: 1.4f,
                        includeSideCrest: false);
                case UiSpriteKind.HudBar:
                    return GenerateMedievalHudTimberBar(spec.Width, spec.Height);
                case UiSpriteKind.ButtonStandard:
                    return GenerateMedievalFramedPanel(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 2.5f,
                        outerRimThickness: 2.0f,
                        interiorBottomLum: 0.60f,
                        interiorTopLum: 0.70f,
                        grainStrength: 0.020f,
                        rimLum: 0.94f,
                        grooveLum: 0.34f,
                        innerTrimLum: 0.78f,
                        cornerClaspSize: 8.5f,
                        rivetInset: 7.5f,
                        rivetRadius: 1.7f,
                        includeSideCrest: false);
                case UiSpriteKind.ButtonPrimary:
                    return GenerateMedievalFramedPanel(
                        spec.Width,
                        spec.Height,
                        cornerNotchPx: 3.0f,
                        outerRimThickness: 2.6f,
                        interiorBottomLum: 0.62f,
                        interiorTopLum: 0.74f,
                        grainStrength: 0.022f,
                        rimLum: 1.00f,
                        grooveLum: 0.30f,
                        innerTrimLum: 0.88f,
                        cornerClaspSize: 11.5f,
                        rivetInset: 8.5f,
                        rivetRadius: 2.0f,
                        includeSideCrest: true);
                case UiSpriteKind.SelectionFrame:
                    return GenerateMedievalBannerFrame(spec.Width, spec.Height, cornerNotchPx: 2.5f, borderThickness: 3.0f);
                case UiSpriteKind.DividerLine:
                    return GenerateMedievalCrestDivider(spec.Width, spec.Height);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported UiSpriteKind.");
            }
        }

        private static Color[] GenerateParchmentHexMapPattern(int width, int height)
        {
            // Subtle cartographic hex grid inked onto aged parchment/wood war-table
            var pixels = new Color[width * height];
            float cellW = width * 0.5f;
            float cellH = height * 0.5f;
            float rx = cellW * 0.5f;
            float ry = cellH * 0.6667f;

            Vector2[] centers =
            {
                new Vector2(0f, 0f),
                new Vector2(cellW, 0f),
                new Vector2(width, 0f),
                new Vector2(cellW * 0.5f, cellH),
                new Vector2(cellW * 1.5f, cellH),
                new Vector2(-cellW * 0.5f, cellH),
                new Vector2(0f, height),
                new Vector2(cellW, height),
                new Vector2(width, height)
            };

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float minEdgeDist = float.MaxValue;
                    float minVertexDist = float.MaxValue;

                    for (int c = 0; c < centers.Length; c++)
                    {
                        float dx = Mathf.Abs(px - centers[c].x) / rx;
                        float dy = Mathf.Abs(py - centers[c].y) / ry;
                        float hexMetric = Mathf.Max(dx, dy + 0.5f * dx);
                        float edgeDist = Mathf.Abs(1.0f - hexMetric) * rx;
                        if (edgeDist < minEdgeDist)
                        {
                            minEdgeDist = edgeDist;
                        }

                        float vTop = Vector2.Distance(new Vector2(px, py), new Vector2(centers[c].x, centers[c].y + ry));
                        float vBot = Vector2.Distance(new Vector2(px, py), new Vector2(centers[c].x, centers[c].y - ry));
                        float vShoulder = Vector2.Distance(
                            new Vector2(Mathf.Abs(px - centers[c].x), Mathf.Abs(py - centers[c].y)),
                            new Vector2(rx, ry * 0.5f));
                        float vMin = Mathf.Min(vTop, Mathf.Min(vBot, vShoulder));
                        if (vMin < minVertexDist)
                        {
                            minVertexDist = vMin;
                        }
                    }

                    // Faint hand-inked cartographic hex map lines + subtle brass map-pin dots on clean transparent interior
                    float inkJitter = 0.85f + 0.15f * Hash01(x, y);
                    float lineAlpha = Mathf.Clamp01(1.0f - (minEdgeDist / 1.35f)) * 0.54f * inkJitter;
                    float pinAlpha = Mathf.Clamp01(1.0f - (minVertexDist / 1.90f)) * 0.38f;
                    float alpha = Mathf.Clamp01(Mathf.Max(lineAlpha, pinAlpha));

                    pixels[y * width + x] = alpha > 0.008f
                        ? new Color(0.98f, 0.94f, 0.86f, alpha)
                        : Color.clear;
                }
            }

            return pixels;
        }

        private static Color[] GenerateWarTableBackdrop(int width, int height)
        {
            // Warm torchlit oak/parchment war-table vignette with subtle tactile grain
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f - halfH) / halfH;
                float plankTone = Mathf.Sin((y + 0.5f) * 0.32f) * 0.018f;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / halfW;
                    float radial = Mathf.Sqrt(nx * nx * 0.82f + ny * ny);
                    float vignette = Mathf.Lerp(1.00f, 0.50f, Mathf.Clamp01(radial * 0.90f));
                    float paperGrain = (Hash01(x, y) - 0.5f) * 0.035f;
                    float warmShift = Mathf.Clamp01(vignette + plankTone + paperGrain);
                    pixels[y * width + x] = new Color(
                        warmShift,
                        warmShift * 0.985f,
                        warmShift * 0.955f,
                        1f);
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalFramedPanel(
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
            float rivetRadius,
            bool includeSideCrest)
        {
            var pixels = new Color[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float inset = 1.0f;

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

                    // Stepped medieval iron-corner silhouette (tiny 2-3px corner notch, NOT futuristic bevel)
                    bool inCornerNotch = distToHorizEdge < cornerNotchPx && distToVertEdge < cornerNotchPx;
                    float edgeDist = Mathf.Min(distToHorizEdge, distToVertEdge);
                    if (edgeDist < 0f || inCornerNotch)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    // Matte dark oak / forged metal interior with gentle organic grain
                    float microNoise = (Hash01(x, y) - 0.5f) * grainStrength;
                    float grain = woodFiber * (grainStrength * 0.65f) + microNoise;
                    float lum = Mathf.Clamp01(Mathf.Lerp(interiorBottomLum, interiorTopLum, tY) + grain);

                    // Subtle recessed dark groove just inside the outer wrought-iron rim
                    float grooveStart = outerRimThickness;
                    float grooveEnd = outerRimThickness + 1.4f;
                    float innerLineEnd = grooveEnd + 1.2f;

                    if (edgeDist >= grooveStart && edgeDist < grooveEnd)
                    {
                        lum = grooveLum;
                    }
                    else if (edgeDist >= grooveEnd && edgeDist < innerLineEnd)
                    {
                        // Inner antique-brass pinstripe (slightly brighter at top edge for natural overhead lantern light)
                        lum = py > halfH ? innerTrimLum : Mathf.Lerp(lum, innerTrimLum, 0.72f);
                    }

                    // Crisp forged wrought-iron / bronze outer rim
                    if (edgeDist < outerRimThickness)
                    {
                        bool inCornerClasp = distToHorizEdge < cornerClaspSize && distToVertEdge < cornerClaspSize;
                        lum = inCornerClasp ? Mathf.Min(1.0f, rimLum + 0.08f) : rimLum;
                        if (py < halfH && distToVertEdge < outerRimThickness)
                        {
                            lum *= 0.88f; // Natural bottom rim grounding shadow
                        }
                    }

                    // Reinforced corner iron plate L-clasp + forged round rivet dot
                    if (distToHorizEdge < cornerClaspSize && distToVertEdge < cornerClaspSize)
                    {
                        bool onClaspRim =
                            (distToHorizEdge < outerRimThickness + 1.5f && distToVertEdge < cornerClaspSize) ||
                            (distToVertEdge < outerRimThickness + 1.5f && distToHorizEdge < cornerClaspSize);
                        if (onClaspRim && edgeDist >= outerRimThickness)
                        {
                            lum = Mathf.Lerp(lum, innerTrimLum, 0.55f);
                        }

                        float rdx = distToHorizEdge - rivetInset;
                        float rdy = distToVertEdge - rivetInset;
                        float rivetDist = Mathf.Sqrt(rdx * rdx + rdy * rdy);
                        if (rivetDist <= rivetRadius + 0.85f)
                        {
                            if (rivetDist <= rivetRadius)
                            {
                                // Top-left highlight on the forged rivet stud
                                float studLight = (py > halfH ? 0.06f : -0.02f) + (rdx + rdy < 0f ? 0.08f : -0.06f);
                                lum = Mathf.Clamp01(rimLum + studLight);
                            }
                            else
                            {
                                lum = grooveLum; // Dark forged ring around rivet
                            }
                        }
                    }

                    // Minimalist heraldic diamond/spearhead stud on left & right flanks for Primary Command buttons
                    if (includeSideCrest)
                    {
                        float studCenterX = 11.5f;
                        float sdx = Mathf.Abs(distToHorizEdge - studCenterX);
                        float sdy = dy;
                        float diamondMetric = (sdx / 4.2f) + (sdy / 5.4f);
                        if (diamondMetric <= 1.25f)
                        {
                            if (diamondMetric <= 0.92f)
                            {
                                lum = 1.00f;
                            }
                            else
                            {
                                lum = grooveLum;
                            }
                        }
                    }

                    // Very subtle warm bias so tinted wood/iron feels organic rather than sterile gray
                    pixels[y * width + x] = new Color(
                        lum,
                        lum * 0.992f,
                        lum * 0.975f,
                        1f);
                }
            }

            return pixels;
        }

        private static Color[] GenerateMedievalHudTimberBar(int width, int height)
        {
            // Dark oak & wrought-iron HUD beam with crisp bronze molding and subtle rivet ticks
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float tY = (y + 0.5f) / height;
                float distTop = (height - 1) - y;
                float distBottom = y;
                float edgeDist = Mathf.Min(distTop, distBottom);
                float timberGrain = Mathf.Sin((y + 0.5f) * 0.65f) * 0.015f;

                for (int x = 0; x < width; x++)
                {
                    float lum = Mathf.Lerp(0.39f, 0.47f, tY) + timberGrain + (Hash01(x, y) - 0.5f) * 0.014f;

                    if (edgeDist <= 1.5f)
                    {
                        lum = 0.90f; // Forged bronze top/bottom molding
                    }
                    else if (edgeDist <= 2.6f)
                    {
                        lum = 0.22f; // Recessed shadow groove
                    }
                    else if (edgeDist <= 3.6f)
                    {
                        lum = 0.62f; // Subtle inner pinstripe
                    }

                    // Small iron rivets spaced cleanly along the molding rail
                    float rx = (x % 32) - 16f;
                    float ryTop = distTop - 5.5f;
                    float ryBot = distBottom - 5.5f;
                    float rDist = Mathf.Min(Mathf.Sqrt(rx * rx + ryTop * ryTop), Mathf.Sqrt(rx * rx + ryBot * ryBot));
                    if (rDist <= 1.5f)
                    {
                        lum = 0.84f;
                    }

                    lum = Mathf.Clamp01(lum);
                    pixels[y * width + x] = new Color(lum, lum * 0.99f, lum * 0.97f, 1f);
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
            float inset = 0.5f;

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
