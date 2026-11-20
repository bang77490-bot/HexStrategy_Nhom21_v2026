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

                if (kind == UiSpriteKind.HexPatternTile)
                {
                    Assert.That(spec.WrapMode, Is.EqualTo(TextureWrapMode.Repeat));
                }

                if (kind == UiSpriteKind.PanelCard ||
                    kind == UiSpriteKind.SubPanel ||
                    kind == UiSpriteKind.HudBar ||
                    kind == UiSpriteKind.ButtonStandard ||
                    kind == UiSpriteKind.ButtonPrimary ||
                    kind == UiSpriteKind.SelectionFrame)
                {
                    Assert.That(spec.Border.x, Is.GreaterThan(0f), $"Kind {kind} must have left 9-slice border.");
                    Assert.That(spec.Border.y, Is.GreaterThan(0f), $"Kind {kind} must have bottom 9-slice border.");
                    Assert.That(spec.Border.z, Is.GreaterThan(0f), $"Kind {kind} must have right 9-slice border.");
                    Assert.That(spec.Border.w, Is.GreaterThan(0f), $"Kind {kind} must have top 9-slice border.");
                }
            }

            Assert.That(checkedCount, Is.EqualTo(9));
        }

        [Test]
        public void GeneratePixels_ProducesValidChamferedPanelsButtonsHexPatternAndHollowSelectionFrame()
        {
            // Arrange
            UiSpriteKind[] framedKinds =
            {
                UiSpriteKind.PanelCard,
                UiSpriteKind.SubPanel,
                UiSpriteKind.ButtonStandard,
                UiSpriteKind.ButtonPrimary
            };

            // Act & Assert — 1. Framed chamfered cards & buttons
            for (int k = 0; k < framedKinds.Length; k++)
            {
                UiSpriteKind kind = framedKinds[k];
                UiSpriteSpec spec = ProceduralUiSpriteFactory.GetSpec(kind);
                Color[] pixels = ProceduralUiSpriteFactory.GeneratePixels(kind);

                Assert.That(pixels.Length, Is.EqualTo(spec.Width * spec.Height));

                Color corner = pixels[0];
                Color center = pixels[(spec.Height / 2) * spec.Width + (spec.Width / 2)];
                Color topRim = pixels[(spec.Height - 2) * spec.Width + (spec.Width / 2)];

                Assert.That(corner.a, Is.EqualTo(0f).Within(0.01f), $"Kind {kind} outer chamfer corner should be transparent.");
                Assert.That(center.a, Is.EqualTo(1f).Within(0.01f), $"Kind {kind} center should be fully opaque.");
                Assert.That(topRim.r, Is.GreaterThan(center.r), $"Kind {kind} rim should be brighter than interior for crisp framing.");
            }

            // 2. SelectionFrame must have hollow transparent center and visible border
            UiSpriteSpec frameSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.SelectionFrame);
            Color[] framePixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.SelectionFrame);
            Color frameCenter = framePixels[(frameSpec.Height / 2) * frameSpec.Width + (frameSpec.Width / 2)];
            Color frameEdge = framePixels[(frameSpec.Height - 2) * frameSpec.Width + (frameSpec.Width / 2)];
            Assert.That(frameCenter.a, Is.EqualTo(0f).Within(0.01f));
            Assert.That(frameEdge.a, Is.GreaterThan(0.75f));

            // 3. HexPatternTile must contain both transparent hex interiors and subtle hex line pixels
            UiSpriteSpec hexSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.HexPatternTile);
            Color[] hexPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.HexPatternTile);
            int transparentCount = 0;
            int lineCount = 0;
            for (int i = 0; i < hexPixels.Length; i++)
            {
                if (hexPixels[i].a <= 0.01f)
                {
                    transparentCount++;
                }
                else if (hexPixels[i].a >= 0.25f)
                {
                    lineCount++;
                }
            }

            Assert.That(transparentCount, Is.GreaterThan(hexPixels.Length / 2));
            Assert.That(lineCount, Is.GreaterThan(200));

            // 4. Primary medieval plaque button must feature brighter heraldic side stud vs standard button
            UiSpriteSpec btnSpec = ProceduralUiSpriteFactory.GetSpec(UiSpriteKind.ButtonPrimary);
            Color[] stdPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ButtonStandard);
            Color[] priPixels = ProceduralUiSpriteFactory.GeneratePixels(UiSpriteKind.ButtonPrimary);
            int studIndex = (btnSpec.Height / 2) * btnSpec.Width + 12;
            Assert.That(priPixels[studIndex].r, Is.GreaterThan(stdPixels[studIndex].r + 0.15f));
        }
    }
}
