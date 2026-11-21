using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    internal sealed partial class ProceduralHexSpriteFactory
    {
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
    }
}
