using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    public sealed partial class ProceduralHexSpriteFactory
    {
        private const int NormalWarriorTexSize = 128;
        private const int BossWarriorTexSize = 160;

        public Sprite GetWarriorSprite(UnitClass unitClass, Faction faction)
        {
            var key = (unitClass, faction);
            if (!_warriorSprites.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                Color[] pixels = GenerateWarriorPixels(unitClass, faction, out int width, out int height);
                Texture2D tex = CreateTexture(width, height);
                tex.SetPixels(pixels);
                tex.Apply();
                sprite = RegisterSprite(tex, pixelsPerUnit: height, pivot: new Vector2(0.5f, 0f));
                _warriorSprites[key] = sprite;
            }

            return sprite;
        }

        /// <summary>
        /// Deterministic procedural pixel-vector generator for grounded medieval warrior silhouettes.
        /// Uses 1:1 isotropic coordinates (cx in [-0.5, +0.5], cy in [0, 1]) with boots resting
        /// right on the bottom baseline so a (0.5, 0.0) pivot anchors feet firmly to the hex ground.
        /// </summary>
        public static Color[] GenerateWarriorPixels(
            UnitClass unitClass,
            Faction faction,
            out int width,
            out int height)
        {
            int size = unitClass == UnitClass.Boss ? BossWarriorTexSize : NormalWarriorTexSize;
            width = size;
            height = size;

            var canvas = new PixelCanvas(size, size);
            WarriorPalette pal = CreateWarriorPalette(unitClass, faction);

            switch (unitClass)
            {
                case UnitClass.Sword:
                    DrawSwordKnight(canvas, pal);
                    break;
                case UnitClass.Axe:
                    DrawAxeWarrior(canvas, pal);
                    break;
                case UnitClass.Lance:
                    DrawLancePikeman(canvas, pal);
                    break;
                case UnitClass.Archer:
                    DrawArcherRanger(canvas, pal);
                    break;
                case UnitClass.Shield:
                    DrawShieldBastion(canvas, pal);
                    break;
                case UnitClass.Boss:
                    DrawBossWarlord(canvas, pal);
                    break;
                default:
                    DrawSwordKnight(canvas, pal);
                    break;
            }

            canvas.ApplyOutlinePass(pal.Outline, radiusPx: size >= BossWarriorTexSize ? 2.15f : 1.75f);
            return canvas.ToArray();
        }

        private readonly struct WarriorPalette
        {
            public readonly Color Outline;
            public readonly Color ClothLight;
            public readonly Color ClothMid;
            public readonly Color ClothDark;
            public readonly Color MetalLight;
            public readonly Color MetalMid;
            public readonly Color MetalDark;
            public readonly Color TrimLight;
            public readonly Color TrimDark;
            public readonly Color LeatherLight;
            public readonly Color LeatherDark;
            public readonly Color Skin;
            public readonly Color FurLight;
            public readonly Color FurDark;
            public readonly Color AccentGlow;

            public WarriorPalette(
                Color outline,
                Color clothLight,
                Color clothMid,
                Color clothDark,
                Color metalLight,
                Color metalMid,
                Color metalDark,
                Color trimLight,
                Color trimDark,
                Color leatherLight,
                Color leatherDark,
                Color skin,
                Color furLight,
                Color furDark,
                Color accentGlow)
            {
                Outline = outline;
                ClothLight = clothLight;
                ClothMid = clothMid;
                ClothDark = clothDark;
                MetalLight = metalLight;
                MetalMid = metalMid;
                MetalDark = metalDark;
                TrimLight = trimLight;
                TrimDark = trimDark;
                LeatherLight = leatherLight;
                LeatherDark = leatherDark;
                Skin = skin;
                FurLight = furLight;
                FurDark = furDark;
                AccentGlow = accentGlow;
            }
        }

        private static WarriorPalette CreateWarriorPalette(UnitClass unitClass, Faction faction)
        {
            Color outline = new Color(0.08f, 0.06f, 0.05f, 1.0f);
            Color skin = new Color(0.91f, 0.75f, 0.60f, 1.0f);

            if (unitClass == UnitClass.Boss)
            {
                return new WarriorPalette(
                    outline: outline,
                    clothLight: new Color(0.92f, 0.16f, 0.24f, 1.0f),
                    clothMid: new Color(0.64f, 0.06f, 0.13f, 1.0f),
                    clothDark: new Color(0.32f, 0.03f, 0.07f, 1.0f),
                    metalLight: new Color(0.56f, 0.53f, 0.62f, 1.0f),
                    metalMid: new Color(0.30f, 0.27f, 0.35f, 1.0f),
                    metalDark: new Color(0.14f, 0.12f, 0.18f, 1.0f),
                    trimLight: new Color(1.00f, 0.87f, 0.36f, 1.0f),
                    trimDark: new Color(0.76f, 0.52f, 0.14f, 1.0f),
                    leatherLight: new Color(0.36f, 0.20f, 0.14f, 1.0f),
                    leatherDark: new Color(0.20f, 0.10f, 0.08f, 1.0f),
                    skin: skin,
                    furLight: new Color(0.42f, 0.32f, 0.28f, 1.0f),
                    furDark: new Color(0.22f, 0.16f, 0.14f, 1.0f),
                    accentGlow: new Color(1.00f, 0.24f, 0.14f, 1.0f));
            }

            if (faction == Faction.Player)
            {
                // Royal Blue heraldry + polished silver-steel + burnished gold trim
                return new WarriorPalette(
                    outline: outline,
                    clothLight: new Color(0.34f, 0.66f, 1.00f, 1.0f),
                    clothMid: new Color(0.12f, 0.39f, 0.88f, 1.0f),
                    clothDark: new Color(0.06f, 0.19f, 0.52f, 1.0f),
                    metalLight: new Color(0.92f, 0.95f, 0.98f, 1.0f),
                    metalMid: new Color(0.62f, 0.69f, 0.78f, 1.0f),
                    metalDark: new Color(0.33f, 0.39f, 0.48f, 1.0f),
                    trimLight: new Color(1.00f, 0.89f, 0.44f, 1.0f),
                    trimDark: new Color(0.80f, 0.58f, 0.16f, 1.0f),
                    leatherLight: new Color(0.58f, 0.38f, 0.20f, 1.0f),
                    leatherDark: new Color(0.34f, 0.20f, 0.10f, 1.0f),
                    skin: skin,
                    furLight: new Color(0.68f, 0.58f, 0.46f, 1.0f),
                    furDark: new Color(0.44f, 0.35f, 0.26f, 1.0f),
                    accentGlow: new Color(0.45f, 0.92f, 1.00f, 1.0f));
            }

            // Enemy War Banner Red + weathered dark iron + antique bronze trim
            return new WarriorPalette(
                outline: outline,
                clothLight: new Color(1.00f, 0.36f, 0.30f, 1.0f),
                clothMid: new Color(0.82f, 0.14f, 0.16f, 1.0f),
                clothDark: new Color(0.44f, 0.06f, 0.08f, 1.0f),
                metalLight: new Color(0.80f, 0.77f, 0.75f, 1.0f),
                metalMid: new Color(0.49f, 0.46f, 0.45f, 1.0f),
                metalDark: new Color(0.26f, 0.23f, 0.23f, 1.0f),
                trimLight: new Color(0.94f, 0.73f, 0.34f, 1.0f),
                trimDark: new Color(0.64f, 0.42f, 0.14f, 1.0f),
                leatherLight: new Color(0.48f, 0.29f, 0.18f, 1.0f),
                leatherDark: new Color(0.28f, 0.16f, 0.10f, 1.0f),
                skin: skin,
                furLight: new Color(0.56f, 0.44f, 0.35f, 1.0f),
                furDark: new Color(0.32f, 0.24f, 0.18f, 1.0f),
                accentGlow: new Color(1.00f, 0.52f, 0.18f, 1.0f));
        }

        private static void DrawSwordKnight(PixelCanvas c, WarriorPalette p)
        {
            // Flowing royal/war cape behind back
            c.FillQuad(
                new Vector2(-0.10f, 0.57f),
                new Vector2(0.04f, 0.55f),
                new Vector2(-0.11f, 0.12f),
                new Vector2(-0.34f, 0.15f),
                p.ClothDark, p.ClothMid);

            // Grounded armored greaves & boots (soles anchored at cy = 0.032)
            DrawBootsAndGreaves(c, -0.10f, 0.09f, 0.048f, p.MetalMid, p.MetalDark, p.LeatherDark);

            // Surcoat skirt & steel cuirass
            c.FillQuad(
                new Vector2(-0.13f, 0.32f),
                new Vector2(0.13f, 0.32f),
                new Vector2(0.16f, 0.16f),
                new Vector2(-0.16f, 0.16f),
                p.ClothMid, p.ClothDark);
            c.FillRoundedBox(new Vector2(0.00f, 0.44f), new Vector2(0.14f, 0.13f), 0.04f, p.MetalLight, p.MetalMid);
            // Faction tabard chest stripe + gold belt
            c.FillRoundedBox(new Vector2(0.02f, 0.43f), new Vector2(0.065f, 0.12f), 0.015f, p.ClothLight, p.ClothMid);
            c.FillRoundedBox(new Vector2(0.00f, 0.31f), new Vector2(0.145f, 0.024f), 0.008f, p.LeatherLight, p.LeatherDark);
            c.FillRoundedBox(new Vector2(0.03f, 0.31f), new Vector2(0.032f, 0.030f), 0.008f, p.TrimLight, p.TrimDark);

            // Right arm raising upright gleaming broadsword
            c.FillCapsule(new Vector2(0.12f, 0.51f), new Vector2(0.28f, 0.42f), 0.042f, p.MetalMid, p.MetalDark);
            c.FillCircle(new Vector2(0.29f, 0.41f), 0.040f, p.MetalLight, p.MetalMid);

            // Upright steel broadsword (pommel + grip + golden crossguard + tapered double-edged blade)
            c.FillCapsule(new Vector2(0.29f, 0.28f), new Vector2(0.29f, 0.41f), 0.019f, p.LeatherLight, p.LeatherDark);
            c.FillCircle(new Vector2(0.29f, 0.25f), 0.030f, p.TrimLight, p.TrimDark);
            c.FillRoundedBox(new Vector2(0.29f, 0.43f), new Vector2(0.095f, 0.022f), 0.010f, p.TrimLight, p.TrimDark);
            c.FillQuad(
                new Vector2(0.256f, 0.45f),
                new Vector2(0.324f, 0.45f),
                new Vector2(0.318f, 0.82f),
                new Vector2(0.262f, 0.82f),
                p.MetalLight, p.MetalMid);
            c.FillTriangle(
                new Vector2(0.262f, 0.81f),
                new Vector2(0.318f, 0.81f),
                new Vector2(0.290f, 0.925f),
                p.MetalLight, p.MetalMid);
            c.DrawLine(new Vector2(0.29f, 0.47f), new Vector2(0.29f, 0.85f), 0.010f, p.MetalDark);

            // Knightly visored great-helm + lush fluttering helmet plume
            c.FillQuad(
                new Vector2(-0.04f, 0.80f),
                new Vector2(-0.18f, 0.85f),
                new Vector2(-0.34f, 0.71f),
                new Vector2(-0.16f, 0.68f),
                p.ClothLight, p.ClothMid);
            c.FillEllipse(new Vector2(0.00f, 0.69f), new Vector2(0.115f, 0.125f), p.MetalLight, p.MetalDark);
            c.FillRoundedBox(new Vector2(0.04f, 0.675f), new Vector2(0.082f, 0.020f), 0.006f, p.Outline, p.Outline);
            c.FillRoundedBox(new Vector2(0.00f, 0.805f), new Vector2(0.040f, 0.026f), 0.010f, p.TrimLight, p.TrimDark);

            // Pauldrons + compact heraldic heater shield on left arm
            c.FillEllipse(new Vector2(-0.14f, 0.54f), new Vector2(0.075f, 0.062f), p.MetalLight, p.MetalMid);
            c.FillEllipse(new Vector2(0.13f, 0.54f), new Vector2(0.068f, 0.056f), p.MetalLight, p.MetalMid);
            DrawCompactHeaterShield(c, new Vector2(-0.17f, 0.38f), 0.105f, 0.145f, p);
        }

        private static void DrawAxeWarrior(PixelCanvas c, WarriorPalette p)
        {
            // Swirling battle cloak behind shoulders
            c.FillQuad(
                new Vector2(-0.14f, 0.56f),
                new Vector2(0.04f, 0.54f),
                new Vector2(-0.09f, 0.13f),
                new Vector2(-0.35f, 0.16f),
                p.ClothDark, p.ClothMid);

            // Wide planted heavy boots
            DrawBootsAndGreaves(c, -0.12f, 0.11f, 0.054f, p.MetalDark, p.LeatherDark, p.LeatherDark);

            // Broad warrior torso + war-kilt + diagonal faction sash
            c.FillQuad(
                new Vector2(-0.15f, 0.32f),
                new Vector2(0.15f, 0.32f),
                new Vector2(0.19f, 0.16f),
                new Vector2(-0.19f, 0.16f),
                p.ClothMid, p.ClothDark);
            c.FillRoundedBox(new Vector2(0.00f, 0.45f), new Vector2(0.165f, 0.135f), 0.045f, p.MetalMid, p.MetalDark);
            c.FillQuad(
                new Vector2(-0.14f, 0.55f),
                new Vector2(-0.06f, 0.57f),
                new Vector2(0.12f, 0.32f),
                new Vector2(0.04f, 0.30f),
                p.ClothLight, p.ClothMid);
            c.FillRoundedBox(new Vector2(0.00f, 0.305f), new Vector2(0.165f, 0.028f), 0.008f, p.LeatherLight, p.LeatherDark);
            c.FillCircle(new Vector2(0.02f, 0.305f), 0.030f, p.TrimLight, p.TrimDark);

            // Thick fur collar + broad spiked iron pauldrons
            c.FillEllipse(new Vector2(0.00f, 0.585f), new Vector2(0.17f, 0.048f), p.FurLight, p.FurDark);
            c.FillEllipse(new Vector2(-0.17f, 0.54f), new Vector2(0.085f, 0.068f), p.MetalLight, p.MetalDark);
            c.FillEllipse(new Vector2(0.16f, 0.535f), new Vector2(0.080f, 0.064f), p.MetalLight, p.MetalDark);

            // Horned iron warrior helmet (unmistakable twin curved horns)
            c.FillTriangle(
                new Vector2(-0.08f, 0.72f),
                new Vector2(-0.12f, 0.78f),
                new Vector2(-0.23f, 0.88f),
                p.TrimLight, p.MetalMid);
            c.FillTriangle(
                new Vector2(0.07f, 0.72f),
                new Vector2(0.11f, 0.78f),
                new Vector2(0.21f, 0.88f),
                p.TrimLight, p.MetalMid);
            c.FillEllipse(new Vector2(-0.01f, 0.69f), new Vector2(0.112f, 0.118f), p.MetalMid, p.MetalDark);
            c.FillRoundedBox(new Vector2(0.025f, 0.64f), new Vector2(0.065f, 0.036f), 0.008f, p.Skin, p.LeatherLight);
            c.FillRoundedBox(new Vector2(0.028f, 0.685f), new Vector2(0.022f, 0.048f), 0.006f, p.MetalLight, p.MetalDark);

            // Muscular arms gripping massive double-headed crescent battle axe
            c.FillCapsule(new Vector2(0.14f, 0.47f), new Vector2(0.24f, 0.41f), 0.042f, p.Skin, p.LeatherLight);
            c.FillCapsule(new Vector2(-0.12f, 0.42f), new Vector2(0.14f, 0.36f), 0.040f, p.MetalDark, p.LeatherDark);
            Vector2 haftBot = new Vector2(0.12f, 0.14f);
            Vector2 haftTop = new Vector2(0.30f, 0.88f);
            c.FillCapsule(haftBot, haftTop, 0.020f, p.LeatherLight, p.LeatherDark);
            c.FillCircle(haftBot, 0.030f, p.TrimLight, p.TrimDark);

            // Symmetrical twin curved crescent axe blades centered at (0.26, 0.70)
            c.FillDoubleAxeHead(
                socketCenter: new Vector2(0.26f, 0.70f),
                haftDir: (haftTop - haftBot).normalized,
                bladeSpan: 0.185f,
                bladeHalfHeight: 0.165f,
                metalLight: p.MetalLight,
                metalMid: p.MetalMid,
                trimLight: p.TrimLight,
                trimDark: p.TrimDark);
        }

        private static void DrawLancePikeman(PixelCanvas c, WarriorPalette p)
        {
            // Cloak behind left
            c.FillQuad(
                new Vector2(-0.10f, 0.56f),
                new Vector2(0.03f, 0.54f),
                new Vector2(-0.09f, 0.13f),
                new Vector2(-0.31f, 0.16f),
                p.ClothDark, p.ClothMid);

            DrawBootsAndGreaves(c, -0.09f, 0.10f, 0.046f, p.MetalMid, p.MetalDark, p.LeatherDark);

            // Armored torso + faction surcoat
            c.FillQuad(
                new Vector2(-0.12f, 0.33f),
                new Vector2(0.12f, 0.33f),
                new Vector2(0.15f, 0.16f),
                new Vector2(-0.15f, 0.16f),
                p.ClothMid, p.ClothDark);
            c.FillRoundedBox(new Vector2(0.00f, 0.45f), new Vector2(0.132f, 0.128f), 0.04f, p.MetalLight, p.MetalMid);
            c.FillRoundedBox(new Vector2(0.015f, 0.43f), new Vector2(0.060f, 0.115f), 0.015f, p.ClothLight, p.ClothMid);
            c.FillRoundedBox(new Vector2(0.00f, 0.315f), new Vector2(0.138f, 0.024f), 0.008f, p.TrimLight, p.TrimDark);

            // Tall conical spangenhelm with pointed spire + golden brow band + nasal guard
            c.FillEllipse(new Vector2(0.00f, 0.665f), new Vector2(0.102f, 0.105f), p.MetalMid, p.MetalDark);
            c.FillTriangle(
                new Vector2(-0.105f, 0.70f),
                new Vector2(0.105f, 0.70f),
                new Vector2(0.00f, 0.895f),
                p.MetalLight, p.MetalMid);
            c.FillRoundedBox(new Vector2(0.00f, 0.705f), new Vector2(0.106f, 0.018f), 0.006f, p.TrimLight, p.TrimDark);
            c.FillRoundedBox(new Vector2(0.032f, 0.64f), new Vector2(0.052f, 0.034f), 0.008f, p.Skin, p.LeatherLight);
            c.FillRoundedBox(new Vector2(0.038f, 0.668f), new Vector2(0.016f, 0.044f), 0.005f, p.MetalLight, p.MetalDark);

            // Pauldrons
            c.FillEllipse(new Vector2(-0.135f, 0.54f), new Vector2(0.068f, 0.056f), p.MetalLight, p.MetalMid);
            c.FillEllipse(new Vector2(0.125f, 0.54f), new Vector2(0.064f, 0.052f), p.MetalLight, p.MetalMid);

            // Long diagonal medieval war lance spanning lower-left to upper-right tip
            Vector2 shaftStart = new Vector2(-0.36f, 0.14f);
            Vector2 tipBase = new Vector2(0.28f, 0.72f);
            Vector2 tipPoint = new Vector2(0.44f, 0.90f);

            // Fluttering faction war pennant beneath spearhead
            c.FillTriangle(
                new Vector2(0.25f, 0.69f),
                new Vector2(0.12f, 0.57f),
                new Vector2(0.06f, 0.74f),
                p.ClothLight, p.ClothMid);
            c.FillTriangle(
                new Vector2(0.20f, 0.64f),
                new Vector2(0.10f, 0.63f),
                new Vector2(0.04f, 0.70f),
                p.TrimLight, p.TrimDark);

            // Wooden lance shaft + golden vamplate cone guard
            c.FillCapsule(shaftStart, tipBase, 0.016f, p.LeatherLight, p.LeatherDark);
            c.FillEllipse(new Vector2(0.02f, 0.48f), new Vector2(0.046f, 0.038f), p.TrimLight, p.TrimDark);

            // Tapered diamond steel spearhead
            Vector2 dir = (tipPoint - tipBase).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            c.FillQuad(
                tipBase - perp * 0.048f,
                tipBase + perp * 0.048f,
                tipPoint,
                tipBase + dir * 0.032f,
                p.MetalLight, p.MetalMid);
            c.DrawLine(tipBase, tipPoint, 0.008f, p.MetalDark);

            // Gauntlets gripping lance shaft
            c.FillCircle(new Vector2(-0.11f, 0.36f), 0.038f, p.MetalLight, p.MetalDark);
            c.FillCircle(new Vector2(0.10f, 0.55f), 0.038f, p.MetalLight, p.MetalDark);
        }

        private static void DrawArcherRanger(PixelCanvas c, WarriorPalette p)
        {
            // Quiver packed with feathered arrows behind left shoulder
            c.FillCapsule(new Vector2(-0.22f, 0.72f), new Vector2(-0.07f, 0.44f), 0.048f, p.LeatherLight, p.LeatherDark);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 tail = new Vector2(-0.26f + i * 0.032f, 0.79f - i * 0.022f);
                c.FillCapsule(new Vector2(-0.18f, 0.65f), tail, 0.010f, p.LeatherLight, p.LeatherDark);
                c.FillEllipse(tail, new Vector2(0.028f, 0.018f), p.MetalLight, p.TrimLight);
            }

            // Flowing ranger cloak behind back
            c.FillQuad(
                new Vector2(-0.13f, 0.59f),
                new Vector2(0.04f, 0.57f),
                new Vector2(-0.07f, 0.13f),
                new Vector2(-0.34f, 0.17f),
                p.ClothMid, p.ClothDark);

            // Agile leather boots & greaves
            DrawBootsAndGreaves(c, -0.09f, 0.09f, 0.042f, p.LeatherLight, p.LeatherDark, p.LeatherDark);

            // Ranger tunic, shoulder mantle & leather belt
            c.FillQuad(
                new Vector2(-0.11f, 0.33f),
                new Vector2(0.11f, 0.33f),
                new Vector2(0.14f, 0.16f),
                new Vector2(-0.14f, 0.16f),
                p.ClothMid, p.ClothDark);
            c.FillRoundedBox(new Vector2(0.00f, 0.45f), new Vector2(0.120f, 0.125f), 0.04f, p.LeatherLight, p.LeatherDark);
            c.FillRoundedBox(new Vector2(0.01f, 0.45f), new Vector2(0.095f, 0.118f), 0.025f, p.ClothLight, p.ClothMid);
            c.FillEllipse(new Vector2(-0.04f, 0.56f), new Vector2(0.145f, 0.052f), p.ClothLight, p.ClothDark);
            c.FillRoundedBox(new Vector2(0.00f, 0.315f), new Vector2(0.125f, 0.022f), 0.007f, p.TrimLight, p.TrimDark);

            // Peaked medieval ranger hood & warm shaded face
            c.FillEllipse(new Vector2(0.00f, 0.68f), new Vector2(0.112f, 0.115f), p.ClothMid, p.ClothDark);
            c.FillTriangle(
                new Vector2(-0.06f, 0.77f),
                new Vector2(0.08f, 0.74f),
                new Vector2(-0.23f, 0.83f),
                p.ClothLight, p.ClothDark);
            c.FillEllipse(new Vector2(0.045f, 0.665f), new Vector2(0.068f, 0.078f), p.Skin, p.LeatherLight);
            c.FillEllipse(new Vector2(0.050f, 0.730f), new Vector2(0.085f, 0.042f), p.ClothLight, p.ClothMid);

            // Draw-arm & bow-arm
            c.FillCapsule(new Vector2(-0.09f, 0.52f), new Vector2(0.05f, 0.50f), 0.036f, p.ClothLight, p.ClothDark);
            c.FillCapsule(new Vector2(0.08f, 0.52f), new Vector2(0.30f, 0.50f), 0.034f, p.LeatherLight, p.LeatherDark);

            // Tall curved wooden recurve longbow out front (+cx)
            Vector2 topTip = new Vector2(0.18f, 0.87f);
            Vector2 bowBelly = new Vector2(0.34f, 0.50f);
            Vector2 botTip = new Vector2(0.18f, 0.15f);
            DrawCurvedBowLimb(c, topTip, bowBelly, botTip, 0.022f, p.LeatherLight, p.LeatherDark);
            c.FillRoundedBox(bowBelly, new Vector2(0.028f, 0.052f), 0.010f, p.TrimLight, p.TrimDark);

            // Taut drawn bowstring
            Vector2 nockPoint = new Vector2(0.06f, 0.50f);
            c.DrawLine(topTip, nockPoint, 0.009f, p.MetalLight);
            c.DrawLine(botTip, nockPoint, 0.009f, p.MetalLight);

            // Nocked arrow with steel broadhead aimed cleanly forward
            c.DrawLine(nockPoint, new Vector2(0.39f, 0.50f), 0.012f, p.TrimLight);
            c.FillTriangle(
                new Vector2(0.36f, 0.55f),
                new Vector2(0.36f, 0.45f),
                new Vector2(0.45f, 0.50f),
                p.MetalLight, p.MetalMid);
        }

        private static void DrawShieldBastion(PixelCanvas c, WarriorPalette p)
        {
            // Short side blade peeking behind left shoulder
            c.FillQuad(
                new Vector2(-0.18f, 0.57f),
                new Vector2(-0.13f, 0.59f),
                new Vector2(-0.30f, 0.82f),
                new Vector2(-0.32f, 0.74f),
                p.MetalLight, p.MetalMid);

            // Heavy cloak behind
            c.FillQuad(
                new Vector2(-0.16f, 0.56f),
                new Vector2(-0.02f, 0.54f),
                new Vector2(-0.13f, 0.11f),
                new Vector2(-0.33f, 0.15f),
                p.ClothDark, p.ClothMid);

            // Heavy iron greaves & boots
            DrawBootsAndGreaves(c, -0.14f, 0.07f, 0.052f, p.MetalMid, p.MetalDark, p.MetalDark);

            // Bulky armored torso & large left pauldron
            c.FillRoundedBox(new Vector2(-0.05f, 0.46f), new Vector2(0.145f, 0.145f), 0.04f, p.MetalLight, p.MetalMid);
            c.FillEllipse(new Vector2(-0.17f, 0.55f), new Vector2(0.088f, 0.072f), p.MetalLight, p.MetalMid);

            // Flat-top bastion great-helm with golden cross visor
            c.FillRoundedBox(new Vector2(-0.04f, 0.71f), new Vector2(0.105f, 0.118f), 0.038f, p.MetalLight, p.MetalDark);
            c.FillRoundedBox(new Vector2(-0.01f, 0.725f), new Vector2(0.100f, 0.020f), 0.006f, p.TrimLight, p.TrimDark);
            c.FillRoundedBox(new Vector2(-0.005f, 0.695f), new Vector2(0.020f, 0.095f), 0.006f, p.TrimLight, p.TrimDark);
            c.FillRoundedBox(new Vector2(0.005f, 0.70f), new Vector2(0.072f, 0.016f), 0.005f, p.Outline, p.Outline);

            // Towering front Tower Shield covering torso & thighs
            Vector2 shieldCenter = new Vector2(0.15f, 0.40f);
            c.FillRoundedBox(shieldCenter, new Vector2(0.175f, 0.285f), 0.055f, p.MetalLight, p.MetalDark);
            c.FillRoundedBox(shieldCenter, new Vector2(0.140f, 0.240f), 0.038f, p.ClothLight, p.ClothDark);
            // Bold golden heraldic cross & center steel boss
            c.FillRoundedBox(shieldCenter, new Vector2(0.034f, 0.220f), 0.008f, p.TrimLight, p.TrimDark);
            c.FillRoundedBox(new Vector2(shieldCenter.x, shieldCenter.y + 0.035f), new Vector2(0.130f, 0.042f), 0.008f, p.TrimLight, p.TrimDark);
            c.FillCircle(new Vector2(shieldCenter.x, shieldCenter.y + 0.035f), 0.044f, p.MetalLight, p.MetalDark);
        }

        private static void DrawBossWarlord(PixelCanvas c, WarriorPalette p)
        {
            // Wide sweeping imperial crimson war cloak
            c.FillQuad(
                new Vector2(-0.22f, 0.61f),
                new Vector2(0.14f, 0.60f),
                new Vector2(0.22f, 0.11f),
                new Vector2(-0.39f, 0.13f),
                p.ClothMid, p.ClothDark);

            // Towering heavy obsidian-plate legs & sabatons
            DrawBootsAndGreaves(c, -0.13f, 0.11f, 0.060f, p.MetalMid, p.MetalDark, p.MetalDark);

            // Armored war tassets & gilded dark breastplate
            c.FillQuad(
                new Vector2(-0.17f, 0.34f),
                new Vector2(0.17f, 0.34f),
                new Vector2(0.22f, 0.15f),
                new Vector2(-0.22f, 0.15f),
                p.ClothMid, p.ClothDark);
            c.FillRoundedBox(new Vector2(0.00f, 0.47f), new Vector2(0.185f, 0.150f), 0.048f, p.MetalLight, p.MetalDark);
            // Glowing crimson chest core & golden girdle
            c.FillCircle(new Vector2(0.01f, 0.48f), 0.048f, p.AccentGlow, p.ClothDark);
            c.FillRoundedBox(new Vector2(0.00f, 0.32f), new Vector2(0.185f, 0.034f), 0.010f, p.TrimLight, p.TrimDark);

            // Massive spiked gilded pauldrons
            c.FillTriangle(new Vector2(-0.25f, 0.59f), new Vector2(-0.14f, 0.61f), new Vector2(-0.35f, 0.74f), p.TrimLight, p.MetalMid);
            c.FillTriangle(new Vector2(0.14f, 0.60f), new Vector2(0.24f, 0.58f), new Vector2(0.30f, 0.72f), p.TrimLight, p.MetalMid);
            c.FillEllipse(new Vector2(-0.19f, 0.57f), new Vector2(0.105f, 0.082f), p.MetalLight, p.MetalDark);
            c.FillEllipse(new Vector2(0.17f, 0.56f), new Vector2(0.098f, 0.078f), p.MetalLight, p.MetalDark);
            c.FillEllipse(new Vector2(-0.19f, 0.54f), new Vector2(0.088f, 0.018f), p.TrimLight, p.TrimDark);

            // Horned dread warlord helm + 3-spired gold siege crown + glowing crimson eye slits
            c.FillTriangle(new Vector2(-0.08f, 0.75f), new Vector2(-0.13f, 0.80f), new Vector2(-0.25f, 0.90f), p.TrimLight, p.TrimDark);
            c.FillTriangle(new Vector2(0.08f, 0.75f), new Vector2(0.13f, 0.80f), new Vector2(0.23f, 0.89f), p.TrimLight, p.TrimDark);
            c.FillEllipse(new Vector2(0.00f, 0.70f), new Vector2(0.118f, 0.120f), p.MetalLight, p.MetalDark);

            // 3-spired gold crown
            c.FillRoundedBox(new Vector2(0.00f, 0.79f), new Vector2(0.105f, 0.026f), 0.008f, p.TrimLight, p.TrimDark);
            c.FillTriangle(new Vector2(-0.042f, 0.81f), new Vector2(0.042f, 0.81f), new Vector2(0.00f, 0.93f), p.TrimLight, p.TrimDark);
            c.FillTriangle(new Vector2(-0.098f, 0.81f), new Vector2(-0.036f, 0.81f), new Vector2(-0.082f, 0.89f), p.TrimLight, p.TrimDark);
            c.FillTriangle(new Vector2(0.036f, 0.81f), new Vector2(0.098f, 0.81f), new Vector2(0.082f, 0.89f), p.TrimLight, p.TrimDark);

            // Visor slit + twin glowing red eyes
            c.FillRoundedBox(new Vector2(0.02f, 0.685f), new Vector2(0.082f, 0.024f), 0.006f, p.Outline, p.Outline);
            c.FillCircle(new Vector2(-0.01f, 0.685f), 0.017f, p.AccentGlow, p.AccentGlow);
            c.FillCircle(new Vector2(0.055f, 0.685f), 0.017f, p.AccentGlow, p.AccentGlow);

            // Colossal gilded obsidian war-greatsword on right flank
            c.FillCapsule(new Vector2(0.16f, 0.49f), new Vector2(0.30f, 0.40f), 0.044f, p.MetalMid, p.MetalDark);
            c.FillCapsule(new Vector2(0.31f, 0.22f), new Vector2(0.31f, 0.39f), 0.022f, p.ClothMid, p.ClothDark);
            c.FillCircle(new Vector2(0.31f, 0.19f), 0.036f, p.TrimLight, p.TrimDark);
            c.FillRoundedBox(new Vector2(0.31f, 0.40f), new Vector2(0.125f, 0.026f), 0.010f, p.TrimLight, p.TrimDark);
            c.FillQuad(
                new Vector2(0.264f, 0.42f),
                new Vector2(0.356f, 0.42f),
                new Vector2(0.344f, 0.81f),
                new Vector2(0.276f, 0.81f),
                p.MetalLight, p.MetalDark);
            c.FillTriangle(
                new Vector2(0.276f, 0.80f),
                new Vector2(0.344f, 0.80f),
                new Vector2(0.310f, 0.93f),
                p.MetalLight, p.MetalMid);
            c.DrawLine(new Vector2(0.31f, 0.44f), new Vector2(0.31f, 0.86f), 0.013f, p.AccentGlow);
        }

        private static void DrawBootsAndGreaves(
            PixelCanvas c,
            float leftX,
            float rightX,
            float radius,
            Color greaveLight,
            Color greaveDark,
            Color bootDark)
        {
            // Left leg & boot resting cleanly on cy = 0.032..0.09
            c.FillCapsule(new Vector2(leftX, 0.20f), new Vector2(leftX - 0.01f, 0.07f), radius, greaveLight, greaveDark);
            c.FillRoundedBox(new Vector2(leftX - 0.005f, 0.056f), new Vector2(radius * 1.24f, 0.028f), 0.014f, greaveDark, bootDark);

            // Right leg & forward-planted boot resting cleanly on cy = 0.032..0.09
            c.FillCapsule(new Vector2(rightX, 0.20f), new Vector2(rightX + 0.01f, 0.07f), radius, greaveLight, greaveDark);
            c.FillRoundedBox(new Vector2(rightX + 0.022f, 0.056f), new Vector2(radius * 1.32f, 0.028f), 0.014f, greaveDark, bootDark);
        }

        private static void DrawCompactHeaterShield(
            PixelCanvas c,
            Vector2 center,
            float halfW,
            float halfH,
            WarriorPalette p)
        {
            c.FillRoundedBox(center, new Vector2(halfW, halfH), 0.042f, p.MetalLight, p.MetalDark);
            c.FillRoundedBox(center, new Vector2(halfW * 0.74f, halfH * 0.74f), 0.028f, p.ClothLight, p.ClothDark);
            c.FillCircle(center, halfW * 0.28f, p.TrimLight, p.TrimDark);
        }

        private static void DrawCurvedBowLimb(
            PixelCanvas c,
            Vector2 top,
            Vector2 belly,
            Vector2 bottom,
            float radius,
            Color lit,
            Color shade)
        {
            const int segments = 14;
            Vector2 prev = top;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                float u = 1f - t;
                Vector2 pt = (u * u) * top + (2f * u * t) * belly + (t * t) * bottom;
                c.FillCapsule(prev, pt, radius, lit, shade);
                prev = pt;
            }
        }

        private sealed class PixelCanvas
        {
            private readonly int _width;
            private readonly int _height;
            private readonly Color[] _pixels;

            public PixelCanvas(int width, int height)
            {
                _width = width;
                _height = height;
                _pixels = new Color[width * height];
            }

            public Color[] ToArray()
            {
                return _pixels;
            }

            private int ToMinPxX(float minCx) => Mathf.Max(2, Mathf.FloorToInt((minCx + 0.5f) * _width) - 1);
            private int ToMaxPxX(float maxCx) => Mathf.Min(_width - 3, Mathf.CeilToInt((maxCx + 0.5f) * _width) + 1);
            private int ToMinPxY(float minCy) => Mathf.Max(2, Mathf.FloorToInt(minCy * _height) - 1);
            private int ToMaxPxY(float maxCy) => Mathf.Min(_height - 3, Mathf.CeilToInt(maxCy * _height) + 1);

            public void FillCircle(Vector2 center, float radius, Color lit, Color shade)
            {
                FillEllipse(center, new Vector2(radius, radius), lit, shade);
            }

            public void FillEllipse(Vector2 center, Vector2 radii, Color lit, Color shade)
            {
                float rx = Mathf.Max(0.004f, radii.x);
                float ry = Mathf.Max(0.004f, radii.y);
                int minX = ToMinPxX(center.x - rx);
                int maxX = ToMaxPxX(center.x + rx);
                int minY = ToMinPxY(center.y - ry);
                int maxY = ToMaxPxY(center.y + ry);

                for (int y = minY; y <= maxY; y++)
                {
                    float cy = (y + 0.5f) / _height;
                    for (int x = minX; x <= maxX; x++)
                    {
                        float cx = (x + 0.5f) / _width - 0.5f;
                        float dx = (cx - center.x) / rx;
                        float dy = (cy - center.y) / ry;
                        if (dx * dx + dy * dy <= 1.0f)
                        {
                            float lightT = Mathf.Clamp01(0.55f + (-dx * 0.28f + dy * 0.34f));
                            Plot(x, y, Color.Lerp(shade, lit, lightT));
                        }
                    }
                }
            }

            public void FillRoundedBox(Vector2 center, Vector2 halfSize, float radius, Color lit, Color shade)
            {
                float r = Mathf.Clamp(radius, 0.001f, Mathf.Min(halfSize.x, halfSize.y));
                int minX = ToMinPxX(center.x - halfSize.x);
                int maxX = ToMaxPxX(center.x + halfSize.x);
                int minY = ToMinPxY(center.y - halfSize.y);
                int maxY = ToMaxPxY(center.y + halfSize.y);

                for (int y = minY; y <= maxY; y++)
                {
                    float cy = (y + 0.5f) / _height;
                    for (int x = minX; x <= maxX; x++)
                    {
                        float cx = (x + 0.5f) / _width - 0.5f;
                        float d = SdRoundedBox(new Vector2(cx - center.x, cy - center.y), halfSize, r);
                        if (d <= 0f)
                        {
                            float lx = (cx - center.x) / Mathf.Max(0.005f, halfSize.x);
                            float ly = (cy - center.y) / Mathf.Max(0.005f, halfSize.y);
                            float lightT = Mathf.Clamp01(0.55f + (-lx * 0.28f + ly * 0.32f));
                            Plot(x, y, Color.Lerp(shade, lit, lightT));
                        }
                    }
                }
            }

            public void FillCapsule(Vector2 a, Vector2 b, float radius, Color lit, Color shade)
            {
                float r = Mathf.Max(0.003f, radius);
                int minX = ToMinPxX(Mathf.Min(a.x, b.x) - r);
                int maxX = ToMaxPxX(Mathf.Max(a.x, b.x) + r);
                int minY = ToMinPxY(Mathf.Min(a.y, b.y) - r);
                int maxY = ToMaxPxY(Mathf.Max(a.y, b.y) + r);

                for (int y = minY; y <= maxY; y++)
                {
                    float cy = (y + 0.5f) / _height;
                    for (int x = minX; x <= maxX; x++)
                    {
                        float cx = (x + 0.5f) / _width - 0.5f;
                        float d = SdSegment(new Vector2(cx, cy), a, b);
                        if (d <= r)
                        {
                            float lightT = Mathf.Clamp01(0.55f + (1f - d / r) * 0.35f);
                            Plot(x, y, Color.Lerp(shade, lit, lightT));
                        }
                    }
                }
            }

            public void DrawLine(Vector2 a, Vector2 b, float halfThickness, Color color)
            {
                FillCapsule(a, b, halfThickness, color, color);
            }

            public void FillTriangle(Vector2 a, Vector2 b, Vector2 c, Color lit, Color shade)
            {
                float minCx = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float maxCx = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float minCy = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float maxCy = Mathf.Max(a.y, Mathf.Max(b.y, c.y));

                int minX = ToMinPxX(minCx);
                int maxX = ToMaxPxX(maxCx);
                int minY = ToMinPxY(minCy);
                int maxY = ToMaxPxY(maxCy);

                float spanY = Mathf.Max(0.01f, maxCy - minCy);
                float spanX = Mathf.Max(0.01f, maxCx - minCx);

                for (int y = minY; y <= maxY; y++)
                {
                    float cy = (y + 0.5f) / _height;
                    for (int x = minX; x <= maxX; x++)
                    {
                        float cx = (x + 0.5f) / _width - 0.5f;
                        if (PointInTriangle(new Vector2(cx, cy), a, b, c))
                        {
                            float t = Mathf.Clamp01(0.50f + ((cy - minCy) / spanY - 0.5f) * 0.40f - ((cx - minCx) / spanX - 0.5f) * 0.30f);
                            Plot(x, y, Color.Lerp(shade, lit, t));
                        }
                    }
                }
            }

            public void FillQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color lit, Color shade)
            {
                FillTriangle(a, b, c, lit, shade);
                FillTriangle(a, c, d, lit, shade);
            }

            public void FillDoubleAxeHead(
                Vector2 socketCenter,
                Vector2 haftDir,
                float bladeSpan,
                float bladeHalfHeight,
                Color metalLight,
                Color metalMid,
                Color trimLight,
                Color trimDark)
            {
                Vector2 uDir = haftDir.normalized;
                Vector2 vDir = new Vector2(uDir.y, -uDir.x);

                int minX = ToMinPxX(socketCenter.x - bladeSpan - 0.03f);
                int maxX = ToMaxPxX(socketCenter.x + bladeSpan + 0.03f);
                int minY = ToMinPxY(socketCenter.y - bladeHalfHeight - 0.03f);
                int maxY = ToMaxPxY(socketCenter.y + bladeHalfHeight + 0.03f);

                for (int y = minY; y <= maxY; y++)
                {
                    float cy = (y + 0.5f) / _height;
                    for (int x = minX; x <= maxX; x++)
                    {
                        float cx = (x + 0.5f) / _width - 0.5f;
                        Vector2 delta = new Vector2(cx, cy) - socketCenter;
                        float localU = Vector2.Dot(delta, uDir);
                        float localV = Vector2.Dot(delta, vDir);
                        float av = Mathf.Abs(localV);

                        if (av < 0.015f || av > bladeSpan)
                        {
                            continue;
                        }

                        float spanT = av / bladeSpan;
                        float maxEdgeH = Mathf.Lerp(0.055f, bladeHalfHeight, Mathf.Pow(spanT, 0.72f));
                        float outerArcLimit = bladeSpan - 0.045f * (localU * localU) / Mathf.Max(0.005f, bladeHalfHeight * bladeHalfHeight);
                        if (Mathf.Abs(localU) <= maxEdgeH && av <= outerArcLimit)
                        {
                            bool isRazorRim = av > outerArcLimit - 0.028f;
                            float lit = Mathf.Clamp01(0.52f + (-localV * 1.4f + localU * 1.8f));
                            Color col = isRazorRim
                                ? metalLight
                                : Color.Lerp(metalMid, metalLight, lit * 0.75f);
                            Plot(x, y, col);
                        }
                    }
                }

                // Bronze socket collar clamping blades to haft
                FillRoundedBox(socketCenter, new Vector2(0.038f, 0.048f), 0.010f, trimLight, trimDark);
            }

            public void ApplyOutlinePass(Color outlineColor, float radiusPx)
            {
                var copy = new Color[_pixels.Length];
                Array.Copy(_pixels, copy, _pixels.Length);
                int rCeil = Mathf.CeilToInt(radiusPx);
                float rSq = radiusPx * radiusPx;

                for (int y = 0; y < _height; y++)
                {
                    for (int x = 0; x < _width; x++)
                    {
                        int idx = y * _width + x;
                        if (copy[idx].a > 0.05f)
                        {
                            continue;
                        }

                        float minDistSq = float.MaxValue;
                        for (int oy = -rCeil; oy <= rCeil; oy++)
                        {
                            int sy = y + oy;
                            if (sy < 0 || sy >= _height)
                            {
                                continue;
                            }

                            for (int ox = -rCeil; ox <= rCeil; ox++)
                            {
                                int sx = x + ox;
                                if (sx < 0 || sx >= _width)
                                {
                                    continue;
                                }

                                float dSq = ox * ox + oy * oy;
                                if (dSq <= rSq && copy[sy * _width + sx].a > 0.5f && dSq < minDistSq)
                                {
                                    minDistSq = dSq;
                                }
                            }
                        }

                        if (minDistSq <= rSq)
                        {
                            float alpha = Mathf.Clamp01(1.15f - Mathf.Sqrt(minDistSq) / (radiusPx + 0.35f));
                            _pixels[idx] = new Color(outlineColor.r, outlineColor.g, outlineColor.b, alpha * outlineColor.a);
                        }
                    }
                }
            }

            private void Plot(int x, int y, Color col)
            {
                int idx = y * _width + x;
                _pixels[idx] = BlendOver(_pixels[idx], col);
            }

            private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
            {
                float d1 = Sign(p, a, b);
                float d2 = Sign(p, b, c);
                float d3 = Sign(p, c, a);
                bool hasNeg = (d1 < -0.0001f) || (d2 < -0.0001f) || (d3 < -0.0001f);
                bool hasPos = (d1 > 0.0001f) || (d2 > 0.0001f) || (d3 > 0.0001f);
                return !(hasNeg && hasPos);
            }

            private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
            {
                return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
            }
        }
    }
}
