using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;

namespace HexStrategy.App.View
{
    /// <summary>
    /// Generates crisp 2D Sprites for Pointy-Top hex tiles, multi-variant medieval terrain features,
    /// grounded medieval warrior character silhouettes, defense structures, and combat/skill VFX
    /// when external Inspector Sprite assets are not assigned.
    /// Owns and cleanly disposes all generated Texture2D and Sprite instances.
    /// </summary>
    public sealed partial class ProceduralHexSpriteFactory : IDisposable
    {
        private const int HexTexWidth = 160;
        private const int HexTexHeight = 184;

        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private readonly Dictionary<(TerrainType, int), Sprite> _terrainFeatureVariants = new Dictionary<(TerrainType, int), Sprite>();
        private readonly Dictionary<(UnitClass, Faction), Sprite> _warriorSprites = new Dictionary<(UnitClass, Faction), Sprite>();
        private readonly Dictionary<UnitClass, Sprite> _unitEmblemSprites = new Dictionary<UnitClass, Sprite>();
        private readonly Dictionary<SkillType, Sprite> _skillIconSprites = new Dictionary<SkillType, Sprite>();

        private Sprite _hexFillSprite;
        private Sprite _hexBorderSprite;
        private Sprite _hexHighlightSprite;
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

        // Combat & Ground VFX sprites
        private Sprite _unitShadowSprite;
        private Sprite _footRingSprite;
        private Sprite _dustPuffSprite;
        private Sprite _sparkSprite;
        private Sprite _arrowSprite;
        private Sprite _fireArrowSprite;
        private Sprite _siegeBoulderSprite;
        private Sprite _lanceThrustSprite;
        private Sprite _shieldCrestSprite;
        private Sprite _shockwaveCrackSprite;
        private Sprite _slowShackleRingSprite;
        private Sprite _flamePlumeSprite;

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
            _terrainFeatureVariants.Clear();
            _warriorSprites.Clear();
            _unitEmblemSprites.Clear();
            _skillIconSprites.Clear();

            _hexFillSprite = null;
            _hexBorderSprite = null;
            _hexHighlightSprite = null;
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
            _unitShadowSprite = null;
            _footRingSprite = null;
            _dustPuffSprite = null;
            _sparkSprite = null;
            _arrowSprite = null;
            _fireArrowSprite = null;
            _siegeBoulderSprite = null;
            _lanceThrustSprite = null;
            _shieldCrestSprite = null;
            _shockwaveCrackSprite = null;
            _slowShackleRingSprite = null;
            _flamePlumeSprite = null;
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
            return RegisterSprite(tex, pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        private Sprite RegisterSprite(Texture2D tex, float pixelsPerUnit, Vector2 pivot)
        {
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                pivot,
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
    }
}
