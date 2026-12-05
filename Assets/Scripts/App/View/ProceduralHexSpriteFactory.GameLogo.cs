using System;
using UnityEngine;

namespace HexStrategy.App.View
{
    public sealed partial class ProceduralHexSpriteFactory
    {
        public Sprite GetGameLogoSprite()
        {
            if (_gameLogoSprite == null)
            {
                Texture2D tex = CreateTexture(256, 256);
                tex.SetPixels(GenerateGameLogoPixels(256));
                tex.Apply();
                _gameLogoSprite = RegisterSprite(tex, pixelsPerUnit: 128f);
            }

            return _gameLogoSprite;
        }

        public Sprite GetDefenseStructureSprite()
        {
            if (_defenseStructureSprite == null)
            {
                Texture2D tex = CreateTexture(192, 192);
                tex.SetPixels(GenerateDefenseStructurePixels(192));
                tex.Apply();
                _defenseStructureSprite = RegisterSprite(tex, pixelsPerUnit: 192f);
            }

            return _defenseStructureSprite;
        }

        public Sprite GetReadyStarSprite()
        {
            if (_readyStarSprite == null)
            {
                Texture2D tex = CreateTexture(64, 64);
                tex.SetPixels(GenerateReadyStarPixels(64));
                tex.Apply();
                _readyStarSprite = RegisterSprite(tex, pixelsPerUnit: 64f);
            }

            return _readyStarSprite;
        }

        /// <summary>
        /// Deterministic 2D procedural generator for the IronHex: Tactical Siege medieval warrior crest logo:
        /// forged iron hexagonal backing with burnished gold bevel & rivets, twin crossed steel broadswords,
        /// war-crimson heater shield core, and a golden castle-battlement emblem.
        /// </summary>
        public static Color[] GenerateGameLogoPixels(int size = 256)
        {
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            Color colOutline = new Color(0.08f, 0.055f, 0.04f, 1.0f);
            Color colGoldHi = new Color(0.98f, 0.85f, 0.44f, 1.0f);
            Color colGoldMid = new Color(0.80f, 0.62f, 0.25f, 1.0f);
            Color colBronzeDark = new Color(0.46f, 0.32f, 0.12f, 1.0f);
            Color colIronTop = new Color(0.26f, 0.23f, 0.21f, 1.0f);
            Color colIronBot = new Color(0.14f, 0.12f, 0.11f, 1.0f);
            Color colSteelHi = new Color(0.92f, 0.94f, 0.96f, 1.0f);
            Color colSteelShade = new Color(0.56f, 0.60f, 0.65f, 1.0f);
            Color colCrimsonTop = new Color(0.62f, 0.16f, 0.14f, 1.0f);
            Color colCrimsonBot = new Color(0.36f, 0.09f, 0.09f, 1.0f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    Color c = Color.clear;

                    // 1. Hexagonal medieval iron medallion frame
                    float hexMetric = PointyHexMetric(nx / 0.82f, ny / 0.88f);
                    if (hexMetric <= 1.04f)
                    {
                        if (hexMetric > 0.99f)
                        {
                            c = colOutline;
                        }
                        else if (hexMetric > 0.91f)
                        {
                            c = ny > 0.10f ? colGoldHi : (ny > -0.35f ? colGoldMid : colBronzeDark);
                        }
                        else if (hexMetric > 0.875f)
                        {
                            c = colOutline;
                        }
                        else
                        {
                            float radial = Mathf.Clamp01(1.0f - Mathf.Sqrt(nx * nx + ny * ny) * 0.65f);
                            c = Color.Lerp(colIronBot, colIronTop, radial * 0.7f + (ny + 1f) * 0.15f);
                        }
                    }

                    // 2. Twin crossed broadswords behind the central heater shield (45 deg diagonals)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float rx = (nx * s + ny) * 0.70710678f;
                        float ry = (-nx * s + ny) * 0.70710678f;

                        // Pommel orb & grip
                        if (Vector2.Distance(new Vector2(rx, ry), new Vector2(0f, -0.82f)) <= 0.075f)
                        {
                            c = colGoldHi;
                        }
                        else if (Mathf.Abs(rx) <= 0.032f && ry >= -0.78f && ry <= -0.54f)
                        {
                            c = colBronzeDark;
                        }
                        // Crossguard
                        else if (Mathf.Abs(ry + 0.53f) <= 0.036f && Mathf.Abs(rx) <= 0.17f)
                        {
                            c = Mathf.Abs(ry + 0.53f) <= 0.015f ? colGoldHi : colGoldMid;
                        }
                        // Tapered double-edged blade extending past hex shoulders to tip
                        else if (ry >= -0.50f && ry <= 0.88f)
                        {
                            float bladeWidth = ry < 0.70f ? 0.056f : Mathf.Max(0f, (0.88f - ry) / 0.18f * 0.056f);
                            if (Mathf.Abs(rx) <= bladeWidth + 0.016f)
                            {
                                if (Mathf.Abs(rx) > bladeWidth)
                                {
                                    c = colOutline;
                                }
                                else
                                {
                                    c = rx < 0f ? colSteelHi : colSteelShade;
                                }
                            }
                        }
                    }

                    // 3. Re-assert outer hex gold frame corners cleanly so blades weave nicely through center
                    if (hexMetric >= 0.905f && hexMetric <= 1.00f && Mathf.Abs(ny) > 0.62f)
                    {
                        c = hexMetric > 0.97f ? colOutline : (ny > 0f ? colGoldHi : colBronzeDark);
                    }

                    // 4. Center war-crimson heater shield with golden castle-battlement emblem
                    float sx = nx / 0.54f;
                    float sy = (ny - 0.02f) / 0.64f;
                    float shieldDist = EvaluateLogoHeaterShieldSdf(sx, sy);
                    if (shieldDist <= 0.12f)
                    {
                        if (shieldDist > 0.04f)
                        {
                            c = colOutline;
                        }
                        else if (shieldDist > -0.10f)
                        {
                            c = sy > 0.15f ? colGoldHi : colGoldMid;
                        }
                        else
                        {
                            Color shieldField = Color.Lerp(colCrimsonBot, colCrimsonTop, Mathf.Clamp01((sy + 0.9f) * 0.55f));
                            // Subtle vertical heraldic bisection shadow
                            if (sx > 0f)
                            {
                                shieldField *= 0.86f;
                                shieldField.a = 1f;
                            }

                            // Golden Fortress Tower & 3 Crenellations emblem inside shield
                            bool inKeepBody = Mathf.Abs(sx) <= 0.42f && sy >= -0.40f && sy <= 0.16f;
                            bool inLeftTurret = sx >= -0.48f && sx <= -0.22f && sy >= 0.14f && sy <= 0.44f;
                            bool inCenterTurret = Mathf.Abs(sx) <= 0.15f && sy >= 0.14f && sy <= 0.50f;
                            bool inRightTurret = sx >= 0.22f && sx <= 0.48f && sy >= 0.14f && sy <= 0.44f;
                            bool isArchGate = Mathf.Abs(sx) <= 0.14f && sy >= -0.40f && sy <= -0.06f &&
                                (sy <= -0.18f || (sx * sx + (sy + 0.18f) * (sy + 0.18f)) <= 0.020f);

                            if ((inKeepBody || inLeftTurret || inCenterTurret || inRightTurret) && !isArchGate)
                            {
                                shieldField = sy > 0.18f ? colGoldHi : colGoldMid;
                            }

                            // Crisp forge border around emblem
                            c = shieldField;
                        }
                    }

                    // 5. Six corner rivets on hex bevel
                    for (int h = 0; h < 6; h++)
                    {
                        float ang = (30f + h * 60f) * Mathf.Deg2Rad;
                        Vector2 rivetPos = new Vector2(Mathf.Cos(ang) * 0.72f, Mathf.Sin(ang) * 0.78f);
                        float dRivet = Vector2.Distance(new Vector2(nx, ny), rivetPos);
                        if (dRivet <= 0.048f)
                        {
                            c = dRivet <= 0.028f ? colSteelHi : colOutline;
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }

            return pixels;
        }

        /// <summary>
        /// Deterministic 192x192 procedural Medieval Citadel Keep / Fortress Gate sprite for Defense levels.
        /// Features battlements, twin watchtowers, arched iron portcullis gate, and player heraldic banners.
        /// </summary>
        public static Color[] GenerateDefenseStructurePixels(int size = 192)
        {
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            Color colOutline = new Color(0.08f, 0.06f, 0.05f, 1.0f);
            Color colStoneLight = new Color(0.80f, 0.76f, 0.70f, 1.0f);
            Color colStoneMid = new Color(0.57f, 0.53f, 0.49f, 1.0f);
            Color colStoneDark = new Color(0.35f, 0.32f, 0.30f, 1.0f);
            Color colAzureBanner = new Color(0.14f, 0.48f, 0.94f, 1.0f);
            Color colGold = new Color(0.97f, 0.80f, 0.28f, 1.0f);
            Color colWoodGate = new Color(0.36f, 0.21f, 0.10f, 1.0f);
            Color colIronBar = new Color(0.16f, 0.17f, 0.21f, 1.0f);
            Color colTorchOuter = new Color(1.00f, 0.48f, 0.10f, 1.0f);
            Color colTorchCore = new Color(1.00f, 0.92f, 0.48f, 1.0f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    Color c = Color.clear;

                    // Soft stone base shadow ellipse (keeps corner pixel 0 transparent)
                    float shadowDist = (nx * nx) / 0.66f + ((ny + 0.68f) * (ny + 0.68f)) / 0.052f;
                    if (shadowDist <= 1.0f)
                    {
                        c = new Color(0.06f, 0.05f, 0.04f, 0.48f * (1f - shadowDist));
                    }

                    // Main central keep wall & crenellated parapet
                    bool inMainWall = Mathf.Abs(nx) <= 0.56f && ny >= -0.66f && ny <= 0.20f;
                    bool inMainMerlon = ny > 0.20f && ny <= 0.34f &&
                        (Mathf.Abs(nx) <= 0.12f || (Mathf.Abs(nx) >= 0.24f && Mathf.Abs(nx) <= 0.42f));

                    // Twin flanking watchtowers
                    bool inTowerCol = Mathf.Abs(nx) >= 0.40f && Mathf.Abs(nx) <= 0.72f && ny >= -0.68f && ny <= 0.48f;
                    bool inTowerMerlon = ny > 0.48f && ny <= 0.60f &&
                        ((Mathf.Abs(nx) >= 0.40f && Mathf.Abs(nx) <= 0.49f) ||
                         (Mathf.Abs(nx) >= 0.53f && Mathf.Abs(nx) <= 0.60f) ||
                         (Mathf.Abs(nx) >= 0.64f && Mathf.Abs(nx) <= 0.72f));

                    // Center high keep spire & roof
                    bool inUpperSpire = Mathf.Abs(nx) <= 0.26f && ny > 0.34f && ny <= 0.58f;
                    bool inRoofTriangle = ny > 0.58f && ny <= 0.84f && Mathf.Abs(nx) <= (0.84f - ny) * 1.15f;

                    // Twin azure/gold heraldic flags atop towers & royal keep spire
                    bool onPole = ((Mathf.Abs(nx + 0.56f) <= 0.018f || Mathf.Abs(nx - 0.56f) <= 0.018f) &&
                                   ny >= 0.56f && ny <= 0.89f) ||
                                  (Mathf.Abs(nx) <= 0.019f && ny >= 0.82f && ny <= 0.97f);
                    bool onLeftPennant = nx >= -0.55f && nx <= -0.29f && ny >= 0.70f && ny <= 0.87f &&
                        ny <= 0.87f - (nx + 0.55f) * 0.24f && ny >= 0.70f + (nx + 0.55f) * 0.24f;
                    bool onRightPennant = nx >= 0.57f && nx <= 0.82f && ny >= 0.70f && ny <= 0.87f &&
                        ny <= 0.87f - (nx - 0.57f) * 0.24f && ny >= 0.70f + (nx - 0.57f) * 0.24f;
                    bool onCrownPennant = nx >= 0.015f && nx <= 0.24f && ny >= 0.84f && ny <= 0.96f &&
                        ny <= 0.96f - (nx - 0.015f) * 0.22f && ny >= 0.84f + (nx - 0.015f) * 0.22f;

                    if (inRoofTriangle)
                    {
                        float roofSide = nx < 0f ? 1.0f : 0.74f;
                        c = new Color(0.18f * roofSide, 0.38f * roofSide, 0.68f * roofSide, 1.0f);
                        if (Mathf.Abs(nx) > (0.84f - ny) * 1.15f - 0.032f || ny < 0.61f)
                        {
                            c = colGold;
                        }
                    }
                    else if (inMainWall || inMainMerlon || inTowerCol || inTowerMerlon || inUpperSpire)
                    {
                        // Running-bond ashlar masonry block texture
                        int row = Mathf.FloorToInt((ny + 1.0f) * 7.5f);
                        int col = Mathf.FloorToInt((nx + 1.0f + (row % 2) * 0.11f) * 4.5f);
                        float fy = ((ny + 1.0f) * 7.5f) % 1f;
                        float fx = ((nx + 1.0f + (row % 2) * 0.11f) * 4.5f) % 1f;
                        bool mortar = fy < 0.09f || fx < 0.07f;

                        Color stoneBase = nx < -0.15f
                            ? colStoneLight
                            : (nx > 0.38f ? colStoneDark : colStoneMid);
                        if (mortar)
                        {
                            stoneBase *= 0.74f;
                            stoneBase.a = 1f;
                        }
                        else if (((col * 13 + row * 29) & 3) == 0)
                        {
                            stoneBase *= 0.93f;
                            stoneBase.a = 1f;
                        }

                        // Crisp outer wrought-iron edge along exterior masonry silhouettes
                        bool outerSilhouette =
                            (inTowerCol && (Mathf.Abs(nx) > 0.695f || ny < -0.655f)) ||
                            (inMainWall && ny < -0.635f);
                        c = outerSilhouette ? colOutline : stoneBase;

                        // Bronze/gold parapet trim belt
                        if (Mathf.Abs(ny - 0.18f) <= 0.025f && Mathf.Abs(nx) <= 0.56f)
                        {
                            c = colGold;
                        }

                        // Arched main castle gate + iron portcullis lattice
                        float gateWidth = ny < -0.22f
                            ? 0.24f
                            : (ny <= 0.02f ? Mathf.Sqrt(Mathf.Max(0f, 0.24f * 0.24f - (ny + 0.22f) * (ny + 0.22f))) : -1f);
                        if (gateWidth > 0f && Mathf.Abs(nx) <= gateWidth + 0.045f && ny >= -0.66f)
                        {
                            if (Mathf.Abs(nx) > gateWidth)
                            {
                                c = colOutline;
                            }
                            else
                            {
                                bool isPortcullisBar =
                                    Mathf.Abs(nx + 0.12f) <= 0.016f ||
                                    Mathf.Abs(nx) <= 0.016f ||
                                    Mathf.Abs(nx - 0.12f) <= 0.016f ||
                                    Mathf.Abs(ny + 0.44f) <= 0.018f ||
                                    Mathf.Abs(ny + 0.24f) <= 0.018f;
                                c = isPortcullisBar ? colIronBar : colWoodGate;
                            }
                        }

                        // Twin glowing fortress torch sconces flanking the castle gate
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float tx = s * 0.32f;
                            if (Mathf.Abs(nx - tx) <= 0.018f && ny >= -0.32f && ny <= -0.18f)
                            {
                                c = colIronBar;
                            }
                            else
                            {
                                float flameDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(tx, -0.14f));
                                if (flameDist <= 0.055f)
                                {
                                    c = flameDist <= 0.026f ? colTorchCore : colTorchOuter;
                                }
                            }
                        }

                        // Arrow slit embrasures on left & right watchtowers
                        if ((Mathf.Abs(nx + 0.56f) <= 0.024f || Mathf.Abs(nx - 0.56f) <= 0.024f) &&
                            ny >= -0.05f && ny <= 0.26f)
                        {
                            c = colOutline;
                        }
                    }

                    if (onPole)
                    {
                        c = colGold;
                    }
                    else if (onLeftPennant || onRightPennant || onCrownPennant)
                    {
                        bool goldEdge = ny < 0.725f || ny > 0.855f;
                        c = goldEdge ? colGold : colAzureBanner;
                    }

                    pixels[y * size + x] = c;
                }
            }

            return pixels;
        }

        public static Color[] GenerateReadyStarPixels(int size = 64)
        {
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            Color colCore = new Color(1.0f, 0.96f, 0.72f, 1.0f);
            Color colRim = new Color(0.98f, 0.72f, 0.14f, 1.0f);
            Color colOutline = new Color(0.18f, 0.10f, 0.02f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ax = Mathf.Abs(nx);
                    float ay = Mathf.Abs(ny);
                    // Crisp 4-point spark star + inner glow disc
                    float starMetric = Mathf.Pow(ax, 0.65f) + Mathf.Pow(ay, 0.65f);
                    float discMetric = Mathf.Sqrt(nx * nx + ny * ny);
                    float d = Mathf.Min(starMetric * 0.78f, discMetric * 1.45f);

                    if (d <= 0.94f)
                    {
                        if (d > 0.80f)
                        {
                            pixels[y * size + x] = colOutline;
                        }
                        else if (d > 0.45f)
                        {
                            pixels[y * size + x] = colRim;
                        }
                        else
                        {
                            pixels[y * size + x] = colCore;
                        }
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            return pixels;
        }

        private static float EvaluateLogoHeaterShieldSdf(float sx, float sy)
        {
            if (sy > 0.84f)
            {
                float overY = sy - 0.84f;
                float overX = Mathf.Max(0f, Mathf.Abs(sx) - 0.82f);
                return Mathf.Sqrt(overX * overX + overY * overY);
            }

            if (sy < -0.94f)
            {
                return -0.94f - sy + Mathf.Abs(sx);
            }

            float t = Mathf.Clamp01((0.84f - sy) / 1.78f);
            float halfSpan = t < 0.34f
                ? 0.82f
                : Mathf.Max(0.02f, 0.82f * (1.0f - Mathf.Pow((t - 0.34f) / 0.66f, 1.42f)));
            return Mathf.Abs(sx) - halfSpan;
        }
    }
}
