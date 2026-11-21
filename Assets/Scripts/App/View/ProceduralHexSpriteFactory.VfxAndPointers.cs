using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    internal sealed partial class ProceduralHexSpriteFactory
    {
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
