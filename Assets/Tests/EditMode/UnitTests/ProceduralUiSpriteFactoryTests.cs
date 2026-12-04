using System;
using HexStrategy.App.View;
using NUnit.Framework;
using UnityEngine;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class ProceduralUiSpriteFactoryTests
    {
        [Test]
        public void GetSpec_AllUiSpriteKindsHaveValidDimensionsAndNineSliceBorders()
        {
            // Arrange
            Array allKinds = Enum.GetValues(typeof(UiSpriteKind));
            int checkedCount = 0;

            // Act & Assert
            foreach (UiSpriteKind kind in allKinds)
            {
                checkedCount++;
                UiSpriteSpec spec = ProceduralUiSpriteFactory.GetSpec(kind);

                Assert.That(spec.Width, Is.GreaterThanOrEqualTo(64), $"Kind {kind} width should be >= 64.");
                Assert.That(spec.Height, Is.GreaterThanOrEqualTo(12), $"Kind {kind} height should be >= 12.");
                Assert.That(spec.Border.x + spec.Border.z, Is.LessThan(spec.Width), $"Kind {kind} horizontal 9-slice border must fit inside width.");
                Assert.That(spec.Border.y + spec.Border.w, Is.LessThan(spec.Height), $"Kind {kind} vertical 9-slice border must fit inside height.");
                Assert.That(string.IsNullOrWhiteSpace(spec.AssetFileName), Is.False, $"Kind {kind} must define an asset file name.");

                if (kind == UiSpriteKind.MedievalBackdropPattern)
                {
                    Assert.That(spec.WrapMode, Is.EqualTo(TextureWrapMode.Repeat));
                }

                if (kind == UiSpriteKind.BackdropFrame ||
                    kind == UiSpriteKind.PanelCard ||
                    kind == UiSpriteKind.SubPanel ||
                    kind == UiSpriteKind.HudBar ||
                    kind == UiSpriteKind.ButtonStandard ||
                    kind == UiSpriteKind.ButtonPrimary ||
                    kind == UiSpriteKind.ButtonIron ||
                    kind == UiSpriteKind.ButtonCrimson ||
                    kind == UiSpriteKind.ButtonBronze ||
                    kind == UiSpriteKind.SelectionFrame)
                {
                    Assert.That(spec.Border.x, Is.GreaterThan(0f), $"Kind {kind} must have left 9-slice border.");
                    Assert.That(spec.Border.y, Is.GreaterThan(0f), $"Kind {kind} must have bottom 9-slice border.");
                    Assert.That(spec.Border.z, Is.GreaterThan(0f), $"Kind {kind} must have right 9-slice border.");
                    Assert.That(spec.Border.w, Is.GreaterThan(0f), $"Kind {kind} must have top 9-slice border.");
                }
            }

            Assert.That(checkedCount, Is.EqualTo(14));
        }

        [Test]
        public void GeneratePixels_ProducesMedievalWarriorBackdropsFramesAndDistinctColoredButtons()
        {
            // Arrange
            UiSpriteKind[] framedKinds =
            {
                UiSpriteKind.PanelCard,
                UiSpriteKind.SubPanel,
                UiSpriteKind.ButtonStandard,
                UiSpriteKind.ButtonPrimary,
                UiSpriteKind.ButtonIron,
                UiSpriteKind.ButtonCrimson,
                UiSpriteKind.ButtonBronze
            };

            // Act & Assert — 1. Framed notched cards & warrior buttons with burnished bronze/gold rims
            for (int k = 0; k < framedKinds.Length; k++)
            {
                UiSpriteKind kind = framedKinds[k];
                UiSpriteSpec spec = ProceduralUiSpriteFactory.GetSpec(kind);
                Color[] pixels = ProceduralUiSpriteFactory.GeneratePixels(kind);

                Assert.That(pixels.Length, Is.EqualTo(spec.Width * spec.Height));

                Color corner = pixels[0];
                Color center = pixels[(spec.Height / 2) * spec.Width + (spec.Width / 2)];
                Color topRim = pixels[(spec.Height - 2) * spec.Width + (spec.Width / 2)];

                Assert.That(corner.a, Is.EqualTo(0f).Within(0.01f), $"Kind {kind} outer notched corner should be transparent.");
                Assert.That(center.a, Is.EqualTo(1f).Within(0.01f), $"Kind {kind} center should be fully opaque.");
                Assert.That(topRim.r, Is.GreaterThan(center.r), $"Kind {kind} burnished top rim should be brighter than interior.");
            }

            // 2. Verify distinct medieval warrior button palettes (no cold blue/slate)
            UiSpriteSpec btnSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.ButtonStandard);
            int centerIdx = (btnSpec.Height / 2) * btnSpec.Width + (btnSpec.Width / 2);

            Color[] stdPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ButtonStandard);
            Color[] priPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ButtonPrimary);
            Color[] ironPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ButtonIron);
            Color[] crimsonPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ButtonCrimson);
            Color[] bronzePixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ButtonBronze);

            Color stdCenter = stdPixels[centerIdx];
            Color priCenter = priPixels[centerIdx];
            Color ironCenter = ironPixels[centerIdx];
            Color crimsonCenter = crimsonPixels[centerIdx];
            Color bronzeCenter = bronzePixels[centerIdx];

            Assert.That(stdCenter.r, Is.GreaterThan(stdCenter.g), "ButtonStandard (Dark Oak) must be warm brown.");
            Assert.That(stdCenter.g, Is.GreaterThan(stdCenter.b), "ButtonStandard (Dark Oak) must be warm brown.");
            Assert.That(priCenter.g, Is.GreaterThan(priCenter.r), "ButtonPrimary (Moss Green) must have green dominant.");
            Assert.That(priCenter.g, Is.GreaterThan(priCenter.b), "ButtonPrimary (Moss Green) must not lean blue.");
            Assert.That(ironCenter.r, Is.GreaterThanOrEqualTo(ironCenter.b), "ButtonIron (Warm Iron) must have zero cold blue cast.");
            Assert.That(crimsonCenter.r, Is.GreaterThan(crimsonCenter.g + 0.15f), "ButtonCrimson must be wine crimson.");
            Assert.That(crimsonCenter.r, Is.GreaterThan(crimsonCenter.b + 0.15f), "ButtonCrimson must be wine crimson.");
            Assert.That(bronzeCenter.r, Is.GreaterThan(bronzeCenter.g), "ButtonBronze must be warm antique bronze.");
            Assert.That(bronzeCenter.g, Is.GreaterThan(bronzeCenter.b), "ButtonBronze must be warm antique bronze.");

            // Primary heraldic side stud brighter than standard button at flanking stud coordinate
            int studIndex = (btnSpec.Height / 2) * btnSpec.Width + 13;
            Assert.That(priPixels[studIndex].r, Is.GreaterThan(stdPixels[studIndex].r + 0.15f));

            // 3. Torchlit medieval backdrop vignette: warm tone & brighter torchlit center than corner
            UiSpriteSpec bgSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.BackdropVignette);
            Color[] bgPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.BackdropVignette);
            Color bgCenter = bgPixels[(bgSpec.Height / 2) * bgSpec.Width + (bgSpec.Width / 2)];
            Color bgCorner = bgPixels[0];
            Assert.That(bgCenter.r, Is.GreaterThan(bgCenter.b), "Backdrop must use warm torchlit stone/oak tones.");
            Assert.That(bgCenter.r, Is.GreaterThan(bgCorner.r + 0.10f), "Backdrop center must be torchlit relative to vignette corner.");

            // 4. BackdropFrame: hollow center & opaque heraldic shield corner crest
            UiSpriteSpec bfSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.BackdropFrame);
            Color[] bfPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.BackdropFrame);
            Color bfCenter = bfPixels[(bfSpec.Height / 2) * bfSpec.Width + (bfSpec.Width / 2)];
            Color bfCornerShield = bfPixels[30 * bfSpec.Width + 30];
            Assert.That(bfCenter.a, Is.EqualTo(0f).Within(0.01f), "BackdropFrame center must stay hollow.");
            Assert.That(bfCornerShield.a, Is.GreaterThan(0.95f), "BackdropFrame corners must contain opaque heraldic crests.");

            // 5. MedievalBackdropPattern: stone/oak mortar relief with transparent interiors
            UiSpriteSpec patSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.MedievalBackdropPattern);
            Color[] patPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.MedievalBackdropPattern);
            int transparentCount = 0;
            int reliefCount = 0;
            for (int i = 0; i < patPixels.Length; i++)
            {
                if (patPixels[i].a <= 0.01f)
                {
                    transparentCount++;
                }
                else if (patPixels[i].a >= 0.25f)
                {
                    reliefCount++;
                }
            }

            Assert.That(transparentCount, Is.GreaterThan(patPixels.Length / 2));
            Assert.That(reliefCount, Is.GreaterThan(200));

            // 6. SelectionFrame must have hollow transparent center and visible border
            UiSpriteSpec frameSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.SelectionFrame);
            Color[] framePixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.SelectionFrame);
            Color frameCenter = framePixels[(frameSpec.Height / 2) * frameSpec.Width + (frameSpec.Width / 2)];
            Color frameEdge = framePixels[(frameSpec.Height - 2) * frameSpec.Width + (frameSpec.Width / 2)];
            Assert.That(frameCenter.a, Is.EqualTo(0f).Within(0.01f));
            Assert.That(frameEdge.a, Is.GreaterThan(0.75f));

            // 7. ChromeTab must have rounded transparent upper shoulders and seamless bottom edge
            UiSpriteSpec tabSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.ChromeTab);
            Color[] tabPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ChromeTab);
            Color tabTopLeft = tabPixels[(tabSpec.Height - 1) * tabSpec.Width];
            Color tabCenter = tabPixels[(tabSpec.Height / 2) * tabSpec.Width + (tabSpec.Width / 2)];
            Color tabBottomCenter = tabPixels[2 * tabSpec.Width + (tabSpec.Width / 2)];
            Assert.That(tabTopLeft.a, Is.EqualTo(0f).Within(0.01f), "ChromeTab top-left corner must be transparent.");
            Assert.That(tabCenter.a, Is.GreaterThan(0.95f), "ChromeTab interior must be opaque.");
            Assert.That(tabBottomCenter.a, Is.GreaterThan(0.95f), "ChromeTab bottom center connects flush with panel.");

            // 8. Medieval GameLogo, Defense Keep structure, and Cooldown Ready star sprites
            Color[] logoPixels = ProceduralHexSpriteFactory.GenerateGameLogoPixels(256);
            Assert.That(logoPixels.Length, Is.EqualTo(256 * 256));
            Assert.That(logoPixels[0].a, Is.EqualTo(0f).Within(0.01f), "GameLogo outer corner must stay transparent.");
            Assert.That(logoPixels[128 * 256 + 128].a, Is.GreaterThan(0.95f), "GameLogo central crest must be opaque.");

            Color[] keepPixels = ProceduralHexSpriteFactory.GenerateDefenseStructurePixels(192);
            Assert.That(keepPixels.Length, Is.EqualTo(192 * 192));
            Assert.That(keepPixels[0].a, Is.EqualTo(0f).Within(0.01f));
            Assert.That(keepPixels[96 * 192 + 96].a, Is.GreaterThan(0.95f));

            Color[] starPixels = ProceduralHexSpriteFactory.GenerateReadyStarPixels(64);
            Assert.That(starPixels.Length, Is.EqualTo(64 * 64));
            Assert.That(starPixels[0].a, Is.EqualTo(0f).Within(0.01f));
            Assert.That(starPixels[32 * 64 + 32].a, Is.GreaterThan(0.95f));
        }
    }
}
